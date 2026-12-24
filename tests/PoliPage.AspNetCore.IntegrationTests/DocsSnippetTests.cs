using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests;

// The C# these pages show lives in example-app/, where the build compiles it. The docs site embeds
// the files and README.md links to them. Pull-request CI does not build the site, so a reference to a
// file or a region that is not there is caught here.
public partial class DocsSnippetTests
{
    private const string Concepts = "docs/src/content/docs/concepts/";

    // Shell commands, project files, settings, HTTP headers, JSON answers and env files.
    private static readonly string[] OtherLanguages = ["", "bash", "http", "json", "xml"];

    private static readonly string[] SitePages =
        [.. Directory.EnumerateFiles(Path.Combine(RepositoryFiles.Root, Concepts), "*.mdx")
            .Select(file => Concepts + Path.GetFileName(file))
            .Order(StringComparer.Ordinal)];

    public static TheoryData<string> DocsPages() => new(SitePages);

    public static TheoryData<string> Pages() => new([.. SitePages, "README.md"]);

    [Theory]
    [MemberData(nameof(Pages))]
    public void Page_has_no_inline_framework_language_fence(string page)
    {
        var languages = Fence().Matches(Read(page)).Select(fence => fence.Groups["language"].Value);

        languages.Where(language => !OtherLanguages.Contains(language)).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(DocsPages))]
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
