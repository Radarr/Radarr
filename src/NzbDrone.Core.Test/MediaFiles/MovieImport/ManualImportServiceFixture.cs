using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.MovieImport.Manual;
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
    }
}
