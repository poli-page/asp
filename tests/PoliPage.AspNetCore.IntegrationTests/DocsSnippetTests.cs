using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Tests;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests;

// The C# these pages show lives in example-app/, where the build compiles it. The docs site embeds
// the files and README.md links to them. Pull-request CI does not build the site, so a reference to a
// file or a region that is not there is caught here.
public partial class DocsSnippetTests
{
    private const string Content = "docs/src/content/docs/";

    // Shell commands, project files, settings, HTTP headers, JSON answers and env files.
    private static readonly string[] OtherLanguages = ["", "bash", "http", "json", "xml"];

    private static readonly string[] SitePages =
        [.. Directory.EnumerateFiles(Path.Combine(RepositoryFiles.Root, Content), "*.mdx", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(RepositoryFiles.Root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];

    // The sections whose pages show C#. The reference lists signatures, and support/ imports files.
    private static readonly string[] SnippetSections = ["concepts/", "getting-started/", "production/"];

    public static TheoryData<string> SnippetPages() => new(SitePages.Where(page =>
        SnippetSections.Any(section => page.StartsWith(Content + section, StringComparison.Ordinal))));

    public static TheoryData<string> Pages() => new([.. SitePages, "README.md"]);

    [Theory]
    [MemberData(nameof(Pages))]
    public void Page_has_no_inline_framework_language_fence(string page)
    {
        var languages = Fence().Matches(Read(page)).Select(fence => fence.Groups["language"].Value);

        languages.Where(language => !OtherLanguages.Contains(language)).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(SnippetPages))]
    public void Docs_page_shows_the_regions_it_imports(string page)
    {
        var source = Read(page);
        var imports = Import().Matches(source).ToDictionary(
            match => match.Groups["name"].Value,
            match => Read("example-app/" + match.Groups["file"].Value));
        var shown = Shown().Matches(source).ToList();

        imports.Should().NotBeEmpty();
        shown.Select(match => match.Groups["name"].Value).Distinct().Should().BeEquivalentTo(imports.Keys);
        foreach (var match in shown)
        {
            var file = imports[match.Groups["name"].Value];
            foreach (Capture region in match.Groups["region"].Captures)
            {
                file.Should().MatchRegex(RegionOpening(region.Value));
            }
        }
    }

    [Fact]
    public void Readme_links_to_snippet_files_and_regions_that_exist()
    {
        var links = Read("README.md").Split('\n')
            .SelectMany(line => ReadmeLink().Matches(line).Select(link => (
                File: link.Groups["file"].Value,
                Regions: ReadmeRegions().Matches(line)
                    .SelectMany(match => match.Groups["region"].Captures.Select(region => region.Value)))))
            .ToList();

        links.Should().NotBeEmpty();
        foreach (var (file, regions) in links)
        {
            regions.Should().NotBeEmpty($"the README names the regions of {file} to read");
            var source = Read("example-app/" + file);
            foreach (var region in regions)
            {
                source.Should().MatchRegex(RegionOpening(region));
            }
        }
    }

    [Fact]
    public void Openapi_snippet_declares_the_pdf_response()
    {
        var builder = WebApplication.CreateBuilder();
        // The handler takes the client from DI. Building the endpoint never resolves it.
        builder.Services.AddSingleton<PoliPageClient>(_ => throw new InvalidOperationException());
        using var app = builder.Build();

        MyApp.MinimalApis.OpenApi(app.MapGroup("/render"));

        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).Single();
        endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>()
            .Should().ContainSingle(response => response.StatusCode == StatusCodes.Status200OK)
            .Which.ContentTypes.Should().Equal("application/pdf");
    }

    [Fact]
    public async Task Handler_off_factory_leaves_the_error_to_the_app()
    {
        using var factory = new HandlerOffFactory();
        factory.Stub.SetException(new PoliPageValidationException(
            PoliPageErrorCode.ValidationError, 422, "missing field"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/invoices/INV-42.pdf");

        // The example app's own UseExceptionHandler() answers, not the Poli Page handler.
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));

    private static string RegionOpening(string region) => $@"#region {Regex.Escape(region)}\r?\n";

    [GeneratedRegex(
        @"^[ \t]*```(?<language>[^\s`]*)[^\n]*\n.*?^[ \t]*```[ \t]*\r?$",
        RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Fence();

    [GeneratedRegex(@"^import (?<name>\w+) from '@example-app/(?<file>[^'?]+)\?raw';", RegexOptions.Multiline)]
    private static partial Regex Import();

    [GeneratedRegex(@"<Code code=\{region\((?<name>\w+)(?:, '(?<region>[\w-]+)')+\)\}")]
    private static partial Regex Shown();

    [GeneratedRegex(@"\]\(https://github\.com/poli-page/asp/blob/main/example-app/(?<file>Snippets/[^)#]+)")]
    private static partial Regex ReadmeLink();

    // The README's form: (region `a`) or (regions `a` and `b`).
    [GeneratedRegex(@"\(regions? (?:(?:, | and )?`(?<region>[\w-]+)`)+\)")]
    private static partial Regex ReadmeRegions();
}
