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
        private static MovieResource MovieWithTranslations()
        {
            return new MovieResource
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
        }

        [TestCase(2, "localized")]
        [TestCase(-2, "localized")]
        [TestCase(1, "default")]
        public void should_follow_movie_info_language(int infoLanguage, string expected)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(infoLanguage);
            var resource = MovieWithTranslations();

            var movie = Subject.MapMovie(resource);

            movie.Images.Select(i => i.RemoteUrl).Should().Equal(expected, "background");
            movie.Title.Should().Be(resource.Title);
            movie.Translations.Select(t => t.Title).Should().Equal("Example", "Exemple");
        }

        [Test]
        public void should_keep_default_artwork_when_translations_are_omitted()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(2);
            var resource = MovieWithTranslations();
            resource.Translations = null;

            Subject.MapMovie(resource).Images.Select(i => i.RemoteUrl).Should().Equal("default", "background");
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void should_ignore_unusable_translated_posters(string url)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(2);
            var resource = MovieWithTranslations();
            resource.Translations.Last().Images.Last().Url = url;

            Subject.MapMovie(resource).Images.Select(i => i.RemoteUrl).Should().Equal("default", "background");
        }

        [Test]
        public void should_use_localized_poster_even_if_default_images_are_missing()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MovieInfoLanguage).Returns(2);
            var resource = MovieWithTranslations();
            resource.Images = null;

            Subject.MapMovie(resource).Images.Single().RemoteUrl.Should().Be("localized");
        }
    }
}
