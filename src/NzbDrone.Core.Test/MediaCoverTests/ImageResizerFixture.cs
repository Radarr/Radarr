using System;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Test.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class ImageResizerFixture : CoreTest<MediaCover.ImageResizer>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(It.IsAny<string>()))
                  .Returns<string>(s => File.Exists(s));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.DeleteFile(It.IsAny<string>()))
                  .Callback<string>(s => File.Delete(s));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Callback<string, string, bool>((source, destination, overwrite) => File.Move(source, destination, overwrite));

            Mocker.SetConstant<IPlatformInfo>(Mocker.Resolve<PlatformInfo>());
        }

        private string GivenJpeg(string name, int width, int height)
        {
            var path = Path.Combine(TempFolder, name);

            using (var image = new Image<Rgb24>(width, height))
            {
                image.SaveAsJpeg(path);
            }

            return path;
        }

        [Test]
        public void should_shrink_image_taller_than_max_height_keeping_aspect_ratio()
        {
            var path = GivenJpeg("poster.jpg", 200, 300);

            Subject.ShrinkToHeight(path, 150).Should().BeTrue();

            using (var image = Image.Load(path))
            {
                image.Height.Should().Be(150);
                image.Width.Should().Be(100);
            }

            File.Exists(path + ".tmp.jpg").Should().BeFalse();
        }

        [Test]
        public void should_not_touch_image_that_is_not_taller_than_max_height()
        {
            var path = GivenJpeg("poster.jpg", 200, 300);
            var before = File.ReadAllBytes(path);

            Subject.ShrinkToHeight(path, 300).Should().BeFalse();

            File.ReadAllBytes(path).Should().Equal(before);
        }

        [Test]
        public void should_keep_original_and_remove_temp_file_if_shrinking_failed()
        {
            var path = Path.Combine(TempFolder, "junk.jpg");
            File.WriteAllText(path, "Just some junk data that should make it throw an Exception.");

            Assert.Throws(Is.InstanceOf<Exception>(), () => Subject.ShrinkToHeight(path, 100));

            File.ReadAllText(path).Should().StartWith("Just some junk");
            File.Exists(path + ".tmp.jpg").Should().BeFalse();
        }

        [Test]
        public void should_resize_image()
        {
            var mainFile = Path.Combine(TempFolder, "logo.png");
            var resizedFile = Path.Combine(TempFolder, "logo-170.png");

            File.Copy(GetTestPath("Files/1024.png"), mainFile);

            Subject.Resize(mainFile, resizedFile, 170);

            var fileInfo = new FileInfo(resizedFile);
            fileInfo.Exists.Should().BeTrue();
            fileInfo.Length.Should().BeInRange(1000, 30000);

            using (var image = Image.Load(resizedFile))
            {
                image.Height.Should().Be(170);
                image.Width.Should().Be(170);
            }
        }

        [Test]
        public void should_delete_file_if_failed()
        {
            var mainFile = Path.Combine(TempFolder, "junk.png");
            var resizedFile = Path.Combine(TempFolder, "junk-170.png");

            File.WriteAllText(mainFile, "Just some junk data that should make it throw an Exception.");

            Assert.Throws(Is.InstanceOf<Exception>(), () => Subject.Resize(mainFile, resizedFile, 170));

            File.Exists(resizedFile).Should().BeFalse();
        }
    }
}
