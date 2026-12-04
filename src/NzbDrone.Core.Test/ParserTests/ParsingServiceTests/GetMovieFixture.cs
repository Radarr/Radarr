using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetMovieFixture : CoreTest<ParsingService>
    {
        [Test]
        public void should_use_passed_in_title_when_it_cannot_be_parsed()
        {
            const string title = "30 Movie";

            Subject.GetMovie(title);

            Mocker.GetMock<IMovieService>()
                  .Verify(s => s.FindByTitle(title), Times.Once());
        }

        [Test]
        public void should_use_parsed_series_title()
        {
            const string title = "30.Movie.2015.720p.hdtv";

            Subject.GetMovie(title);

            Mocker.GetMock<IMovieService>()
                .Verify(s => s.FindByTitle(Parser.Parser.ParseMovieTitle(title, false).MovieTitles, It.IsAny<int>(), It.IsAny<List<string>>(), null), Times.Once());
        }

        [TestCase("AEW.Worlds.End.2025.PPV.1080p.WEB.h264-HEEL")]
        [TestCase("AEW Worlds End 2025 (2025)")]
        public void should_find_movie_whose_title_ends_in_its_year(string title)
        {
            var movie = new Movie { Title = "AEW Worlds End 2025" };

            Mocker.GetMock<IMovieService>()
                  .Setup(s => s.FindByTitle(It.Is<List<string>>(t => t.Contains("AEW Worlds End 2025")), 2025, It.IsAny<List<string>>(), It.IsAny<List<Movie>>()))
                  .Returns(movie);

            Subject.GetMovie(title).Should().Be(movie);
        }

        /*[Test]
        public void should_fallback_to_title_without_year_and_year_when_title_lookup_fails()
        {
            const string title = "Movie.2004.S01E01.720p.hdtv";
            var parsedEpisodeInfo = Parser.Parser.ParseMovieTitle(title,false,false);

            Subject.GetMovie(title);

            Mocker.GetMock<IMovieService>()
                  .Verify(s => s.FindByTitle(parsedEpisodeInfo.MovieTitleInfo.TitleWithoutYear,
                                             parsedEpisodeInfo.MovieTitleInfo.Year), Times.Once());
        }*/
    }
}
