using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Movies.Collections;
using NzbDrone.Core.Movies.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MovieTests
{
    [TestFixture]
    public class RefreshCollectionServiceFixture : CoreTest<RefreshCollectionService>
    {
        [TestCase(true)]
        [TestCase(false)]
        public void should_preserve_library_posters_during_collection_refresh(bool refreshAll)
        {
            var collection = new MovieCollection { Id = 7, TmdbId = 28, Title = "Collection" };
            var collections = Mocker.GetMock<IMovieCollectionService>();
            collections.Setup(c => c.GetAllCollections()).Returns([collection]);
            collections.Setup(c => c.GetCollection(collection.Id)).Returns(collection);
            Mocker.GetMock<IMovieService>().Setup(s => s.AllMovieTmdbIds()).Returns([170, 171]);
            Mocker.GetMock<IProvideMovieInfo>().Setup(s => s.GetCollectionInfo(collection.TmdbId))
                  .Returns(new MovieCollection
                  {
                      Title = collection.Title,
                      Movies = [MovieWithPoster(170, "default"), MovieWithPoster(171, "default"), MovieWithPoster(172, "new")]
                  });

            var metadata = Mocker.GetMock<IMovieMetadataService>();
            var removed = MovieWithPoster(173, "removed");
            metadata.Setup(s => s.GetMoviesByCollectionTmdbId(collection.TmdbId))
                    .Returns([MovieWithPoster(170, "fr"), MovieWithPoster(172, "old"), removed]);
            metadata.Setup(s => s.FindByTmdbId(171)).Returns(MovieWithPoster(171, "fr-new-member"));
            List<MovieMetadata> saved = null;
            metadata.Setup(s => s.UpsertMany(It.IsAny<List<MovieMetadata>>()))
                    .Callback<List<MovieMetadata>>(movies => saved = movies);

            Subject.Execute(refreshAll ? new RefreshCollectionsCommand() : new RefreshCollectionsCommand([collection.Id]));

            saved.Should().OnlyContain(m => m.CollectionTmdbId == collection.TmdbId);
            saved.Select(m => m.Images.Single().RemoteUrl).Should().Equal("fr", "fr-new-member", "new");
            metadata.Verify(s => s.DeleteMany(It.Is<List<MovieMetadata>>(movies => movies.Single() == removed)), Times.Once());
        }

        private static MovieMetadata MovieWithPoster(int tmdbId, string url)
        {
            return new MovieMetadata { TmdbId = tmdbId, Images = [new(MediaCoverTypes.Poster, url)] };
        }
    }
}
