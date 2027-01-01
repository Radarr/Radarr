using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Indexers;

public enum FailDownloads
{
    [FieldOption(Label = "Executables")]
    Executables = 0,

    [FieldOption(Label = "PotentiallyDangerous")]
    PotentiallyDangerous = 1
}
