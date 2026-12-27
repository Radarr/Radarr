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

        private Movie MovieWithOriginalTitle(string originalTitle, params string[] alternativeTitles)
        {
            _movie.MovieMetadata.Value.Title = "Solo Leveling";
            _movie.MovieMetadata.Value.OriginalTitle = originalTitle;
            _movie.MovieMetadata.Value.AlternativeTitles = alternativeTitles
                .Select(t => new AlternativeTitle(t))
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
        public void AlternativeTitles_NonAsciiOriginalTitle_LatinAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle("\u4eba\u3060\u3051\u30ec\u30d9\u30eb\u30a2\u30c3\u30d7\u306a\u4ef6", "Ore dake Level Up na Ken");

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().Contain("Ore dake Level Up na Ken");
        }

        [Test]
        public void AlternativeTitles_AsciiOriginalTitle_NoAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle("Stranger Things", "Dime Things");

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().NotContain("Dime Things");
        }

        [Test]
        public void AlternativeTitles_MoreThanFive_LimitsToFive()
        {
            var movie = MovieWithOriginalTitle("\u4eba\u3060\u3051",
                "Alt One", "Alt Two", "Alt Three", "Alt Four", "Alt Five", "Alt Six");

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().Contain("Alt One");
            sceneTitles.Should().Contain("Alt Five");
            sceneTitles.Should().NotContain("Alt Six");
        }

        [Test]
        public void AlternativeTitles_DuplicateTitles_Deduped()
        {
            var movie = MovieWithOriginalTitle("\u4eba\u3060\u3051",
                "Ore dake Level Up na Ken", "ore dake level up na ken");

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Count(t => t.Equals("Ore dake Level Up na Ken", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        }

        [Test]
        public void AlternativeTitles_NullOriginalTitle_NoAltTitlesAdded()
        {
            var movie = MovieWithOriginalTitle(null, "Ore dake Level Up na Ken");

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().NotContain("Ore dake Level Up na Ken");
        }
    }
}
