using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Core.ImportLists.RadarrList2.IMDbList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.RadarrList2
{
    public class IMDbListRequestGeneratorFixture : CoreTest<IMDbListRequestGenerator>
    {
        [SetUp]
        public void Setup()
        {
            Subject.RequestBuilder = new RadarrCloudRequestBuilder().RadarrMetadata;
        }

        [TestCase("pAbCdEf0123456789AbCdEf0123456789")]
        [TestCase("ur12345678")]
        public void should_preserve_list_id_in_request_url(string listId)
        {
            Subject.Settings = new IMDbListSettings
            {
                ListId = listId,
            };

            var tiers = Subject.GetMovies().GetAllTiers().ToList();

            tiers.Should().HaveCount(1);

            var request = tiers.First().First().HttpRequest;

            request.Url.FullUri.Should().Be($"https://api.radarr.video/v1/list/imdb/{listId}");
        }
    }
}
