using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.DNSimple.OpenApiClient;
using Soenneker.DNSimple.OpenApiClientUtil.Abstract;

namespace Soenneker.DNSimple.Delegation.Tests;

internal sealed class RecordingClientProvider : HttpMessageHandler, IDNSimpleOpenApiClientUtil
{
    private readonly HttpClient _http;
    private readonly HttpClientRequestAdapter _adapter;
    private DNSimpleOpenApiClient _client;
    internal Uri? LastRequest { get; private set; }

    internal RecordingClientProvider()
    {
        _http = new HttpClient(this, disposeHandler: false);
        _adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: _http) { BaseUrl = "https://first.invalid/v2" };
        _client = new DNSimpleOpenApiClient(_adapter);
    }

    internal void ReplaceClient()
    {
        _adapter.BaseUrl = "https://second.invalid/v2";
        _client = new DNSimpleOpenApiClient(_adapter);
    }

    public ValueTask<DNSimpleOpenApiClient> Get(CancellationToken cancellationToken = default) => new(_client);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request.RequestUri;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"data":[]}""", Encoding.UTF8, "application/json")
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adapter.Dispose();
            _http.Dispose();
        }

        base.Dispose(disposing);
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
