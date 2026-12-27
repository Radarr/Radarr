using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Movies;

namespace NzbDrone.Core.Extras.Metadata.Files
{
    public interface IMetadataFileService : IExtraFileService<MetadataFile>
    {
    }

    public class MetadataFileService : ExtraFileService<MetadataFile>, IMetadataFileService
    {
        public MetadataFileService(IExtraFileRepository<MetadataFile> repository, IMovieService movieService, IDiskProvider diskProvider, IRecycleBinProvider recycleBinProvider, Logger logger)
            : base(repository, movieService, diskProvider, recycleBinProvider, logger)
        {
        }

        protected override bool ShouldDeleteWithMovieFile(MetadataFile extraFile)
        {
            // Movie images (poster.jpg, fanart.jpg, ...) live in the movie
            // folder and are not tied to a specific movie file, so replacing
            // the movie file must not delete them.
            return extraFile.Type != MetadataType.MovieImage;
        }
    }
}
