using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MovieTests.MovieRepositoryTests
{
    [TestFixture]

    public class MovieRepositoryFixture : DbTest<MovieRepository, Movie>
    {
        private IQualityProfileRepository _profileRepository;

        [SetUp]
        public void Setup()
        {
            _profileRepository = Mocker.Resolve<QualityProfileRepository>();
            Mocker.SetConstant<IQualityProfileRepository>(_profileRepository);

            Mocker.GetMock<ICustomFormatService>()
                .Setup(x => x.All())
                .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_load_quality_profile()
        {
            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(Quality.Bluray1080p, Quality.DVD, Quality.HDTV720p),
                FormatItems = CustomFormatsTestHelpers.GetDefaultFormatItems(),
                MinFormatScore = 0,
                Cutoff = Quality.Bluray1080p.Id,
                Name = "TestProfile"
            };

            _profileRepository.Insert(profile);

            var movie = Builder<Movie>.CreateNew().BuildNew();
            movie.QualityProfileId = profile.Id;

            Subject.Insert(movie);

            Subject.All().Single().QualityProfile.Should().NotBeNull();
        }

        [Test]
        public void should_only_get_movies_with_the_given_status()
        {
            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(Quality.Bluray1080p, Quality.DVD, Quality.HDTV720p),
                FormatItems = CustomFormatsTestHelpers.GetDefaultFormatItems(),
                MinFormatScore = 0,
                Cutoff = Quality.Bluray1080p.Id,
                Name = "TestProfile"
            };

            _profileRepository.Insert(profile);

            var released = Builder<MovieMetadata>.CreateNew()
                .With(m => m.TmdbId = 1001)
                .With(m => m.Status = MovieStatusType.Released)
                .BuildNew();

            var deleted = Builder<MovieMetadata>.CreateNew()
                .With(m => m.TmdbId = 1002)
                .With(m => m.Status = MovieStatusType.Deleted)
                .BuildNew();

            Db.Insert(released);
            Db.Insert(deleted);

            Subject.Insert(Builder<Movie>.CreateNew()
                .With(m => m.MovieMetadataId = released.Id)
                .With(m => m.QualityProfileId = profile.Id)
                .With(m => m.Path = "/movies/released")
                .BuildNew());

            Subject.Insert(Builder<Movie>.CreateNew()
                .With(m => m.MovieMetadataId = deleted.Id)
                .With(m => m.QualityProfileId = profile.Id)
                .With(m => m.Path = "/movies/deleted")
                .BuildNew());

            var result = Subject.GetMoviesByStatus(MovieStatusType.Deleted);

            result.Should().HaveCount(1);
            result.Single().MovieMetadata.Value.TmdbId.Should().Be(1002);
        }
    }
}
