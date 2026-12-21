using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.RadarrList2.IMDbList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.IMDb
{
    public class IMDbListSettingsFixture : CoreTest
    {
        [TestCase("top250")]
        [TestCase("popular")]
        [TestCase("ur12345678")]
        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz012")]
        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz0123456789AbCd")]
        public void valid_listId_should_validate(string listId)
        {
            new IMDbListSettings { ListId = listId }.Validate().IsValid.Should().BeTrue();
        }

        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz01")]
        [TestCase("urABC123")]
        [TestCase("ls12345678")]
        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz01/")]
        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz01?")]
        [TestCase("pAbCdEfGhIjKlMnOpQrStUvWxYz01 ")]
        [TestCase("https://www.imdb.com/user/ur12345678/watchlist")]
        [TestCase("")]
        [TestCase(null)]
        public void invalid_listId_should_not_validate(string listId)
        {
            new IMDbListSettings { ListId = listId }.Validate().IsValid.Should().BeFalse();
        }
    }
}
