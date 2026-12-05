using System.IO;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Http;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class CoverAlreadyExistsSpecificationFixture : CoreTest<CoverAlreadyExistsSpecification>
    {
        private HttpResponse _httpResponse;

        private string CoverPath => Path.Combine(TempFolder, "poster.jpg");

        [SetUp]
        public void Setup()
        {
            _httpResponse = new HttpResponse(null, new HttpHeader(), "", HttpStatusCode.OK);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetFileSize(It.IsAny<string>())).Returns(100);
            Mocker.GetMock<IHttpClient>().Setup(c => c.Head(It.IsAny<HttpRequest>())).Returns(_httpResponse);
        }

        private void GivenFileExistsOnDisk()
        {
            // Everything exists except the source marker, which is only present when GivenSourceMarker is used
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(It.Is<string>(s => !s.EndsWith(".source")))).Returns(true);
        }

        private void GivenSourceMarker(string contents)
        {
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(It.Is<string>(s => s.EndsWith(".source")))).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.ReadAllText(It.Is<string>(s => s.EndsWith(".source")))).Returns(contents);
        }

        private void GivenExistingFileSize(long bytes)
        {
            GivenFileExistsOnDisk();
            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetFileSize(It.IsAny<string>())).Returns(bytes);
        }

        [Test]
        public void should_return_false_if_file_not_exists()
        {
            Subject.AlreadyExists("http://url", "c:\\file.exe").Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_file_exists_but_diffrent_size()
        {
            GivenExistingFileSize(100);
            _httpResponse.Headers.ContentLength = 200;

            Subject.AlreadyExists("http://url", "c:\\file.exe").Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_file_exists_and_same_size_and_not_corrupt()
        {
            GivenExistingFileSize(100);
            _httpResponse.Headers.ContentLength = 100;
            Subject.AlreadyExists("http://url", "c:\\file.exe").Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_there_is_no_size_header_and_file_exist()
        {
            GivenExistingFileSize(100);
            Subject.AlreadyExists("http://url", "c:\\file.exe").Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_source_marker_matches_url_even_if_size_differs()
        {
            GivenExistingFileSize(100);
            GivenSourceMarker("http://url".SHA256Hash());
            _httpResponse.Headers.ContentLength = 200;

            Subject.AlreadyExists("http://url", CoverPath).Should().BeTrue();
        }

        [Test]
        public void should_not_make_a_request_if_source_marker_exists()
        {
            GivenExistingFileSize(100);
            GivenSourceMarker("http://url".SHA256Hash());

            Subject.AlreadyExists("http://url", CoverPath);

            Mocker.GetMock<IHttpClient>().Verify(c => c.Head(It.IsAny<HttpRequest>()), Times.Never());
        }

        [Test]
        public void should_return_false_if_source_marker_is_for_a_different_url()
        {
            GivenExistingFileSize(100);
            GivenSourceMarker("http://other-url".SHA256Hash());
            _httpResponse.Headers.ContentLength = 100;

            Subject.AlreadyExists("http://url", CoverPath).Should().BeFalse();
        }
    }
}
