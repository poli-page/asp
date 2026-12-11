using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PoliPage.AspNetCore.Tests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests.Fixtures;

// The example app with its PoliPageClient pointed at a canned API answer (a 404
// TEMPLATE_NOT_FOUND), so the demo routes run without a key and the stub records what the SDK sent.
public sealed class StubbedDemo : IDisposable
{
    private readonly HttpClient _apiClient;
    private readonly WebApplicationFactory<Program> _app;

    private StubbedDemo(RecordingApi api, HttpClient apiClient, WebApplicationFactory<Program> app)
    {
        Api = api;
        _apiClient = apiClient;
        _app = app;
        Client = app.CreateClient();
    }

    public RecordingApi Api { get; }

    public HttpClient Client { get; }

    public static StubbedDemo Start(WebApplicationFactory<Program> factory)
    {
        var api = new RecordingApi();
        var apiClient = new HttpClient(api, disposeHandler: false) { BaseAddress = new Uri("https://api.stub.invalid") };
        var app = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["PoliPage:ApiKey"] = TestKeys.Sandbox }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<PoliPageClient>();
                services.AddSingleton(sp => new PoliPageClient(
                    sp.GetRequiredService<IOptions<PoliPageClientOptions>>().Value with { HttpClient = apiClient }));
            });
        });
        return new StubbedDemo(api, apiClient, app);
    }

    public void Dispose()
    {
        Client.Dispose();
        _app.Dispose();
        _apiClient.Dispose();
        Api.Dispose();
    }

    public sealed class RecordingApi : HttpMessageHandler
    {
        public string? LastBody { get; private set; }

        public Uri? LastUri { get; private set; }

        // When set, the API answers this 200 body instead of the 404.
        public string? OkBody { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            const string body = """
                {"error":"TEMPLATE_NOT_FOUND","detail":"Template 'does-not-exist' not found.","requestId":"req_stub"}
                """;
            if (OkBody is not null)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(OkBody, Encoding.UTF8, "application/json"),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
