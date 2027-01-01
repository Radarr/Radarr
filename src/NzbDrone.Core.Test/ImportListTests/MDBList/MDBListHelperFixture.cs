using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.MDBList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.MDBList
{
    [TestFixture]
    public class MDBListHelperFixture : CoreTest
    {
        [TestCase("https://mdblist.com/lists/username/list-name", "lists/username/list-name")]
        [TestCase("https://www.mdblist.com/lists/username/list-name/", "lists/username/list-name")]
        [TestCase("https://mdblist.com/lists/username/list-name?sort=score", "lists/username/list-name")]
        [TestCase("http://mdblist.com/lists/username/list-name", "lists/username/list-name")]
        [TestCase(" https://mdblist.com/lists/username/list-name ", "lists/username/list-name")]
        [TestCase("https://mdblist.com/lists/username/caf%C3%A9-movies", "lists/username/caf%C3%A9-movies")]
        [TestCase("https://mdblist.com/lists/official/movies/some-chart/", "lists/official/some-chart")]
        [TestCase("https://mdblist.com/lists/username/external/12345", "external/lists/12345")]
        [TestCase("https://mdblist.com/lists/username/external-favorites", "lists/username/external-favorites")]
        public void should_accept_list_input(string list, string expectedPath)
        {
            MDBListHelper.GetListPath(list).Should().Be(expectedPath);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("12345")]
        [TestCase("username/list-name")]
        [TestCase("https://mdblist.com/lists/username")]
        [TestCase("https://mdblist.com/likedlists/username/list-name")]
        public void should_reject_list_input(string list)
        {
            MDBListHelper.GetListPath(list).Should().BeNull();
        }
    }
}
