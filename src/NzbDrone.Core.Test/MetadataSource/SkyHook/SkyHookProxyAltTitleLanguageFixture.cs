using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.SkyHook;
using NzbDrone.Core.MetadataSource.SkyHook.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.SkyHook
{
    [TestFixture]
    public class SkyHookProxyAltTitleLanguageFixture : CoreTest<SkyHookProxy>
    {
        private MovieResource ResourceWith(params AlternativeTitleResource[] altTitles)
        {
            return new MovieResource
            {
                TmdbId = 123,
                Title = "Test Movie",
                OriginalTitle = "俺だけレベルアップな件",
                OriginalLanguage = "ja",
                AlternativeTitles = new List<AlternativeTitleResource>(altTitles),
                Translations = new List<TranslationResource>(),
                Certifications = new List<CertificationResource>(),
                Images = new List<ImageResource>(),
                Ratings = new List<RatingItem> { new RatingItem { Count = 1, Value = 8 } },
                Genres = new List<string>(),
                Keywords = new List<string>()
            };
        }

        [Test]
        public void MapMovie_Should_Map_AltTitle_Language()
        {
            var metadata = Subject.MapMovie(ResourceWith(
                new AlternativeTitleResource { Title = "Ore dake Level Up na Ken", Language = "ja" }));

            metadata.AlternativeTitles.Should().ContainSingle().Which.Language.Should().Be(Language.Japanese);
        }

        [Test]
        public void MapMovie_Should_Not_Throw_When_AltTitle_Language_Is_Null()
        {
            var metadata = Subject.MapMovie(ResourceWith(
                new AlternativeTitleResource { Title = "Ore dake Level Up na Ken", Language = null }));

            metadata.AlternativeTitles.Should().ContainSingle();
        }
    }
}
