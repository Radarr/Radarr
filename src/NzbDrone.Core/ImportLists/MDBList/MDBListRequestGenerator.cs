using System.Collections.Generic;
using System.Net;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.MDBList
{
    public class MDBListRequestGenerator : IImportListRequestGenerator
    {
        public MDBListSettings Settings { get; set; }

        public virtual ImportListPageableRequestChain GetMovies()
        {
            var pageableRequests = new ImportListPageableRequestChain();

            pageableRequests.Add(GetMoviesRequest());

            return pageableRequests;
        }

        private IEnumerable<ImportListRequest> GetMoviesRequest()
        {
            var request = new HttpRequestBuilder(Settings.BaseUrl.TrimEnd('/'))
                .Resource($"{MDBListHelper.GetListPath(Settings.ListId)}/items")
                .AddQueryParam("mediatype", "movie")
                .AddQueryParam("sort", "added")
                .AddQueryParam("sortorder", "asc")
                .AddQueryParam("limit", Settings.Limit)
                .Accept(HttpAccept.Json)
                .Build();

            request.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");
            request.SuppressHttpErrorStatusCodes = new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound };

            yield return new ImportListRequest(request);
        }
    }
}
