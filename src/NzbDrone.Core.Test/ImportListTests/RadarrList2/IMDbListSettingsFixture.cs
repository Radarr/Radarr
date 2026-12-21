using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.RadarrList2.IMDbList;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.RadarrList2
{
    public class IMDbListSettingsFixture : CoreTest
    {
        [TestCase("")]
        [TestCase(null)]
        [TestCase("p")]
        [TestCase("ur")]
        [TestCase("urABC123")]
        [TestCase("ls12345678")]
        [TestCase("https://www.imdb.com/user/ur12345678/watchlist")]
        [TestCase("pABC/123")]
        public void invalid_listId_should_not_validate(string listId)
        {
            var setting = new IMDbListSettings
            {
                ListId = listId,
            };

            setting.Validate().IsValid.Should().BeFalse();
            setting.Validate().Errors.Should().Contain(c => c.PropertyName == "ListId");
        }

        [TestCase("top250")]
        [TestCase("popular")]
        [TestCase("ur12345678")]
        [TestCase("ur1234567890")]
        [TestCase("pAbCdEf0123456789AbCdEf0123456789")]
        public void valid_listId_should_validate(string listId)
        {
            var setting = new IMDbListSettings
            {
                ListId = listId,
            };

            setting.Validate().IsValid.Should().BeTrue();
            setting.Validate().Errors.Should().NotContain(c => c.PropertyName == "ListId");
        }
    }
}
