using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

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
    public async Task Documents_store_answers_the_descriptor_with_an_id_the_demo_kit_reads()
    {
        using var demo = StartDemo();
        demo.Api.OkBody = """
            {"documentId":"doc_1","organizationId":"org_1","projectSlug":"getting-started","templateSlug":"welcome",
             "environment":"sandbox","format":"pdf","pageCount":1,"sizeBytes":10,"createdAt":"2026-06-08T00:00:00Z",
             "presignedPdfUrl":"https://stub.invalid/doc_1.pdf","expiresAt":"2026-06-08T00:15:00Z"}
            """;

        using var response = await demo.Client.PostAsync("/documents", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("id").GetString().Should().Be("doc_1");
        payload.RootElement.GetProperty("documentId").GetString().Should().Be("doc_1");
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

    [Fact]
    public async Task Root_answers_the_demo_kit_page()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/html");
        (await response.Content.ReadAsStringAsync()).Should().Be(
            await File.ReadAllTextAsync(Path.Combine(DemoKitDirectory, "index.html")));
    }

    [Theory]
    [InlineData("/poli-demo/demo.js", "text/javascript")]
    [InlineData("/poli-demo/demo.css", "text/css")]
    [InlineData("/poli-demo/fonts/ibm-plex-sans-latin.woff2", "font/woff2")]
    public async Task Demo_kit_assets_are_served_under_poli_demo(string path, string contentType)
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be(contentType);
    }

    [Fact]
    public async Task The_old_demo_page_is_gone()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/demo.html");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Demo_manifest_is_served_as_json()
    {
        using var demo = StartDemo();

        using var response = await demo.Client.GetAsync("/demo-manifest.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        using var served = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        served.RootElement.GetProperty("framework").GetString().Should().Be("ASP.NET Core");
        served.RootElement.GetProperty("calls").GetArrayLength().Should().Be(ManifestCalls().Count);
    }

    [Fact]
    public void Manifest_lists_one_call_per_route_of_the_app()
    {
        var routes = ManifestCalls().Select(call => $"{call.Method} {call.Route}");

        routes.Should().BeEquivalentTo(
            "GET /render/pdf",
            "GET /render/stream",
            "POST /render/file",
            "POST /documents",
            "GET /documents/{id}",
            "GET /documents/{id}/preview",
            "GET /documents/{id}/thumbnails",
            "DELETE /documents/{id}",
            "GET /errors/not-found");
    }

    public static TheoryData<string> ManifestCallIds()
    {
        var ids = new TheoryData<string>();
        foreach (var call in ManifestCalls())
        {
            ids.Add(call.Id);
        }

        return ids;
    }

    [Theory]
    [MemberData(nameof(ManifestCallIds))]
    public void Manifest_code_is_found_verbatim_in_its_handler(string id)
    {
        var call = ManifestCalls().Single(c => c.Id == id);

        NormalizeWhitespace(HandlerSource()).Should().Contain(NormalizeWhitespace(call.Code));
    }

    [Theory]
    [MemberData(nameof(ManifestCallIds))]
    public void Manifest_route_is_mapped_by_the_app(string id)
    {
        var call = ManifestCalls().Single(c => c.Id == id);
        var verb = char.ToUpperInvariant(call.Method[0]) + call.Method[1..].ToLowerInvariant();

        HandlerSource().Should().Contain($"Map{verb}(\"{call.Route}\"");
    }

    [Fact]
    public void Manifest_setup_is_found_verbatim_in_Program()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(ExampleAppDirectory, "wwwroot", "demo-manifest.json")));
        var setup = manifest.RootElement.GetProperty("setup").GetString()!;

        NormalizeWhitespace(File.ReadAllText(Path.Combine(ExampleAppDirectory, "Program.cs")))
            .Should().Contain(NormalizeWhitespace(setup));
    }

    [Fact]
    public void Manifest_names_the_pinned_package_and_its_version()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(ExampleAppDirectory, "wwwroot", "demo-manifest.json")));
        var package = manifest.RootElement.GetProperty("package").GetString();
        var pinned = XDocument.Load(Path.Combine(RepositoryRoot, "Directory.Packages.props"))
            .Descendants("PackageVersion")
            .Single(e => (string?)e.Attribute("Include") == package);

        // The release pins a range ([0.19.0,0.20.0)): its lower bound is the version the manifest shows.
        var minimum = ((string?)pinned.Attribute("Version"))!.TrimStart('[', '(').Split(',')[0].Trim();

        manifest.RootElement.GetProperty("version").GetString().Should().Be(minimum);
    }

    public static TheoryData<string> StampedFiles()
    {
        var files = new TheoryData<string>();
        foreach (var file in StampFiles().Keys)
        {
            files.Add(file);
        }

        return files;
    }

    [Theory]
    [MemberData(nameof(StampedFiles))]
    public async Task Demo_kit_file_matches_its_stamp(string file)
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(DemoKitDirectory, file));

        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant().Should().Be(StampFiles()[file]);
    }

    [Fact]
    public void Every_demo_kit_file_is_stamped()
    {
        var present = Directory.EnumerateFiles(DemoKitDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(DemoKitDirectory, path).Replace('\\', '/'))
            .Where(path => path != "STAMP.json");

        present.Should().BeEquivalentTo(StampFiles().Keys);
    }

    private sealed record ManifestCall(string Id, string Method, string Route, string Code);

    private static string RepositoryRoot { get; } = FindRepositoryRoot();

    private static string ExampleAppDirectory => Path.Combine(RepositoryRoot, "example-app");

    private static string DemoKitDirectory => Path.Combine(ExampleAppDirectory, "wwwroot", "poli-demo");

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PoliPage.AspNetCore.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    private static List<ManifestCall> ManifestCalls()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(ExampleAppDirectory, "wwwroot", "demo-manifest.json")));
        return manifest.RootElement.GetProperty("calls").EnumerateArray()
            .Select(call => new ManifestCall(
                call.GetProperty("id").GetString()!,
                call.GetProperty("method").GetString()!,
                call.GetProperty("route").GetString()!,
                call.GetProperty("code").GetString()!))
            .ToList();
    }

    private static Dictionary<string, string> StampFiles()
    {
        using var stamp = JsonDocument.Parse(File.ReadAllText(Path.Combine(DemoKitDirectory, "STAMP.json")));
        return stamp.RootElement.GetProperty("files").EnumerateObject()
            .ToDictionary(file => file.Name, file => file.Value.GetString()!);
    }

    private static string HandlerSource() => string.Concat(
        Directory.EnumerateFiles(Path.Combine(ExampleAppDirectory, "Endpoints"), "*Endpoints.cs").Select(File.ReadAllText));

    private static string NormalizeWhitespace(string text) =>
        Regex.Replace(text, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(5)).Trim();

    private static void AssertSentInput(StubbedDemo.RecordingApi api, string project, string template, string name)
    {
        using var sent = JsonDocument.Parse(api.LastBody!);
        sent.RootElement.GetProperty("project").GetString().Should().Be(project);
        sent.RootElement.GetProperty("template").GetString().Should().Be(template);
        sent.RootElement.GetProperty("data").GetProperty("name").GetString().Should().Be(name);
    }

    private StubbedDemo StartDemo() => StubbedDemo.Start(_factory);
}
