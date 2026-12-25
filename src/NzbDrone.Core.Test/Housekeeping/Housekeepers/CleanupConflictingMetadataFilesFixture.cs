using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupConflictingMetadataFilesFixture : DbTest<CleanupConflictingMetadataFiles, MetadataFile>
    {
        private const string RelativePath = "Movie Title (2011)_chapters.xml";

        [Test]
        public void should_delete_movie_metadata_claimed_by_multiple_consumers()
        {
            var files = Builder<MetadataFile>.CreateListOfSize(2)
                                             .All()
                                             .With(m => m.Type = MetadataType.MovieMetadata)
                                             .With(m => m.MovieId = 1)
                                             .With(m => m.RelativePath = RelativePath)
                                             .TheFirst(1)
                                             .With(m => m.Consumer = "WdtvMetadata")
                                             .TheNext(1)
                                             .With(m => m.Consumer = "RoksboxMetadata")
                                             .BuildListOfNew();

            Db.InsertMany(files);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_movie_metadata_with_different_paths()
        {
            var files = Builder<MetadataFile>.CreateListOfSize(2)
                                             .All()
                                             .With(m => m.Type = MetadataType.MovieMetadata)
                                             .With(m => m.MovieId = 1)
                                             .TheFirst(1)
                                             .With(m => m.Consumer = "WdtvMetadata")
                                             .TheNext(1)
                                             .With(m => m.Consumer = "RoksboxMetadata")
                                             .BuildListOfNew();

            Db.InsertMany(files);
            Subject.Clean();
            AllStoredModels.Count.Should().Be(files.Count);
        }

        [Test]
        public void should_not_delete_movie_metadata_with_the_same_path_for_different_movies()
        {
            var files = Builder<MetadataFile>.CreateListOfSize(2)
                                             .All()
                                             .With(m => m.Type = MetadataType.MovieMetadata)
                                             .With(m => m.RelativePath = RelativePath)
                                             .TheFirst(1)
                                             .With(m => m.Consumer = "WdtvMetadata")
                                             .TheNext(1)
                                             .With(m => m.Consumer = "RoksboxMetadata")
                                             .BuildListOfNew();

            Db.InsertMany(files);
            Subject.Clean();
            AllStoredModels.Count.Should().Be(files.Count);
        }

        [Test]
        public void should_not_delete_other_metadata_types_claimed_by_multiple_consumers()
        {
            var files = Builder<MetadataFile>.CreateListOfSize(2)
                                             .All()
                                             .With(m => m.Type = MetadataType.MovieImage)
                                             .With(m => m.MovieId = 1)
                                             .With(m => m.RelativePath = "Movie Title (2011).jpg")
                                             .TheFirst(1)
                                             .With(m => m.Consumer = "WdtvMetadata")
                                             .TheNext(1)
                                             .With(m => m.Consumer = "RoksboxMetadata")
                                             .BuildListOfNew();

            Db.InsertMany(files);
            Subject.Clean();
            AllStoredModels.Count.Should().Be(files.Count);
        }
    }
}
