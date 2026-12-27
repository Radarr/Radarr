using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Extras.Metadata
{
    [TestFixture]
    public class MetadataFileServiceFixture : CoreTest<MetadataFileService>
    {
        private Movie _movie;
        private MovieFile _movieFile;
        private MetadataFile _poster;
        private MetadataFile _nfo;

        [SetUp]
        public void Setup()
        {
            _movie = new Movie
            {
                Id = 1,
                Path = @"C:\Test\Movies\Movie Title".AsOsAgnostic(),
                MovieFileId = 5
            };

            _movieFile = new MovieFile
            {
                Id = 5,
                MovieId = _movie.Id,
                RelativePath = "Movie Title.mkv"
            };

            _poster = new MetadataFile
            {
                Id = 10,
                MovieId = _movie.Id,
                MovieFileId = _movieFile.Id,
                RelativePath = "poster.png",
                Type = MetadataType.MovieImage
            };

            _nfo = new MetadataFile
            {
                Id = 11,
                MovieId = _movie.Id,
                MovieFileId = _movieFile.Id,
                RelativePath = "Movie Title.nfo",
                Type = MetadataType.MovieMetadata
            };

            Mocker.GetMock<IExtraFileRepository<MetadataFile>>()
                  .Setup(s => s.GetFilesByMovieFile(_movieFile.Id))
                  .Returns(new List<MetadataFile> { _poster, _nfo });

            Mocker.GetMock<IMovieService>()
                  .Setup(s => s.GetMovie(_movie.Id))
                  .Returns(_movie);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);
        }

        [Test]
        public void should_not_delete_movie_image_when_movie_file_is_replaced()
        {
            Subject.HandleAsync(new MovieFileDeletedEvent(_movieFile, DeleteMediaFileReason.Upgrade));

            var posterPath = Path.Combine(_movie.Path, _poster.RelativePath);
            var nfoPath = Path.Combine(_movie.Path, _nfo.RelativePath);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(s => s.DeleteFile(posterPath, It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(s => s.DeleteFile(nfoPath, It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IExtraFileRepository<MetadataFile>>()
                  .Verify(s => s.DeleteMany(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { _nfo.Id }))), Times.Once());
            Mocker.GetMock<IExtraFileRepository<MetadataFile>>()
                  .Verify(s => s.UpdateMany(It.Is<List<MetadataFile>>(files => files.Count == 1 && files[0] == _poster)), Times.Once());

            Assert.That(_poster.MovieFileId, Is.Null);
        }

        [TestCase(MetadataType.MovieImage, null)]
        [TestCase(MetadataType.MovieMetadata, 5)]
        public void existing_importer_should_only_link_movie_metadata_to_movie_file(MetadataType type, int? expectedMovieFileId)
        {
            var metadata = new MetadataFile
            {
                MovieId = _movie.Id,
                RelativePath = "poster.png",
                Type = type
            };

            var metadataFileService = new Mock<IExtraFileService<MetadataFile>>();
            metadataFileService.Setup(s => s.GetFilesByMovie(_movie.Id))
                               .Returns(new List<MetadataFile>());

            var consumer = new Mock<IMetadata>();
            consumer.Setup(s => s.FindMetadataFile(_movie, It.IsAny<string>()))
                    .Returns(metadata);

            var parsingService = new Mock<IParsingService>();
            parsingService.Setup(s => s.ParseMinimalPathMovieInfo(It.IsAny<string>()))
                          .Returns(new ParsedMovieInfo());

            var importer = new ExistingMetadataImporter(metadataFileService.Object,
                                                        new[] { consumer.Object },
                                                        parsingService.Object,
                                                        NLog.LogManager.GetCurrentClassLogger());

            var posterPath = Path.Combine(_movie.Path, "poster.png");
            var result = importer.ProcessFiles(_movie, new List<string> { posterPath }, new List<string>(), null).ToList();

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(metadata.MovieFileId, Is.EqualTo(expectedMovieFileId));
        }
    }
}
