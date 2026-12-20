using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupConflictingMetadataFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupConflictingMetadataFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Type"" = 1
                                     AND (""MovieId"", ""RelativePath"") IN (
                                         SELECT ""MovieId"", ""RelativePath"" FROM ""MetadataFiles""
                                         WHERE ""Type"" = 1
                                         GROUP BY ""MovieId"", ""RelativePath""
                                         HAVING COUNT(DISTINCT ""Consumer"") > 1
                                     )");
        }
    }
}
