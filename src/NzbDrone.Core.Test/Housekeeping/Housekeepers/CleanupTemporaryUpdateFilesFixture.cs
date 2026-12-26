using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupTemporaryUpdateFilesFixture : CoreTest<CleanupTemporaryUpdateFiles>
    {
        private string _sandboxFolder;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAppFolderInfo>().SetupGet(c => c.TempFolder).Returns(@"C:\Temp".AsOsAgnostic());

            _sandboxFolder = Mocker.GetMock<IAppFolderInfo>().Object.GetUpdateSandboxFolder();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(_sandboxFolder)).Returns(true);
        }

        [Test]
        public void should_delete_sandbox_folder()
        {
            Subject.Clean();

            Mocker.GetMock<IDiskProvider>().Verify(c => c.DeleteFolder(_sandboxFolder, true), Times.Once());
        }

        [Test]
        public void should_not_delete_sandbox_folder_while_update_client_is_running()
        {
            Mocker.GetMock<IProcessProvider>().Setup(c => c.Exists(ProcessProvider.RADARR_UPDATE_PROCESS_NAME)).Returns(true);

            Subject.Clean();

            Mocker.GetMock<IDiskProvider>().Verify(c => c.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
