using System.IO;
using System.Linq;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Disk;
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

        [Test]
        public void should_parse_escaped_names_and_optional_fields()
        {
            var mount = _provider.ReadMountInfo(new[]
            {
                @"73 71 0:4 / /media\040library rw shared:14 future:1 - cifs //nas/My\040Share rw"
            }).Single();

            Assert.That(mount.RootDirectory, Is.EqualTo("/media library"));
            Assert.That(mount.Name, Is.EqualTo("//nas/My Share"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_use_the_legacy_table_when_mountinfo_is_unusable(bool duplicateIds)
        {
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                var mountInfo = Path.Combine(directory.FullName, "mountinfo");
                var mounts = Path.Combine(directory.FullName, "mounts");
                var lines = duplicateIds ? new[] { Placeholder, Placeholder } : new[] { "unusable" };
                File.WriteAllLines(mountInfo, lines);
                File.WriteAllText(mounts, "//nas/media /media cifs ro 0 0\n");

                var mount = _provider.GetMounts(mountInfo, mounts).Single();

                Assert.That(mount.Name, Is.EqualTo("//nas/media"));
                Assert.That(mount.MountOptions.IsReadOnly, Is.True);
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Test]
        [Platform("Linux")]
        public void should_keep_the_visible_read_only_mount_when_drive_info_lists_a_hidden_child()
        {
            var hiddenDrive = DriveInfo.GetDrives()
                .Where(drive => drive.IsReady && drive.RootDirectory.FullName != "/")
                .FirstOrDefault(drive => new DriveInfoMount(drive, FindDriveType.Find(drive.DriveFormat)).DriveType
                    is DriveType.Fixed or DriveType.Network or DriveType.Removable);

            if (hiddenDrive == null)
            {
                Assert.Ignore("The test requires a fixed or network mount outside the root.");
            }

            var path = hiddenDrive.RootDirectory.FullName;
            var escapedPath = path.Replace(@"\", @"\134").Replace(" ", @"\040").Replace("\t", @"\011").Replace("\n", @"\012");
            var procMounts = _provider.ReadMountInfo(new[]
            {
                "70 70 0:2 / / rw - btrfs /dev/data rw",
                $"74 70 0:5 / {escapedPath} rw - tmpfs hidden rw",
                "73 70 0:4 / / ro - cifs //nas/media rw"
            });
            var provider = new DiskProvider(
                Mock.Of<IProcMountProvider>(provider => provider.GetMounts() == procMounts),
                Mock.Of<ISymbolicLinkResolver>(resolver => resolver.GetCompleteRealPath(path) == path),
                LogManager.GetCurrentClassLogger());

            var mount = provider.GetMount(path);

            Assert.That(mount.Name, Is.EqualTo("//nas/media"));
            Assert.That(mount.MountOptions.IsReadOnly, Is.True);
        }
    }
}
