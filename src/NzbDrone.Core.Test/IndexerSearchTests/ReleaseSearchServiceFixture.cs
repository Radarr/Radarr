using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Movies.AlternativeTitles;
using NzbDrone.Core.Movies.Translations;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
        public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Movie _movie;

        [SetUp]
        public void SetUp()
        {
            _mockIndexer = Mocker.GetMock<IIndexer>();
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _mockIndexer.SetupGet(s => s.SupportsSearch).Returns(true);

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>());

            _movie = Builder<Movie>.CreateNew()
                .With(v => v.Monitored = true)
                .Build();

            Mocker.GetMock<IMovieService>()
                .Setup(v => v.GetMovie(_movie.Id))
                .Returns(_movie);

            Mocker.GetMock<IMovieTranslationService>()
                .Setup(s => s.GetAllTranslationsForMovieMetadata(It.IsAny<int>()))
                .Returns(new List<MovieTranslation>());
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<MovieSearchCriteria>()))
                .Callback<MovieSearchCriteria>(s => result.Add(s))
                .Returns(Task.FromResult<IList<Parser.Model.ReleaseInfo>>(new List<Parser.Model.ReleaseInfo>()));

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_MovieNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            var allCriteria = WatchForSearchCriteria();

            await Subject.MovieSearch(_movie, true, false);

            var criteria = allCriteria.OfType<MovieSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_MovieTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _movie = Builder<Movie>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<IMovieService>()
                .Setup(v => v.GetMovie(_movie.Id))
                .Returns(_movie);

            var allCriteria = WatchForSearchCriteria();

            await Subject.MovieSearch(_movie, true, false);

            var criteria = allCriteria.OfType<MovieSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndMovieTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _movie = Builder<Movie>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<IMovieService>()
                .Setup(v => v.GetMovie(_movie.Id))
                .Returns(_movie);

            var allCriteria = WatchForSearchCriteria();

            await Subject.MovieSearch(_movie, true, false);

            var criteria = allCriteria.OfType<MovieSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndMovieTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _movie = Builder<Movie>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<IMovieService>()
                .Setup(v => v.GetMovie(_movie.Id))
                .Returns(_movie);

            var allCriteria = WatchForSearchCriteria();

            await Subject.MovieSearch(_movie, true, false);

            var criteria = allCriteria.OfType<MovieSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        private Movie MovieWithOriginalTitle(string originalTitle, Language originalLanguage, params (string Title, Language Language)[] alternativeTitles)
        {
            _movie.MovieMetadata.Value.Title = "Solo Leveling";
            _movie.MovieMetadata.Value.OriginalTitle = originalTitle;
            _movie.MovieMetadata.Value.OriginalLanguage = originalLanguage;
            _movie.MovieMetadata.Value.AlternativeTitles = alternativeTitles
                .Select(t => new AlternativeTitle(t.Title) { Language = t.Language })
                .ToList();

            return _movie;
        }

        private List<string> SearchSceneTitles(Movie movie)
        {
            var allCriteria = WatchForSearchCriteria();

            Subject.MovieSearch(movie, true, false).Wait();

            return allCriteria.OfType<MovieSearchCriteria>().Single().SceneTitles;
        }

        [Test]
        public void AlternativeTitles_NonAsciiOriginalTitle_OriginalLanguageAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle(
                "\u4eba\u3060\u3051\u30ec\u30d9\u30eb\u30a2\u30c3\u30d7\u306a\u4ef6",
                Language.Japanese,
                ("Ore dake Level Up na Ken", Language.Japanese));

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().Contain("Ore dake Level Up na Ken");
        }

        [Test]
        public void AlternativeTitles_AsciiOriginalTitle_NoAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle("Stranger Things", Language.English, ("Dime Things", Language.English));

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().NotContain("Dime Things");
        }

        [Test]
        public void AlternativeTitles_DifferentLanguage_NotAdded()
        {
            var movie = MovieWithOriginalTitle("\u4eba\u3060\u3051", Language.Japanese, ("Stranger Things", Language.English));

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().NotContain("Stranger Things");
        }

        [Test]
        public void AlternativeTitles_DuplicateTitles_Deduped()
        {
            var movie = MovieWithOriginalTitle(
                "\u4eba\u3060\u3051",
                Language.Japanese,
                ("Ore dake Level Up na Ken", Language.Japanese),
                ("ore dake level up na ken", Language.Japanese));

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Count(t => t.Equals("Ore dake Level Up na Ken", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        }

        [Test]
        public void AlternativeTitles_RealJjk0TmdbData_BestRomajiSurvivesTake5()
        {
            // Real TMDB alternative_titles for tmdb=810693 (Jujutsu Kaisen 0),
            // fetched from api.radarr.video/v1/movie/810693 on 2026-12-28, in TMDB order.
            var movie = Builder<Movie>.CreateNew().Build();
            movie.MovieMetadata.Value.Title = "Jujutsu Kaisen 0";
            movie.MovieMetadata.Value.OriginalTitle = "劇場版 呪術廻戦 0";
            movie.MovieMetadata.Value.OriginalLanguage = Language.Japanese;
            movie.MovieMetadata.Value.AlternativeTitles = new List<AlternativeTitle>
            {
                new AlternativeTitle("Gekijō-ban Jujutsu Kaisen 0") { Language = Language.Japanese },
                new AlternativeTitle("Gekijou-ban Jujutsu Kaisen 0") { Language = Language.Japanese },
                new AlternativeTitle("Jujutsu Kaisen 0: The Movie") { Language = Language.English },
                new AlternativeTitle("呪術廻戦 0") { Language = Language.Japanese },
                new AlternativeTitle("JUJUTSU KAISEN 0: THE MOVIE") { Language = Language.English },
                new AlternativeTitle("Jujutsu Kaisen 0: Film") { Language = Language.English },
                new AlternativeTitle("Jujutsu Kaisen Zero") { Language = Language.English },
                new AlternativeTitle("JJK0") { Language = Language.English },
                new AlternativeTitle("咒术回战剧场版1：零") { Language = Language.Chinese },
                new AlternativeTitle("劇場版呪術廻戦0") { Language = Language.Japanese },
                new AlternativeTitle("Jujutsu Kaisen 0: La película") { Language = Language.Spanish },
                new AlternativeTitle("มหาเวทย์ผนึกมาร ซีโร่ เดอะมูฟวี่") { Language = Language.Thai },
                new AlternativeTitle("МАГИЧЕСКАЯ БИТВА 0") { Language = Language.Russian },
                new AlternativeTitle("咒术回战 0") { Language = Language.Chinese },
                new AlternativeTitle("『劇場版 呪術廻戦 0』-復活上映-本予告") { Language = Language.Japanese },
                new AlternativeTitle("Gekijouban Jujutsu Kaisen 0") { Language = Language.Japanese },
                new AlternativeTitle("Jujutsu Kaisen 0") { Language = Language.English },
            };

            var sceneTitles = SearchSceneTitles(movie);

            // The plain-ASCII romaji is the form indexers/release names actually use;
            // it must survive the language filter + Take(5).
            sceneTitles.Should().Contain("Gekijouban Jujutsu Kaisen 0");
        }

        [Test]
        public void AlternativeTitles_NullOriginalTitle_NoAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle(null, Language.Japanese, ("Ore dake Level Up na Ken", Language.Japanese));

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().NotContain("Ore dake Level Up na Ken");
        }
    }
}
