using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MovieImport;
using NzbDrone.Core.MediaFiles.MovieImport.Manual;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MovieImport
{
    [TestFixture]
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private const string DownloadId = "CBC2F69F5B5B3E6B2E9C9C5C0E2A1A55";

        [Test]
        public void should_return_empty_list_when_download_is_not_tracked()
        {
            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find(DownloadId))
                  .Returns((TrackedDownload)null);

            Subject.GetMediaFiles(null, DownloadId, null, false).Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_list_when_tracked_download_has_no_import_item()
        {
            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find(DownloadId))
                  .Returns(new TrackedDownload());

            Subject.GetMediaFiles(null, DownloadId, null, false).Should().BeEmpty();
        }

        [Test]
        public void should_use_output_path_of_import_item()
        {
            var outputPath = @"C:\Test\Downloads\Movie.Title.2022".AsOsAgnostic();

            Mocker.GetMock<ITrackedDownloadService>()
                  .Setup(s => s.Find(DownloadId))
                  .Returns(new TrackedDownload
                  {
                      ImportItem = new DownloadClientItem { OutputPath = new OsPath(outputPath) }
                  });

            Subject.GetMediaFiles(null, DownloadId, null, false).Should().BeEmpty();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.FolderExists(outputPath), Times.Once());
        }

        [Test]
        public void should_recurse_into_subfolders_when_folder_name_matches_a_movie_but_subfolders_are_movie_folders()
        {
            var rootFolder = @"C:\Test\Movies".AsOsAgnostic();
            var collectionFolder = @"C:\Test\Movies\Death Race".AsOsAgnostic();
            var firstMovieFolder = @"C:\Test\Movies\Death Race\Death Race (2008)".AsOsAgnostic();
            var secondMovieFolder = @"C:\Test\Movies\Death Race\Death Race 2 (2010)".AsOsAgnostic();
            var firstFile = @"C:\Test\Movies\Death Race\Death Race (2008)\Death Race (2008).mkv".AsOsAgnostic();
            var secondFile = @"C:\Test\Movies\Death Race\Death Race 2 (2010)\Death Race 2 (2010).mkv".AsOsAgnostic();

            var firstMovie = new Movie { Id = 1, Title = "Death Race", Path = firstMovieFolder };
            var secondMovie = new Movie { Id = 2, Title = "Death Race 2", Path = secondMovieFolder };

            SetupFolderScan(
                new Dictionary<string, List<string>>
                {
                    { rootFolder, new List<string> { collectionFolder } },
                    { collectionFolder, new List<string> { firstMovieFolder, secondMovieFolder } }
                },
                new Dictionary<string, List<string>>
                {
                    { firstMovieFolder, new List<string> { firstFile } },
                    { secondMovieFolder, new List<string> { secondFile } }
                },
                new Dictionary<string, List<string>>
                {
                    { collectionFolder, new List<string> { firstFile, secondFile } },
                    { firstMovieFolder, new List<string> { firstFile } },
                    { secondMovieFolder, new List<string> { secondFile } }
                });

            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("Death Race")).Returns(firstMovie);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("Death Race (2008)")).Returns(firstMovie);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("Death Race 2 (2010)")).Returns(secondMovie);
            SetupImportDecisions();

            var items = Subject.GetMediaFiles(rootFolder, null, null, false);

            items.Should().HaveCount(2);
            items.Single(i => i.Path == firstFile).Movie.Id.Should().Be(1);
            items.Single(i => i.Path == secondFile).Movie.Id.Should().Be(2);
        }

        [Test]
        public void should_not_assign_nested_files_to_movie_matched_by_grouping_folder_name()
        {
            var rootFolder = @"C:\Test\Movies".AsOsAgnostic();
            var groupingFolder = @"C:\Test\Movies\L".AsOsAgnostic();
            var movieFolder = @"C:\Test\Movies\L\Ladder 49 (2004)".AsOsAgnostic();
            var file = @"C:\Test\Movies\L\Ladder 49 (2004)\Ladder 49.mkv".AsOsAgnostic();

            var groupingMovie = new Movie { Id = 9, Title = "L", Path = groupingFolder };
            var ladderMovie = new Movie { Id = 3, Title = "Ladder 49", Path = movieFolder };

            SetupFolderScan(
                new Dictionary<string, List<string>>
                {
                    { rootFolder, new List<string> { groupingFolder } },
                    { groupingFolder, new List<string> { movieFolder } }
                },
                new Dictionary<string, List<string>>
                {
                    { movieFolder, new List<string> { file } }
                },
                new Dictionary<string, List<string>>
                {
                    { groupingFolder, new List<string> { file } },
                    { movieFolder, new List<string> { file } }
                });

            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("L")).Returns(groupingMovie);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("Ladder 49 (2004)")).Returns(ladderMovie);
            SetupImportDecisions();

            var items = Subject.GetMediaFiles(rootFolder, null, null, false);

            items.Should().HaveCount(1);
            items.Single().Movie.Id.Should().Be(3);
        }

        [Test]
        public void should_treat_folder_as_movie_folder_when_subfolder_is_not_a_movie_folder()
        {
            var rootFolder = @"C:\Test\Movies".AsOsAgnostic();
            var movieFolder = @"C:\Test\Movies\Some Movie (2020)".AsOsAgnostic();
            var cdFolder = @"C:\Test\Movies\Some Movie (2020)\CD1".AsOsAgnostic();
            var directFile = @"C:\Test\Movies\Some Movie (2020)\Some Movie (2020).mkv".AsOsAgnostic();
            var cdFile = @"C:\Test\Movies\Some Movie (2020)\CD1\part1.mkv".AsOsAgnostic();

            var movie = new Movie { Id = 1, Title = "Some Movie", Path = movieFolder };

            SetupFolderScan(
                new Dictionary<string, List<string>>
                {
                    { rootFolder, new List<string> { movieFolder } },
                    { movieFolder, new List<string> { cdFolder } }
                },
                new Dictionary<string, List<string>>
                {
                    { movieFolder, new List<string> { directFile } },
                    { cdFolder, new List<string> { cdFile } }
                },
                new Dictionary<string, List<string>>
                {
                    { movieFolder, new List<string> { directFile, cdFile } },
                    { cdFolder, new List<string> { cdFile } }
                });

            Mocker.GetMock<IParsingService>().Setup(s => s.GetMovie("Some Movie (2020)")).Returns(movie);
            SetupImportDecisions();

            var items = Subject.GetMediaFiles(rootFolder, null, null, false);

            items.Should().HaveCount(2);
            items.Should().OnlyContain(i => i.Movie.Id == 1);
        }

        private void SetupFolderScan(Dictionary<string, List<string>> foldersByPath, Dictionary<string, List<string>> topLevelFilesByPath, Dictionary<string, List<string>> recursiveFilesByPath)
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(It.IsAny<string>())).Returns(1024);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(It.IsAny<string>()))
                  .Returns((string path) => foldersByPath.TryGetValue(path, out var folders) ? folders : Enumerable.Empty<string>());

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.GetVideoFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns((string path, bool allDirectories) =>
                  {
                      var files = allDirectories && recursiveFilesByPath.TryGetValue(path, out var recursiveFiles) ? recursiveFiles :
                          topLevelFilesByPath.TryGetValue(path, out var topLevelFiles) ? topLevelFiles : new List<string>();

                      return files.ToArray();
                  });

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns((string basePath, IEnumerable<string> paths, bool filterExtras) => paths.ToList());
        }

        private void SetupImportDecisions()
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Movie>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedMovieInfo>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns((List<string> files, Movie movie, DownloadClientItem downloadClientItem, ParsedMovieInfo folderInfo, bool sceneSource, bool filterExistingFiles) =>
                      files.Select(file => new ImportDecision(new LocalMovie { Path = file, Movie = movie })).ToList());

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Movie>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedMovieInfo>(), It.IsAny<bool>()))
                  .Returns((List<string> files, Movie movie, DownloadClientItem downloadClientItem, ParsedMovieInfo folderInfo, bool sceneSource) =>
                      files.Select(file => new ImportDecision(new LocalMovie { Path = file, Movie = movie })).ToList());
        }
    }
}
