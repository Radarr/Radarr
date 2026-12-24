using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class IgnoredDownloadServiceFixture : CoreTest<IgnoredDownloadService>
    {
        [Test]
        public void should_return_false_when_download_could_not_be_parsed()
        {
            var trackedDownload = new TrackedDownload
            {
                DownloadItem = new DownloadClientItem { Title = "unparseable" },
                RemoteMovie = null
            };

            Subject.IgnoreDownload(trackedDownload).Should().BeFalse();

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadIgnoredEvent>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
