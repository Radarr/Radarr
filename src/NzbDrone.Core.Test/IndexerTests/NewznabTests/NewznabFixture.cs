using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    [TestFixture]
    public class NewznabFixture : CoreTest<Newznab>
    {
        private NewznabCapabilities _caps;

        [SetUp]
        public void Setup()
        {
            Subject.Definition = new IndexerDefinition()
            {
                Id = 5,
                Name = "Newznab",
                Settings = new NewznabSettings()
                {
                    BaseUrl = "http://indexer.local/",
                    Categories = new int[] { 1 }
                }
            };

            _caps = new NewznabCapabilities();
            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_caps);
        }

        [Test]
        public async Task should_parse_recent_feed_from_newznab_nzb_su()
        {
            var recentFeed = ReadAllText(@"Files/Indexers/Newznab/newznab_nzb_su.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .Returns<HttpRequest>(r => Task.FromResult(new HttpResponse(r, new HttpHeader(), recentFeed)));

            var releases = await Subject.FetchRecent();

            releases.Should().HaveCount(100);
            Mocker.GetMock<IParsingService>().Verify(m => m.Map(It.IsAny<ParsedMovieInfo>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<SearchCriteriaBase>()), Times.Never());

            var releaseInfo = releases.First();

            releaseInfo.Title.Should().Be("White.Collar.S03E05.720p.HDTV.X264-DIMENSION");
            releaseInfo.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
            releaseInfo.DownloadUrl.Should().Be("http://nzb.su/getnzb/24967ef4c2e26296c65d3bbfa97aa8fe.nzb&i=37292&r=xxx");
            releaseInfo.InfoUrl.Should().Be("http://nzb.su/details/24967ef4c2e26296c65d3bbfa97aa8fe");
            releaseInfo.CommentUrl.Should().Be("http://nzb.su/details/24967ef4c2e26296c65d3bbfa97aa8fe#comments");
            releaseInfo.IndexerId.Should().Be(Subject.Definition.Id);
            releaseInfo.Indexer.Should().Be(Subject.Definition.Name);
            releaseInfo.PublishDate.Should().Be(DateTime.Parse("2012/02/27 16:09:39"));
            releaseInfo.Size.Should().Be(1183105773);
        }

        [TestCase("empty", true)]
        [TestCase("wrong", true)]
        [TestCase("unknown", true)]
        [TestCase("mapping-error", true)]
        [TestCase("matching", false)]
        public async Task should_only_stop_search_tiers_when_a_release_matches_the_requested_movie(string firstTierResult, bool expectFallback)
        {
            var movie = new Movies.Movie { Id = 42, Title = "Example Film", ImdbId = "tt1234567", Year = 2024 };
            var otherMovie = new Movies.Movie { Id = 43, Title = "Other Film", Year = 2024 };
            var criteria = new MovieSearchCriteria
            {
                Movie = movie,
                SceneTitles = new List<string> { movie.Title }
            };

            var queries = new List<string>();
            var firstTitle = firstTierResult == "matching" ? "Example.Film.2024.1080p" : firstTierResult == "wrong" ? "Other.Film.2024.1080p" : "Unknown.Film.2024.1080p";
            var firstFeed = firstTierResult == "empty" ? "<rss version='2.0'><channel/></rss>" : CreateSearchFeed(firstTitle, "first");
            var secondFeed = CreateSearchFeed("Example.Film.2024.720p", "second");

            Mocker.GetMock<IParsingService>()
                .Setup(m => m.Map(It.IsAny<ParsedMovieInfo>(), It.IsAny<string>(), It.IsAny<int>(), criteria))
                .Returns<ParsedMovieInfo, string, int, SearchCriteriaBase>((parsed, imdbId, tmdbId, search) =>
                {
                    if (firstTierResult == "mapping-error")
                    {
                        throw new InvalidOperationException("Synthetic mapping failure");
                    }

                    var matchedMovie = parsed.PrimaryMovieTitle == "Example Film" ? movie : parsed.PrimaryMovieTitle == "Other Film" ? otherMovie : null;
                    return new RemoteMovie { Movie = matchedMovie, MovieRequested = matchedMovie == movie };
                });

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r =>
                {
                    queries.Add(r.Url.Query);
                    return Task.FromResult(new HttpResponse(r, new HttpHeader(), r.Url.Query.Contains("imdbid=") ? firstFeed : secondFeed));
                });

            var releases = await Subject.Fetch(criteria);

            queries.Should().HaveCount(expectFallback ? 2 : 1);
            if (expectFallback)
            {
                queries.Last().Should().Contain("q=Example%20Film%202024");
                releases.Should().Contain(r => r.Guid == "second");
            }

            if (firstTierResult != "empty")
            {
                releases.Should().Contain(r => r.Guid == "first");
            }
        }

        [TestCase(2024, false)]
        [TestCase(2023, false)]
        [TestCase(2022, true)]
        public async Task should_use_existing_movie_mapper_to_evaluate_release_year(int releaseYear, bool expectFallback)
        {
            var movie = new Movies.Movie { Id = 42, Title = "Example Film", ImdbId = "tt1234567", Year = 2024 };
            movie.MovieMetadata.Value.CleanTitle = "examplefilm";
            movie.MovieMetadata.Value.SecondaryYear = 2023;

            var criteria = new MovieSearchCriteria
            {
                Movie = movie,
                SceneTitles = new List<string> { movie.Title }
            };

            var parsingService = new ParsingService(Mocker.GetMock<Movies.IMovieService>().Object, LogManager.GetLogger("SearchTierTest"));
            Mocker.GetMock<IParsingService>()
                .Setup(m => m.Map(It.IsAny<ParsedMovieInfo>(), It.IsAny<string>(), It.IsAny<int>(), criteria))
                .Returns<ParsedMovieInfo, string, int, SearchCriteriaBase>((parsed, imdbId, tmdbId, search) => parsingService.Map(parsed, imdbId, tmdbId, search));

            var queries = new List<string>();
            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r =>
                {
                    queries.Add(r.Url.Query);
                    var feed = r.Url.Query.Contains("imdbid=") ? CreateSearchFeed($"Example.Film.{releaseYear}.1080p", "first") : CreateSearchFeed("Example.Film.2024.720p", "second");
                    return Task.FromResult(new HttpResponse(r, new HttpHeader(), feed));
                });

            var releases = await Subject.Fetch(criteria);

            queries.Should().HaveCount(expectFallback ? 2 : 1);
            releases.Should().HaveCount(expectFallback ? 2 : 1);
        }

        [Test]
        public async Task should_not_map_movie_identity_when_only_one_search_tier_exists()
        {
            _caps.SupportedMovieSearchParameters = new[] { "q" };
            var movie = new Movies.Movie { Id = 42, Title = "Example Film", Year = 2024 };
            var criteria = new MovieSearchCriteria
            {
                Movie = movie,
                SceneTitles = new List<string> { movie.Title }
            };

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r => Task.FromResult(new HttpResponse(r, new HttpHeader(), CreateSearchFeed("Unknown.Film.2024.1080p", "only"))));

            var releases = await Subject.Fetch(criteria);

            releases.Should().ContainSingle();
            Mocker.GetMock<IParsingService>().Verify(m => m.Map(It.IsAny<ParsedMovieInfo>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<SearchCriteriaBase>()), Times.Never());
        }

        [Test]
        public void should_use_best_pagesize_reported_by_caps()
        {
            _caps.MaxPageSize = 30;
            _caps.DefaultPageSize = 25;

            Subject.PageSize.Should().Be(30);
        }

        [Test]
        public void should_not_use_pagesize_over_100_even_if_reported_in_caps()
        {
            _caps.MaxPageSize = 250;
            _caps.DefaultPageSize = 25;

            Subject.PageSize.Should().Be(100);
        }

        [Test]
        public void should_use_pagesize_over_100_if_reported_in_caps()
        {
            _caps.MaxPageSize = 250;
            _caps.DefaultPageSize = 200;

            Subject.PageSize.Should().Be(200);
        }

        [Test]
        public async Task should_parse_languages()
        {
            var recentFeed = ReadAllText(@"Files/Indexers/Newznab/newznab_language.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .Returns<HttpRequest>(r => Task.FromResult(new HttpResponse(r, new HttpHeader(), recentFeed)));

            var releases = await Subject.FetchRecent();

            releases.Should().HaveCount(100);

            releases[0].Languages.Should().BeEquivalentTo(new[] { Language.English, Language.Japanese });
            releases[1].Languages.Should().BeEquivalentTo(new[] { Language.English, Language.Spanish });
            releases[2].Languages.Should().BeEquivalentTo(new[] { Language.French });
        }

        [TestCase("no custom attributes")]
        [TestCase("prematch=1 attribute", IndexerFlags.G_Scene)]
        [TestCase("haspretime=1 attribute", IndexerFlags.G_Scene)]
        [TestCase("prematch=0 attribute")]
        [TestCase("haspretime=0 attribute")]
        [TestCase("nuked=1 attribute", IndexerFlags.Nuked)]
        [TestCase("nuked=0 attribute")]
        [TestCase("prematch=1 and nuked=1 attributes", IndexerFlags.G_Scene, IndexerFlags.Nuked)]
        [TestCase("haspretime=0 and nuked=0 attributes")]
        public async Task should_parse_indexer_flags(string releaseGuid, params IndexerFlags[] indexerFlags)
        {
            var feed = ReadAllText(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .Returns<HttpRequest>(r => Task.FromResult(new HttpResponse(r, new HttpHeader(), feed)));

            var releases = await Subject.FetchRecent();

            var release = releases.Should().ContainSingle(r => r.Guid == releaseGuid).Subject;

            indexerFlags.ToList().ForEach(f => release.IndexerFlags.Should().HaveFlag(f));
        }

        private static string CreateSearchFeed(string title, string guid)
        {
            return $"<rss version='2.0'><channel><item><title>{title}</title><guid>{guid}</guid><pubDate>Sat, 01 Jan 2022 12:00:00 GMT</pubDate><enclosure url='http://indexer.local/{guid}.nzb' length='12345' type='application/x-nzb'/></item></channel></rss>";
        }
    }
}
