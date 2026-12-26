using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Movies.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    [TestFixture]
    public class MoviesDeletedFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private List<Movie> _movies;

        [SetUp]
        public void Setup()
        {
            _movies = Builder<Movie>.CreateListOfSize(3)
                                    .TheFirst(1)
                                    .With(m => m.Path = @"C:\Test\Movies\First".AsOsAgnostic())
                                    .TheNext(1)
                                    .With(m => m.Path = @"C:\Test\Movies\Second".AsOsAgnostic())
                                    .TheNext(1)
                                    .With(m => m.Path = @"C:\Test\Movies\Third".AsOsAgnostic())
                                    .Build()
                                    .ToList();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);
        }

        private void GivenOtherMovie(string path)
        {
            Mocker.GetMock<IMovieService>()
                  .Setup(s => s.AllMoviePaths())
                  .Returns(new Dictionary<int, string> { { 10, path.AsOsAgnostic() } });
        }

        private void VerifyFolderDeleted(Movie movie, Times times)
        {
            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteFolder(movie.Path), times);
        }

        [Test]
        public void should_delete_all_movie_folders()
        {
            GivenOtherMovie(@"C:\Test\Movies\Other");

            Subject.HandleAsync(new MoviesDeletedEvent(_movies, true, false));

            _movies.ForEach(m => VerifyFolderDeleted(m, Times.Once()));
        }

        [TestCase(@"C:\Test\Movies\Second")]
        [TestCase(@"C:\Test\Movies\Second\Other")]
        public void should_only_keep_folder_used_by_another_movie(string otherMoviePath)
        {
            GivenOtherMovie(otherMoviePath);

            Subject.HandleAsync(new MoviesDeletedEvent(_movies, true, false));

            VerifyFolderDeleted(_movies[0], Times.Once());
            VerifyFolderDeleted(_movies[1], Times.Never());
            VerifyFolderDeleted(_movies[2], Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DeleteCompletedEvent>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_delete_folders_if_delete_files_is_disabled()
        {
            Subject.HandleAsync(new MoviesDeletedEvent(_movies, false, false));

            _movies.ForEach(m => VerifyFolderDeleted(m, Times.Never()));
        }
    }
}
