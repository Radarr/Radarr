using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.MediaCover
{
    public interface ICoverExistsSpecification
    {
        bool AlreadyExists(string url, string path);
    }

    public class CoverAlreadyExistsSpecification : ICoverExistsSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public CoverAlreadyExistsSpecification(IDiskProvider diskProvider, IHttpClient httpClient, Logger logger)
        {
            _diskProvider = diskProvider;
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Path of the marker file that records which remote url a locally modified (downscaled) cover came from.
        /// </summary>
        public static string GetMarkerPath(string path)
        {
            return path + ".source";
        }

        public bool AlreadyExists(string url, string path)
        {
            if (!_diskProvider.FileExists(path))
            {
                return false;
            }

            // A downscaled cover no longer matches the size of the remote file,
            // so compare the url it was downloaded from instead.
            var markerPath = GetMarkerPath(path);

            if (_diskProvider.FileExists(markerPath))
            {
                return url.IsNotNullOrWhiteSpace() && _diskProvider.ReadAllText(markerPath).Trim() == url.SHA256Hash();
            }

            var headers = _httpClient.Head(new HttpRequest(url)).Headers;
            var fileSize = _diskProvider.GetFileSize(path);
            return fileSize == headers.ContentLength;
        }
    }
}
