using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Movies.Collections;

public class CollectionTranslation : Entity<CollectionTranslation>
{
    public string Title { get; set; }
    public string CleanTitle { get; set; }
    public string Overview { get; set; }
    public Language Language { get; set; }
}
