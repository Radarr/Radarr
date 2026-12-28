using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(246)]
    public class add_alt_title_language : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("AlternativeTitles").AddColumn("Language").AsInt32().WithDefaultValue((int)Language.English);

            // Backfill existing rows with the movie's original language so already-added
            // movies work without waiting for a metadata refresh.
            Execute.Sql(@"UPDATE ""AlternativeTitles"" SET ""Language"" = (SELECT ""OriginalLanguage"" FROM ""MovieMetadata"" WHERE ""MovieMetadata"".""Id"" = ""AlternativeTitles"".""MovieMetadataId"")");
        }
    }
}
