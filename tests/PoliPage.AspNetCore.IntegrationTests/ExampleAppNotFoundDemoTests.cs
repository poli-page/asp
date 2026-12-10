using System.Text.Json;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests;

// The example app's /errors/not-found demo against a canned API answer, so it runs without a
// key (no Category=Integration trait). The live round trip is in RenderAgainstDevelopApiTests.
public class ExampleAppNotFoundDemoTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ExampleAppNotFoundDemoTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Not_found_demo_renders_does_not_exist_and_answers_404_with_the_error_payload()
    {
        using var demo = StubbedDemo.Start(_factory);

        var response = await demo.Client.GetAsync("/errors/not-found");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.EnumerateObject().Select(p => p.Name).Should()
            .Equal("code", "message", "status", "requestId");
        payload.RootElement.GetProperty("code").GetString().Should().Be("TEMPLATE_NOT_FOUND");
        payload.RootElement.GetProperty("message").GetString().Should().Be("Template 'does-not-exist' not found.");
        payload.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        payload.RootElement.GetProperty("requestId").GetString().Should().Be("req_stub");

        using var sent = JsonDocument.Parse(demo.Api.LastBody!);
        sent.RootElement.GetProperty("project").GetString().Should().Be("getting-started");
        sent.RootElement.GetProperty("template").GetString().Should().Be("does-not-exist");
        sent.RootElement.GetProperty("data").GetRawText().Should().Be("{}");
        sent.RootElement.TryGetProperty("version", out _).Should().BeFalse();
    }

    // The stream route awaits Render.PdfStreamAsync (the render and the start of the download)
    // before it returns a result, so a render error is answered before any PDF header is sent.
    [Fact]
    public async Task Stream_route_answers_a_render_error_with_the_payload_not_a_started_pdf()
    {
        using var demo = StubbedDemo.Start(_factory);

        var response = await demo.Client.GetAsync("/render/stream");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        response.Content.Headers.ContentDisposition.Should().BeNull();
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("code").GetString().Should().Be("TEMPLATE_NOT_FOUND");
        payload.RootElement.GetProperty("status").GetInt32().Should().Be(404);
    }
}
