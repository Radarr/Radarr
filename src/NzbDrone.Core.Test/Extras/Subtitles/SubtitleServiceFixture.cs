using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Subtitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MovieImport;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Subtitles
{
    [TestFixture]
    public class SubtitleServiceFixture : CoreTest<SubtitleService>
    {
        private Movie _movie;
        private MovieFile _movieFile;
        private LocalMovie _localMovie;

        private string _MovieFolder;
        private string _releaseFolder;

        [SetUp]
        public void Setup()
        {
            _MovieFolder = @"C:\Test\Movies\Movie Title".AsOsAgnostic();
            _releaseFolder = @"C:\Test\Unsorted Movies\Movie.Title.2022".AsOsAgnostic();

            _movie = Builder<Movie>.CreateNew()
                                     .With(s => s.Path = _MovieFolder)
                                     .Build();

            _movieFile = Builder<MovieFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_movie.Path, "Movie Title - 2022.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Movie Title - 2022.mkv".AsOsAgnostic())
                                               .Build();

            _localMovie = Builder<LocalMovie>.CreateNew()
                                                 .With(l => l.Movie = _movie)
                                                 .With(l => l.Path = Path.Combine(_releaseFolder, "Movie.Title.2022.mkv").AsOsAgnostic())
                                                 .With(l => l.FileMovieInfo = new ParsedMovieInfo
                                                 {
                                                     MovieTitles = new List<string> { "Movie Title" },
                                                     Year = 2022
                                                 })
                                                 .Build();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);

            Mocker.GetMock<IDetectSample>().Setup(s => s.IsSample(It.IsAny<MovieMetadata>(), It.IsAny<string>()))
                  .Returns(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_leave_subtitles_at_the_new_video_path_untouched()
        {
            var subtitle = new SubtitleFile
            {
                MovieFileId = _movieFile.Id,
                RelativePath = Path.ChangeExtension(_movieFile.RelativePath, ".pt-BR.srt"),
                Extension = ".srt",
                LanguageTags = new List<string>()
            };

            Mocker.GetMock<ISubtitleFileService>().Setup(service => service.GetFilesByMovie(_movie.Id))
                .Returns(new List<SubtitleFile> { subtitle });

            var previousPaths = new Dictionary<int, string> { [_movieFile.Id] = "Old Release.mkv" };
            Subject.MoveFilesAfterRename(_movie, new List<MovieFile> { _movieFile }, previousPaths).Should().BeEmpty();

            Mocker.GetMock<IDiskProvider>().Verify(disk => disk.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void should_keep_the_existing_rename_fallback_for_an_unmatched_subtitle(bool hasPreviousPaths, bool hasMediaEntry)
        {
            var sourceName = Path.Combine(Path.GetDirectoryName(_movieFile.RelativePath), "Other Release.en.srt");
            var subtitle = new SubtitleFile
            {
                MovieFileId = _movieFile.Id,
                RelativePath = sourceName,
                Extension = ".srt",
                Language = Language.English,
                LanguageTags = new List<string>()
            };

            Mocker.GetMock<ISubtitleFileService>().Setup(service => service.GetFilesByMovie(_movie.Id))
                .Returns(new List<SubtitleFile> { subtitle });

            var previousPaths = hasPreviousPaths ? new Dictionary<int, string>() : null;
            if (hasMediaEntry)
            {
                previousPaths[_movieFile.Id] = null;
            }

            var moved = Subject.MoveFilesAfterRename(_movie, new List<MovieFile> { _movieFile }, previousPaths);
            moved.Should().ContainSingle().Which.RelativePath.Should().Be(Path.ChangeExtension(_movieFile.RelativePath, ".en.srt"));
        }

        [Test]
        [TestCase(".pt-BR.srt", ".alt01.pt-BR.srt")]
        [TestCase(".pt-PT.ass", ".pt-BR.forced.srt")]
        [TestCase(".srt", ".es-419.sdh.srt")]
        public void should_preserve_subtitle_suffixes_when_video_is_renamed(string firstSuffix, string secondSuffix)
        {
            var oldStem = Path.Combine("Old Folder", "Old Release");
            var newStem = Path.ChangeExtension(_movieFile.RelativePath, null);
            var subtitles = new[] { firstSuffix, secondSuffix }
                .Select(suffix => new SubtitleFile
                {
                    MovieFileId = _movieFile.Id,
                    RelativePath = oldStem + suffix,
                    Extension = Path.GetExtension(oldStem + suffix),
                    LanguageTags = new List<string>()
                })
                .ToList();

            Mocker.GetMock<ISubtitleFileService>().Setup(service => service.GetFilesByMovie(_movie.Id)).Returns(subtitles);

            var previousPaths = new Dictionary<int, string> { [_movieFile.Id] = oldStem + ".mkv" };
            var moved = Subject.MoveFilesAfterRename(_movie, new List<MovieFile> { _movieFile }, previousPaths).ToList();

            moved.Select(file => file.RelativePath).Should().BeEquivalentTo(newStem + firstSuffix, newStem + secondSuffix);
            foreach (var suffix in new[] { firstSuffix, secondSuffix })
            {
                var source = Path.Combine(_movie.Path, oldStem + suffix);
                var destination = Path.Combine(_movie.Path, newStem + suffix);
                Mocker.GetMock<IDiskProvider>().Verify(disk => disk.MoveFile(source, destination, false), Times.Once());
            }
        }

        [Test]
        [TestCase("Movie.Title.2022.en.nfo")]
        public void should_not_import_non_subtitle_file(string filePath)
        {
            var files = new List<string> { Path.Combine(_releaseFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localMovie, _movieFile, files, true).ToList();

            results.Count.Should().Be(0);
        }

        [Test]
        [TestCase("Movie Title - 2022.srt", "Movie Title - 2022.srt")]
        [TestCase("Movie.Title.2022.en.srt", "Movie Title - 2022.en.srt")]
        [TestCase("Movie.Title.2022.english.srt", "Movie Title - 2022.en.srt")]
        [TestCase("Movie Title 2022_en_sdh_forced.srt", "Movie Title - 2022.en.sdh.forced.srt")]
        [TestCase("Movie_Title_2022 en.srt", "Movie Title - 2022.en.srt")]
        [TestCase(@"Subs\Movie.Title.2022\2_en.srt", "Movie Title - 2022.en.srt")]
        [TestCase("sub.srt", "Movie Title - 2022.srt")]
        public void should_import_matching_subtitle_file(string filePath, string expectedOutputPath)
        {
            var files = new List<string> { Path.Combine(_releaseFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localMovie, _movieFile, files, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(expectedOutputPath.AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_import_multiple_subtitle_files_per_language()
        {
            var files = new List<string>
            {
                Path.Combine(_releaseFolder, "Movie.Title.2022.en.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Movie.Title.2022.eng.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Subs", "Movie_Title_2022_en_forced.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Subs", "Movie.Title.2022", "2_fr.srt").AsOsAgnostic()
            };

            var expectedOutputs = new string[]
            {
                "Movie Title - 2022.1.en.srt",
                "Movie Title - 2022.2.en.srt",
                "Movie Title - 2022.en.forced.srt",
                "Movie Title - 2022.fr.srt",
            };

            var results = Subject.ImportFiles(_localMovie, _movieFile, files, true).ToList();

            results.Count.Should().Be(expectedOutputs.Length);

            for (var i = 0; i < expectedOutputs.Length; i++)
            {
                results[i].RelativePath.AsOsAgnostic().PathEquals(expectedOutputs[i].AsOsAgnostic()).Should().Be(true);
            }
        }

        [Test]
        public void should_import_multiple_subtitle_files_per_language_with_tags()
        {
            var files = new List<string>
            {
                Path.Combine(_releaseFolder, "Movie.Title.2022.en.forced.cc.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Movie.Title.2022.other.en.forced.cc.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Movie.Title.2022.en.forced.sdh.srt").AsOsAgnostic(),
                Path.Combine(_releaseFolder, "Movie.Title.2022.en.forced.default.srt").AsOsAgnostic(),
            };

            var expectedOutputs = new[]
            {
                "Movie Title - 2022.1.en.forced.cc.srt",
                "Movie Title - 2022.2.en.forced.cc.srt",
                "Movie Title - 2022.en.forced.sdh.srt",
                "Movie Title - 2022.en.forced.default.srt"
            };

            var results = Subject.ImportFiles(_localMovie, _movieFile, files, true).ToList();

            results.Count.Should().Be(expectedOutputs.Length);

            for (var i = 0; i < expectedOutputs.Length; i++)
            {
                results[i].RelativePath.AsOsAgnostic().PathEquals(expectedOutputs[i].AsOsAgnostic()).Should().Be(true);
            }
        }

        [Test]
        [TestCase(@"Subs\2_en.srt", "Movie Title - 2022.en.srt")]
        public void should_import_unmatching_subtitle_file_if_only_episode(string filePath, string expectedOutputPath)
        {
            var subtitleFile = Path.Combine(_releaseFolder, filePath).AsOsAgnostic();

            var sampleFile = Path.Combine(_movie.Path, "Movie Title - 2022.sample.mkv").AsOsAgnostic();

            var videoFiles = new string[]
            {
                _localMovie.Path,
                sampleFile
            };

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(videoFiles);

            Mocker.GetMock<IDetectSample>().Setup(s => s.IsSample(It.IsAny<MovieMetadata>(), sampleFile))
                  .Returns(DetectSampleResult.Sample);

            var results = Subject.ImportFiles(_localMovie, _movieFile, new List<string> { subtitleFile }, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(expectedOutputPath.AsOsAgnostic()).Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
