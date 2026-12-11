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
            try
            {
                if (File.Exists(PROC_MOUNTINFO_FILENAME))
                {
                    return ReadMountInfo(File.ReadLines(PROC_MOUNTINFO_FILENAME));
                }

                if (File.Exists(PROC_MOUNTS_FILENAME))
                {
                    var lines = File.ReadAllLines(PROC_MOUNTS_FILENAME);

                    return lines.Select(ParseLine).OfType<IMount>().ToList();
                }
            }
            catch (Exception ex)
            {
                if (!_hasLoggedProcMountFailure)
                {
                    _logger.Debug(ex, "Failed to retrieve mounts from {0} or {1}", PROC_MOUNTINFO_FILENAME, PROC_MOUNTS_FILENAME);
                    _hasLoggedProcMountFailure = true;
                }
            }

            return new List<IMount>();
        }

        internal List<IMount> ReadMountInfo(IEnumerable<string> lines)
        {
            var entries = lines.Select(line => line.Split(' '))
                .Where(fields => fields.Length >= 10)
                .Select(fields => (Fields: fields, Separator: Array.IndexOf(fields, "-", 6)))
                .Where(entry => entry.Separator >= 6 && entry.Fields.Length == entry.Separator + 4)
                .ToDictionary(entry => entry.Fields[0]);

            // The top mount at a shared mountpoint has no child at that same path.
            // Mount IDs and record order do not describe which mount is on top.
            var covered = entries.Values
                .Where(entry => entries.TryGetValue(entry.Fields[1], out var parent) &&
                                parent.Fields[4] == entry.Fields[4] &&
                                parent.Fields[0] != entry.Fields[0])
                .Select(entry => entry.Fields[1])
                .ToHashSet();

            var mounts = new List<IMount>();
            foreach (var entry in entries.Values)
            {
                var fields = entry.Fields;
                if (covered.Contains(fields[0]) || IsBelowCoveredMount(fields))
                {
                    continue;
                }

                var options = ParseOptions(fields[5]);
                foreach (var option in ParseOptions(fields[entry.Separator + 3]))
                {
                    options.TryAdd(option.Key, option.Value);
                }

                var mount = CreateMount(ExpandEscapes(fields[entry.Separator + 2]),
                    ExpandEscapes(fields[4]), fields[entry.Separator + 1], options);
                if (mount != null)
                {
                    mounts.Add(mount);
                }
            }

            return mounts;

            bool IsBelowCoveredMount(string[] fields)
            {
                while (fields[0] != fields[1] && entries.TryGetValue(fields[1], out var parent))
                {
                    if (covered.Contains(fields[1]) && parent.Fields[4] != fields[4])
                    {
                        return true;
                    }

                    fields = parent.Fields;
                }

                return false;
            }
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
    }
}
