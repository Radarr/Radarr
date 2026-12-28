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
    [TestFixture]
    public class ReleaseSearchServiceAltTitleTakeFixture : CoreTest<ReleaseSearchService>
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

        private List<string> SearchSceneTitles(Movie movie)
        {
            var allCriteria = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<MovieSearchCriteria>()))
                .Callback<MovieSearchCriteria>(s => allCriteria.Add(s))
                .Returns(Task.FromResult<IList<Parser.Model.ReleaseInfo>>(new List<Parser.Model.ReleaseInfo>()));

            _movie.MovieMetadata.Value.Title = "Solo Leveling";
            _movie.MovieMetadata.Value.OriginalTitle = "俺だけレベルアップな件";
            _movie.MovieMetadata.Value.OriginalLanguage = Language.Japanese;
            _movie.MovieMetadata.Value.AlternativeTitles = movie.MovieMetadata.Value.AlternativeTitles;

            Subject.MovieSearch(_movie, true, false).Wait();

            return allCriteria.OfType<MovieSearchCriteria>().Single().SceneTitles;
        }

        [Test]
        public void AltTitles_DuplicateOfMainTitle_WastesTakeSlot()
        {
            // 5 ja alt titles, one of which equals the main title ("Solo Leveling").
            // Take(5) runs BEFORE the final Distinct, so the duplicate consumes a slot
            // and only 4 distinct romaji titles reach SceneTitles.
            var movie = Builder<Movie>.CreateNew().Build();
            movie.MovieMetadata.Value.AlternativeTitles = new List<AlternativeTitle>
            {
                new AlternativeTitle("Solo Leveling") { Language = Language.Japanese },
                new AlternativeTitle("Ore dake Level Up na Ken") { Language = Language.Japanese },
                new AlternativeTitle("Level Up Alone") { Language = Language.Japanese },
                new AlternativeTitle("Only I Level Up") { Language = Language.Japanese },
                new AlternativeTitle("Self Leveling") { Language = Language.Japanese },
                new AlternativeTitle("Me Leveling") { Language = Language.Japanese }
            };

            var sceneTitles = SearchSceneTitles(movie);

            sceneTitles.Should().Contain("Ore dake Level Up na Ken");
            sceneTitles.Should().Contain("Me Leveling"); // 6th title, dropped by Take(5) in current behavior
        }
    }
}
