using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Movies.Collections;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class CollectionTheFixture : CoreTest<FileNameBuilder>
    {
        private Movie _movie;
        private MovieFile _movieFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _movie = Builder<Movie>
                    .CreateNew()
                    .With(e => e.Title = "Movie Title")
                    .Build();

            _movieFile = new MovieFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "RadarrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameMovies = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                .Setup(v => v.All())
                .Returns(new List<CustomFormat>());
        }

        [TestCase("The Badger Collection", "Badger Collection, The")]
        [TestCase("The Mover Collection", "Mover Collection, The")]
        [TestCase("A Stupid Collection", "Stupid Collection, A")]
        [TestCase("An Astounding Collection", "Astounding Collection, An")]
        [TestCase("The Amazing Animal-Hero Collection (2001)", "Amazing Animal-Hero Collection, The (2001)")]
        [TestCase("A Different Movie (AU)", "Different Movie, A (AU)")]
        [TestCase("The Repairer (ZH) (2015)", "Repairer, The (ZH) (2015)")]
        [TestCase("The Eighth Sense 2 (Thai)", "Eighth Sense 2, The (Thai)")]
        [TestCase("The Astonishing Jog (Latin America)", "Astonishing Jog, The (Latin America)")]
        [TestCase("The Hampster Pack (B&F)", "Hampster Pack, The (B&F)")]
        [TestCase("The Gasm: I (Almost) Got Away With It (1900)", "Gasm - I (Almost) Got Away With It, The (1900)")]
        public void should_get_expected_title_back(string collection, string expected)
        {
            SetCollectionName(_movie, collection);
            _namingConfig.StandardMovieFormat = "{Movie CollectionThe}";

            Subject.BuildFileName(_movie, _movieFile)
                   .Should().Be(expected);
        }

        [TestCase("A")]
        [TestCase("Anne")]
        [TestCase("Theodore")]
        [TestCase("3%")]
        public void should_not_change_title(string collection)
        {
            SetCollectionName(_movie, collection);
            _namingConfig.StandardMovieFormat = "{Movie CollectionThe}";

            Subject.BuildFileName(_movie, _movieFile)
                   .Should().Be(collection);
        }

        [TestCase("FR", "Les Animaux fantastiques - Saga")]
        [TestCase("DE", "Phantastische Tierwesen Filmreihe")]
        public void should_use_collection_translation_when_available(string language, string expected)
        {
            GivenCollection(
                "Fantastic Beasts Collection",
                new CollectionTranslation { Language = Language.French, Title = "Les Animaux fantastiques - Saga" },
                new CollectionTranslation { Language = Language.German, Title = "Phantastische Tierwesen Filmreihe" });

            _namingConfig.StandardMovieFormat = $"{{Movie Collection:{language}}}";

            Subject.BuildFileName(_movie, _movieFile).Should().Be(expected);
        }

        [Test]
        public void should_use_first_matching_language_in_preference_order()
        {
            GivenCollection(
                "Fantastic Beasts Collection",
                new CollectionTranslation { Language = Language.French, Title = "Les Animaux fantastiques - Saga" },
                new CollectionTranslation { Language = Language.German, Title = "Phantastische Tierwesen Filmreihe" });

            _namingConfig.StandardMovieFormat = "{Movie Collection:DE|FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Phantastische Tierwesen Filmreihe");
        }

        [Test]
        public void should_skip_unknown_language_and_use_next_language()
        {
            GivenCollection(
                "Fantastic Beasts Collection",
                new CollectionTranslation { Language = Language.French, Title = "Les Animaux fantastiques - Saga" });

            _namingConfig.StandardMovieFormat = "{Movie Collection:XX|FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Les Animaux fantastiques - Saga");
        }

        [Test]
        public void should_use_collection_title_when_translation_is_missing()
        {
            GivenCollection(
                "Fantastic Beasts Collection",
                new CollectionTranslation { Language = Language.German, Title = "Phantastische Tierwesen Filmreihe" });

            _namingConfig.StandardMovieFormat = "{Movie Collection:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Fantastic Beasts Collection");
        }

        [Test]
        public void should_use_collection_title_when_translation_title_is_empty()
        {
            GivenCollection(
                "Fantastic Beasts Collection",
                new CollectionTranslation { Language = Language.French, Title = " " });

            _namingConfig.StandardMovieFormat = "{Movie Collection:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Fantastic Beasts Collection");
        }

        [Test]
        public void should_use_collection_title_when_collection_is_not_found()
        {
            _movie.MovieMetadata.Value.CollectionTmdbId = 435259;
            _movie.MovieMetadata.Value.CollectionTitle = "Fantastic Beasts Collection";

            Mocker.GetMock<IMovieCollectionRepository>()
                .Setup(x => x.GetByTmdbId(435259))
                .Returns((MovieCollection)null);

            _namingConfig.StandardMovieFormat = "{Movie Collection:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Fantastic Beasts Collection");
        }

        [Test]
        public void should_use_collection_title_when_collection_id_is_missing()
        {
            _movie.MovieMetadata.Value.CollectionTitle = "Fantastic Beasts Collection";
            _namingConfig.StandardMovieFormat = "{Movie Collection:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Fantastic Beasts Collection");

            Mocker.GetMock<IMovieCollectionRepository>()
                .Verify(x => x.GetByTmdbId(Moq.It.IsAny<int>()), Moq.Times.Never);
        }

        [Test]
        public void should_apply_the_variant_to_the_translated_collection_title()
        {
            GivenCollection(
                "The Dark Knight Collection",
                new CollectionTranslation { Language = Language.French, Title = "The Dark Knight - Saga" });

            _namingConfig.StandardMovieFormat = "{Movie CollectionThe:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Dark Knight - Saga, The");
        }

        [Test]
        public void should_clean_the_translated_collection_title()
        {
            GivenCollection(
                "The Dark Knight Collection",
                new CollectionTranslation { Language = Language.French, Title = "The Dark Knight - Saga" });

            _namingConfig.StandardMovieFormat = "{Movie CleanCollectionThe:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Dark Knight Saga, The");
        }

        [Test]
        public void should_use_collection_title_when_translations_are_null()
        {
            _movie.MovieMetadata.Value.CollectionTmdbId = 435259;
            _movie.MovieMetadata.Value.CollectionTitle = "Fantastic Beasts Collection";

            Mocker.GetMock<IMovieCollectionRepository>()
                .Setup(x => x.GetByTmdbId(435259))
                .Returns(new MovieCollection { Translations = null });

            _namingConfig.StandardMovieFormat = "{Movie Collection:FR}";

            Subject.BuildFileName(_movie, _movieFile)
                .Should().Be("Fantastic Beasts Collection");
        }

        private void GivenCollection(string fallbackTitle, params CollectionTranslation[] translations)
        {
            const int collectionTmdbId = 435259;

            _movie.MovieMetadata.Value.CollectionTmdbId = collectionTmdbId;
            _movie.MovieMetadata.Value.CollectionTitle = fallbackTitle;

            Mocker.GetMock<IMovieCollectionRepository>()
                .Setup(x => x.GetByTmdbId(collectionTmdbId))
                .Returns(new MovieCollection
                {
                    TmdbId = collectionTmdbId,
                    Translations = translations.ToList()
                });
        }

        private void SetCollectionName(Movie movie, string collectionName)
        {
            var metadata = new MovieMetadata()
            {
                CollectionTitle = collectionName,
            };
            movie.MovieMetadata = new Core.Datastore.LazyLoaded<MovieMetadata>(metadata);
            movie.MovieMetadata.Value.CollectionTitle = collectionName;
        }
    }
}
