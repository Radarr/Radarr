using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class add_alt_title_languageFixture : MigrationTest<add_alt_title_language>
    {
        [Test]
        public void should_add_language_column_and_backfill_with_movie_original_language()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("MovieMetadata").Row(new
                {
                    Id = 1,
                    TmdbId = 1357633,
                    Title = "Solo Leveling -ReAwakening-",
                    CleanTitle = "solo leveling reawakening",
                    Status = 3,
                    Images = "[]",
                    Recommendations = "[]",
                    Runtime = 101,
                    OriginalTitle = "俺だけレベルアップな件 -ReAwakening-",
                    CleanOriginalTitle = "o dake level up na ken reawakening",
                    OriginalLanguage = (int)Language.Japanese,
                    LastInfoSync = System.DateTime.UtcNow
                });

                c.Insert.IntoTable("AlternativeTitles").Row(new
                {
                    Id = 1,
                    MovieMetadataId = 1,
                    Title = "Ore dake Level Up na Ken",
                    CleanTitle = "oredakelevelupnaken",
                    SourceType = (int)NzbDrone.Core.Movies.AlternativeTitles.SourceType.Tmdb
                });
            });

            var rows = db.Query<AltTitleRow>("SELECT \"Id\", \"Language\" FROM \"AlternativeTitles\"");

            rows.Should().HaveCount(1);
            rows.First().Language.Should().Be((int)Language.Japanese);
        }
    }

    public class AltTitleRow
    {
        public int Id { get; set; }
        public int Language { get; set; }
    }
}