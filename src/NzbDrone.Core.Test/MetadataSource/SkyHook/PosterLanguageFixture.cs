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
        [TestCase(2, "localized")]
        [TestCase(-2, "localized")]
        [TestCase(1, "default")]
        public void should_follow_movie_info_language(int infoLanguage, string expected)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(infoLanguage);

            var resource = new MovieResource
            {
                Title = "Example",
                OriginalTitle = "Example",
                OriginalLanguage = "fr",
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
                        Language = "fr-FR",
                        Title = "Exemple",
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
