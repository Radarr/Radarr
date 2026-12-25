using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Mono.Disk
{
    public interface IProcMountProvider
    {
        List<IMount> GetMounts();
    }

    public class ProcMountProvider : IProcMountProvider
    {
        private const string PROC_MOUNTINFO_FILENAME = @"/proc/self/mountinfo";
        private const string PROC_MOUNTS_FILENAME = @"/proc/mounts";
        private const string PROC_FILESYSTEMS_FILENAME = @"/proc/filesystems";

        private static readonly Regex OctalRegex = new Regex(@"\\\d{3}", RegexOptions.Compiled);
        private readonly Logger _logger;

        private static string[] _fixedTypes = new[] { "ext3", "ext2", "ext4", "vfat", "fuseblk", "xfs", "jfs", "msdos", "ntfs", "minix", "hfs", "hfsplus", "qnx4", "ufs", "btrfs" };
        private static string[] _networkDriveTypes = new[] { "cifs", "nfs", "nfs4", "nfsd", "sshfs" };

        private static Dictionary<string, bool> _fileSystems;

        private bool _hasLoggedProcMountFailure;

        public ProcMountProvider(Logger logger)
        {
            _logger = logger;
        }

        public List<IMount> GetMounts()
        {
            return GetMounts(PROC_MOUNTINFO_FILENAME, PROC_MOUNTS_FILENAME);
        }

        internal List<IMount> GetMounts(string mountInfoPath, string mountsPath)
        {
            var mounts = TryReadMounts(mountInfoPath, ReadMountInfo);
            return mounts.Count > 0 ? mounts : TryReadMounts(mountsPath, lines => lines.Select(ParseLine).OfType<IMount>().ToList());
        }

        private List<IMount> TryReadMounts(string path, Func<IEnumerable<string>, List<IMount>> read)
        {
            try
            {
                if (File.Exists(path))
                {
                    return read(File.ReadLines(path));
                }
            }
            catch (Exception ex)
            {
                if (!_hasLoggedProcMountFailure)
                {
                    _logger.Debug(ex, "Failed to retrieve mounts from {0}", path);
                    _hasLoggedProcMountFailure = true;
                }
            }

            return new List<IMount>();
        }

        internal List<IMount> ReadMountInfo(IEnumerable<string> lines)
        {
            var entries = lines.Select(ParseMountInfoEntry).OfType<MountInfoEntry>().ToDictionary(entry => entry.Id);

            // The top mount at a shared mountpoint has no child at that same path.
            // Mount IDs and record order do not describe which mount is on top.
            var covered = entries.Values
                .Where(entry => entry.Id != entry.ParentId &&
                                entries.TryGetValue(entry.ParentId, out var parent) &&
                                parent.MountPoint == entry.MountPoint)
                .Select(entry => entry.ParentId)
                .ToHashSet();

            var mounts = new List<IMount>();
            foreach (var entry in entries.Values)
            {
                if (covered.Contains(entry.Id) || IsBelowCoveredMount(entry))
                {
                    continue;
                }

                var options = ParseOptions(entry.MountOptions);
                foreach (var option in ParseOptions(entry.SuperblockOptions))
                {
                    options.TryAdd(option.Key, option.Value);
                }

                var mount = CreateMount(entry.Source, entry.MountPoint, entry.FileSystem, options);
                if (mount != null)
                {
                    mounts.Add(mount);
                }
            }

            return mounts;

            bool IsBelowCoveredMount(MountInfoEntry entry)
            {
                while (entry.Id != entry.ParentId && entries.TryGetValue(entry.ParentId, out var parent))
                {
                    if (covered.Contains(entry.ParentId) && parent.MountPoint != entry.MountPoint)
                    {
                        return true;
                    }

                    entry = parent;
                }

                return false;
            }
        }

        private MountInfoEntry ParseMountInfoEntry(string line)
        {
            var fields = line.Split(' ');
            if (fields.Length < 10)
            {
                return null;
            }

            var separator = Array.IndexOf(fields, "-", 6);
            if (separator < 6 || fields.Length != separator + 4)
            {
                return null;
            }

            return new MountInfoEntry(
                fields[0],
                fields[1],
                ExpandEscapes(fields[4]),
                fields[5],
                fields[separator + 1],
                ExpandEscapes(fields[separator + 2]),
                fields[separator + 3]);
        }

        private Dictionary<string, bool> GetFileSystems()
        {
            if (_fileSystems == null)
            {
                var result = new Dictionary<string, bool>();
                try
                {
                    if (File.Exists(PROC_FILESYSTEMS_FILENAME))
                    {
                        var lines = File.ReadAllLines(PROC_FILESYSTEMS_FILENAME);

                        foreach (var line in lines)
                        {
                            var split = line.Split('\t');

                            result.Add(split[1], split[0] != "nodev");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to get filesystem types from {0}, using default set.", PROC_FILESYSTEMS_FILENAME);
                }

                if (result.Empty())
                {
                    foreach (var type in _fixedTypes)
                    {
                        result.Add(type, true);
                    }
                }

                _fileSystems = result;
            }

            return _fileSystems;
        }

        private IMount ParseLine(string line)
        {
            var split = line.Split(' ').Select(ExpandEscapes).ToArray();

            if (split.Length != 6)
            {
                _logger.Debug("Unable to parse {0} line: {1}", PROC_MOUNTS_FILENAME, line);
                return null;
            }

            return CreateMount(split[0], split[1], split[2], ParseOptions(split[3]));
        }

        private IMount CreateMount(string name, string mount, string type, Dictionary<string, string> options)
        {
            if (!mount.StartsWith("/"))
            {
                // Possible a namespace like 'net:[1234]'.
                // But we just filter anything not starting with /, we're not interested in anything that isn't mounted somewhere.
                return null;
            }

            var driveType = FindDriveType.Find(type);

            if (name.StartsWith("/dev/") || GetFileSystems().GetValueOrDefault(type, false))
            {
                // Not always fixed, but lets assume it.
                driveType = DriveType.Fixed;
            }

            if (_networkDriveTypes.Contains(type))
            {
                driveType = DriveType.Network;
            }

            return new ProcMount(driveType, name, mount, type, new MountOptions(options));
        }

        private Dictionary<string, string> ParseOptions(string options)
        {
            var result = new Dictionary<string, string>();

            foreach (var option in options.Split(','))
            {
                var split = option.Split(new[] { '=' }, 2);

                result.Add(split[0], split.Length == 2 ? split[1] : string.Empty);
            }

            return result;
        }

        private string ExpandEscapes(string mount)
        {
            return OctalRegex.Replace(mount, match => match.Captures[0].Value.FromOctalString());
        }

        private sealed record MountInfoEntry(
            string Id,
            string ParentId,
            string MountPoint,
            string MountOptions,
            string FileSystem,
            string Source,
            string SuperblockOptions);
    }
}
