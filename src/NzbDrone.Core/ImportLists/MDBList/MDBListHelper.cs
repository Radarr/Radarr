using System;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.ImportLists.MDBList
{
    public static class MDBListHelper
    {
        private static readonly Regex ListUrlRegex = new(@"(?:^|/)lists/(?<user>[^/?#\s]+)/(?<slug>[^/?#\s]+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex OfficialListUrlRegex = new(@"(?:^|/)lists/official/[^/?#\s]+/(?<slug>[^/?#\s]+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ExternalListUrlRegex = new(@"(?:^|/)lists/[^/?#\s]+/external/(?<id>\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static string GetListPath(string list)
        {
            if (list.IsNullOrWhiteSpace())
            {
                return null;
            }

            var officialMatch = OfficialListUrlRegex.Match(list);

            if (officialMatch.Success)
            {
                return $"lists/official/{EscapeSegment(officialMatch.Groups["slug"].Value)}";
            }

            var externalMatch = ExternalListUrlRegex.Match(list);

            if (externalMatch.Success)
            {
                return $"external/lists/{externalMatch.Groups["id"].Value}";
            }

            var match = ListUrlRegex.Match(list);

            if (!match.Success)
            {
                return null;
            }

            return $"lists/{EscapeSegment(match.Groups["user"].Value)}/{EscapeSegment(match.Groups["slug"].Value)}";
        }

        private static string EscapeSegment(string segment)
        {
            return Uri.EscapeDataString(Uri.UnescapeDataString(segment));
        }
    }
}
