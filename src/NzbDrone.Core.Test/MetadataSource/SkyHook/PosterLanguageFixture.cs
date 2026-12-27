using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.SkyHook;
using NzbDrone.Core.MetadataSource.SkyHook.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.SkyHook
{
    [TestFixture]
    public class PosterLanguageFixture : CoreTest<SkyHookProxy>
    {
        [TestCase(0, 11, "default")]
        [TestCase(-1, 11, "localized")]
        [TestCase(-1, -2, "localized")]
        [TestCase(11, 1, "localized")]
        [TestCase(1, 11, "default")]
        public void should_prefer_only_the_requested_poster(int posterLanguage, int infoLanguage, string expected)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.PosterLanguage).Returns(posterLanguage);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(infoLanguage);

            var resource = new MovieResource
            {
                Title = "Example",
                OriginalTitle = "Example",
                OriginalLanguage = "ru",
                AlternativeTitles = [],
                Certifications = [],
                MovieRatings = new RatingResource { Tmdb = new RatingItem { Type = "User" } },
                Images =
                [
                    new ImageResource { CoverType = "Poster", Url = "default" },
                    new ImageResource { CoverType = "Fanart", Url = "background" }
                ],
                Translations =
                [
                    new TranslationResource { Language = "en", Title = "Example" },
                    new TranslationResource
                    {
                        Language = "ru-RU",
                        Title = "Пример",
                        Images =
                        [
                            new ImageResource { CoverType = "Fanart", Url = "other" },
                            new ImageResource { CoverType = "Poster", Url = "localized" }
                        ]
                    }
                ]
            };

            var movie = Subject.MapMovie(resource);

            movie.Images.Select(i => i.RemoteUrl).Should().Equal(expected, "background");
            movie.Title.Should().Be(resource.Title);
        }
    }
}
