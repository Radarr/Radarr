using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Movies.AlternativeTitles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MovieTests.AlternativeTitleServiceTests
{
    [TestFixture]
    public class AlternativeTitleServiceLanguageFixture : CoreTest<AlternativeTitleService>
    {
        private MovieMetadata _movie;

        [SetUp]
        public void Setup()
        {
            _movie = new MovieMetadata { Id = 1, CleanTitle = "myothertitle" };

            Mocker.GetMock<IAlternativeTitleRepository>()
                .Setup(x => x.FindByCleanTitles(It.IsAny<List<string>>()))
                .Returns(new List<AlternativeTitle>());

            Mocker.GetMock<IAlternativeTitleRepository>()
                .Setup(r => r.FindByMovieMetadataId(_movie.Id))
                .Returns(new List<AlternativeTitle>());
        }

        [Test]
        public void UpdateTitles_SameCleanTitleDifferentLanguages_OnlyFirstSurvives()
        {
            // TMDB returns the romaji title in both ja and en for Japanese anime.
            var japanese = new AlternativeTitle("Ore dake Level Up na Ken") { Language = Language.Japanese };
            var english = new AlternativeTitle("Ore dake Level Up na Ken") { Language = Language.English };

            var result = Subject.UpdateTitles(new List<AlternativeTitle> { english, japanese }, _movie);

            result.Should().ContainSingle();
            result[0].Language.Should().Be(Language.English);
        }

        [Test]
        public void UpdateTitles_ExistingRow_LanguageUpdatedFromTmdb()
        {
            // Backfilled row (migration 246 default = English) refreshed from TMDB as ja.
            var existing = new AlternativeTitle("Ore dake Level Up na Ken") { Language = Language.English };
            existing.Id = 10;
            Mocker.GetMock<IAlternativeTitleRepository>()
                .Setup(r => r.FindByMovieMetadataId(_movie.Id))
                .Returns(new List<AlternativeTitle> { existing });

            var japanese = new AlternativeTitle("Ore dake Level Up na Ken") { Language = Language.Japanese };

            Subject.UpdateTitles(new List<AlternativeTitle> { japanese }, _movie);

            Mocker.GetMock<IAlternativeTitleRepository>().Verify(
                r => r.UpdateMany(It.Is<List<AlternativeTitle>>(l =>
                    l.Count == 1 && l[0].Language == Language.Japanese)),
                Times.Once());
        }
    }
}
