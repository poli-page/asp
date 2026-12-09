using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PoliPage.AspNetCore.Tests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests;

// The example app's demo routes against a canned API answer (a 404 TEMPLATE_NOT_FOUND, which
// still lets the stub record what the SDK sent), so they run without a key.
public class ExampleAppDemoTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ExampleAppDemoTests(WebApplicationFactory<Program> factory) => _factory = factory;

    public static TheoryData<HttpMethod, string> RenderRoutes => new()
    {
        { HttpMethod.Get, "/render/pdf" },
        { HttpMethod.Get, "/render/stream" },
        { HttpMethod.Post, "/render/file" },
        { HttpMethod.Post, "/documents" },
    };

    [Theory]
    [MemberData(nameof(RenderRoutes))]
    public async Task Render_route_without_parameters_sends_the_default_input(HttpMethod method, string route)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.SendAsync(new HttpRequestMessage(method, route));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertSentInput(demo.Api, "getting-started", "welcome", "SDK Demo");
    }

    [Theory]
    [MemberData(nameof(RenderRoutes))]
    public async Task Render_route_sends_project_template_and_name_from_the_query(HttpMethod method, string route)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.SendAsync(
            new HttpRequestMessage(method, $"{route}?project=my-project&template=invoice&name=Ada%20Lovelace"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        AssertSentInput(demo.Api, "my-project", "invoice", "Ada Lovelace");
    }

    [Fact]
    public async Task Render_route_with_only_name_keeps_the_default_project_and_template()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/render/pdf?name=Ada");

        AssertSentInput(demo.Api, "getting-started", "welcome", "Ada");
    }

    [Theory]
    [MemberData(nameof(RenderRoutes))]
    public async Task Render_route_with_blank_values_keeps_the_defaults(HttpMethod method, string route)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.SendAsync(
            new HttpRequestMessage(method, $"{route}?project=&template=%20&name="));

        AssertSentInput(demo.Api, "getting-started", "welcome", "SDK Demo");
    }

    [Fact]
    public async Task Render_route_with_an_unknown_template_answers_the_404_error_payload()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/render/pdf?template=does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("code").GetString().Should().Be("TEMPLATE_NOT_FOUND");
        payload.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        using var sent = JsonDocument.Parse(demo.Api.LastBody!);
        sent.RootElement.GetProperty("template").GetString().Should().Be("does-not-exist");
    }

    [Fact]
    public async Task Thumbnails_without_parameters_keep_the_default_width()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/documents/doc_1/thumbnails");

        demo.Api.LastUri!.AbsolutePath.Should().EndWith("/doc_1/thumbnails");
        using var sent = JsonDocument.Parse(demo.Api.LastBody!);
        var thumbnails = sent.RootElement.GetProperty("thumbnails");
        thumbnails.GetProperty("width").GetInt32().Should().Be(240);
        thumbnails.TryGetProperty("format", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Thumbnails_with_a_blank_width_keep_the_default_width()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/documents/doc_1/thumbnails?width=");

        using var sent = JsonDocument.Parse(demo.Api.LastBody!);
        sent.RootElement.GetProperty("thumbnails").GetProperty("width").GetInt32().Should().Be(240);
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public async Task Thumbnails_pass_width_and_format_to_the_sdk(string format)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync($"/documents/doc_1/thumbnails?width=480&format={format}");

        demo.Api.LastUri!.AbsolutePath.Should().EndWith("/doc_1/thumbnails");
        using var sent = JsonDocument.Parse(demo.Api.LastBody!);
        var thumbnails = sent.RootElement.GetProperty("thumbnails");
        thumbnails.GetProperty("width").GetInt32().Should().Be(480);
        thumbnails.GetProperty("format").GetString().Should().Be(format);
    }

    [Theory]
    [InlineData("width=63")]
    [InlineData("width=1201")]
    [InlineData("width=abc")]
    [InlineData("format=gif")]
    public async Task Thumbnails_with_an_out_of_range_value_answer_400_with_a_json_body(string query)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync($"/documents/doc_1/thumbnails?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("code").GetString().Should().Be("INVALID_PARAMETER");
        payload.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        payload.RootElement.GetProperty("message").GetString().Should().NotBeNullOrEmpty();
        demo.Api.LastUri.Should().BeNull("the SDK is not called with a rejected value");
    }

    private static void AssertSentInput(RecordingApi api, string project, string template, string name)
    {
        using var sent = JsonDocument.Parse(api.LastBody!);
        sent.RootElement.GetProperty("project").GetString().Should().Be(project);
        sent.RootElement.GetProperty("template").GetString().Should().Be(template);
        sent.RootElement.GetProperty("data").GetProperty("name").GetString().Should().Be(name);
    }

    private Demo StartDemo()
    {
        var api = new RecordingApi();
        var apiClient = new HttpClient(api, disposeHandler: false) { BaseAddress = new Uri("https://api.stub.invalid") };
        var app = _factory.WithWebHostBuilder(builder =>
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
        return new Demo(api, apiClient, app, app.CreateClient());
    }

    private sealed record Demo(RecordingApi Api, HttpClient ApiClient, WebApplicationFactory<Program> App, HttpClient Client)
        : IDisposable
    {
        public void Dispose()
        {
            Client.Dispose();
            App.Dispose();
            ApiClient.Dispose();
            Api.Dispose();
        }
    }

    private sealed class RecordingApi : HttpMessageHandler
    {
        public string? LastBody { get; private set; }

        public Uri? LastUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            const string body = """
                {"error":"TEMPLATE_NOT_FOUND","detail":"Template not found.","requestId":"req_stub"}
                """;
            return new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
