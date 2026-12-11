using System.Linq;
using NLog;
using NUnit.Framework;
using NzbDrone.Mono.Disk;

namespace NzbDrone.Mono.Test.DiskProviderTests
{
    [TestFixture]
    public class ProcMountProviderFixture
    {
        private const string Placeholder = "71 70 0:2 / /media ro - btrfs /dev/data rw";
        private const string WritableShare = "73 71 0:4 / /media rw - cifs //nas/media rw";

        private readonly ProcMountProvider _provider = new ProcMountProvider(LogManager.GetCurrentClassLogger());

        [TestCase(false)]
        [TestCase(true)]
        public void should_prefer_the_visible_mount_regardless_of_record_order(bool topFirst)
        {
            var lines = topFirst ? new[] { WritableShare, Placeholder } : new[] { Placeholder, WritableShare };
            var mount = _provider.ReadMountInfo(lines).Single();

            Assert.That(mount.Name, Is.EqualTo("//nas/media"));
            Assert.That(mount.MountOptions.IsReadOnly, Is.False);
        }

        [TestCase("ro", "rw")]
        [TestCase("rw", "ro")]
        public void should_report_read_only_when_the_visible_mount_or_filesystem_is_read_only(string mountOptions, string filesystemOptions)
        {
            var mount = _provider.ReadMountInfo(new[]
            {
                Placeholder,
                $"73 71 0:4 / /media {mountOptions} - cifs //nas/media {filesystemOptions}"
            }).Single();

            Assert.That(mount.Name, Is.EqualTo("//nas/media"));
            Assert.That(mount.MountOptions.IsReadOnly, Is.True);
        }

        [Test]
        public void should_preserve_a_read_only_mount_without_an_overmount()
        {
            var mount = _provider.ReadMountInfo(new[] { Placeholder }).Single();

            Assert.That(mount.MountOptions.IsReadOnly, Is.True);
        }

        [Test]
        public void should_exclude_descendants_of_a_covered_mount()
        {
            var mounts = _provider.ReadMountInfo(new[]
            {
                Placeholder,
                "74 71 0:5 / /media/hidden ro - tmpfs hidden ro",
                WritableShare,
                "75 73 0:6 / /media/visible rw - tmpfs visible rw"
            });

            Assert.That(mounts.Select(mount => mount.RootDirectory), Is.EquivalentTo(new[] { "/media", "/media/visible" }));
        }
    }
}
