using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.MDBList;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using HttpResponse = NzbDrone.Common.Http.HttpResponse;

namespace NzbDrone.Core.Test.ImportListTests.MDBList
{
    [TestFixture]
    public class MDBListImportFixture : CoreTest<MDBListImport>
    {
        private MDBListSettings _settings;

        [SetUp]
        public void Setup()
        {
            _settings = new MDBListSettings
            {
                ListId = "https://mdblist.com/lists/username/list-name",
                AccessToken = "form-token",
                RefreshToken = "form-refresh",
                Expires = DateTime.UtcNow.AddDays(1)
            };

            Subject.Definition = new ImportListDefinition { Id = 1, Name = "MDBList", Settings = _settings };
        }

        private static HttpResponse CreateResponse(HttpRequest request, string content, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            return new HttpResponse(request, new HttpHeader(), Encoding.UTF8.GetBytes(content), statusCode);
        }

        private void GivenTokenResponse(string content, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.Path == "/oauth/token/")))
                .Returns<HttpRequest>(r => CreateResponse(r, content, statusCode));
        }

        private void GivenPendingSignIn()
        {
            Subject.RequestAction("continueOAuth", new Dictionary<string, string>
            {
                { "device_code", "device" },
                { "user_code", "user" },
                { "expires_in", "600" },
                { "callbackUrl", "http://localhost:7878/oauth.html" }
            });
        }

        private string Action(string action)
        {
            return Subject.RequestAction(action, new Dictionary<string, string> { { "deviceCode", "device" } }).ToJson();
        }

        [Test]
        public void should_request_polling_when_starting_sign_in()
        {
            Subject.RequestAction("startOAuth", new Dictionary<string, string>()).ToJson().Should().Contain("\"poll\": true");
        }

        [Test]
        public void should_keep_polling_while_authorization_is_pending()
        {
            GivenPendingSignIn();
            GivenTokenResponse("{\"error\": \"authorization_pending\"}", HttpStatusCode.BadRequest);

            Action("pollOAuth").Should().Contain("false");
        }

        [Test]
        public void should_keep_polling_after_server_error()
        {
            GivenPendingSignIn();
            GivenTokenResponse("Bad Gateway", HttpStatusCode.BadGateway);

            Action("pollOAuth").Should().Contain("false");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_polling_after_connection_failure()
        {
            GivenPendingSignIn();

            Mocker.GetMock<IHttpClient>()
                .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                .Throws(new HttpRequestException("Connection refused"));

            Action("pollOAuth").Should().Contain("false");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_stop_polling_when_sign_in_is_denied()
        {
            GivenPendingSignIn();
            GivenTokenResponse("{\"error\": \"access_denied\"}", HttpStatusCode.BadRequest);

            Action("pollOAuth").Should().Contain("true");
        }

        [Test]
        public void should_keep_sign_in_when_username_request_fails_to_connect()
        {
            GivenPendingSignIn();
            GivenTokenResponse("{\"access_token\": \"new-token\", \"refresh_token\": \"new-refresh\", \"expires_in\": 3600}");

            Mocker.GetMock<IHttpClient>()
                .Setup(s => s.Get<MDBListUserResponse>(It.IsAny<HttpRequest>()))
                .Throws(new HttpRequestException("Connection refused"));

            Action("pollOAuth").Should().Contain("true");
            Action("getOAuthToken").Should().Contain("new-token");

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("form-token", "stored-refresh")]
        [TestCase("other-account-token", "form-refresh")]
        public void should_only_use_stored_tokens_of_the_same_sign_in(string storedAccessToken, string expectedRefreshToken)
        {
            var stored = new MDBListSettings
            {
                AccessToken = storedAccessToken,
                RefreshToken = "stored-refresh",
                Expires = DateTime.UtcNow.AddDays(30)
            };

            Mocker.GetMock<IImportListRepository>()
                .Setup(s => s.Find(1))
                .Returns(new ImportListDefinition { Id = 1, Settings = stored });

            Mocker.GetMock<IHttpClient>()
                .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r => CreateResponse(r, "{\"movies\": [{\"title\": \"The Matrix\", \"ids\": {\"tmdb\": 603}}]}"));

            Subject.Test().IsValid.Should().BeTrue();

            _settings.AccessToken.Should().Be("form-token");
            _settings.RefreshToken.Should().Be(expectedRefreshToken);
        }
    }
}
