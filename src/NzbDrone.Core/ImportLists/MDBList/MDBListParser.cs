using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.ImportLists.ImportListMovies;

namespace NzbDrone.Core.ImportLists.MDBList
{
    public class MDBListParser : IParseImportListResponse
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(MDBListParser));

        public virtual IList<ImportListMovie> ParseResponse(ImportListResponse importListResponse)
        {
            var movies = new List<ImportListMovie>();

            switch (importListResponse.HttpResponse.StatusCode)
            {
                case HttpStatusCode.OK:
                    break;
                case HttpStatusCode.Unauthorized:
                    throw new ImportListException(importListResponse, "MDBList sign in has expired or was revoked, authenticate with MDBList again");
                case HttpStatusCode.Forbidden:
                    throw new ImportListException(importListResponse, "MDBList refused the request: {0}. Authenticate with MDBList again if this persists", GetError(importListResponse) ?? "access denied");
                case HttpStatusCode.NotFound:
                    throw new ImportListException(importListResponse, "MDBList list not found, check the list URL. Private lists can only be read by their owner");
                default:
                    throw new ImportListException(importListResponse, "MDBList API call resulted in an unexpected StatusCode [{0}]", importListResponse.HttpResponse.StatusCode);
            }

            var jsonResponse = Json.Deserialize<MDBListItemsResponse>(importListResponse.Content);

            if (jsonResponse?.Movies == null)
            {
                throw new ImportListException(importListResponse, "MDBList API responded without a list of movies");
            }

            foreach (var movie in jsonResponse.Movies)
            {
                var item = new ImportListMovie
                {
                    Title = movie.Title,
                    Year = movie.ReleaseYear ?? 0,
                    TmdbId = movie.Ids?.Tmdb ?? 0,
                    ImdbId = movie.Ids?.Imdb ?? movie.ImdbId
                };

                if (item.TmdbId <= 0 && item.ImdbId.IsNullOrWhiteSpace())
                {
                    Logger.Warn("Skipping '{0}' because it has no supported IDs.", movie.Title);
                    continue;
                }

                movies.Add(item);
            }

            return movies;
        }

        private static string GetError(ImportListResponse importListResponse)
        {
            try
            {
                return Json.Deserialize<MDBListErrorResponse>(importListResponse.Content)?.Error;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
