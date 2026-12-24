using System.Text.RegularExpressions;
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
    [
        Concepts + "client-access.mdx",
        Concepts + "configuration.mdx",
        Concepts + "minimal-apis.mdx",
        Concepts + "responses.mdx",
        Concepts + "streaming.mdx",
    ];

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
                file.Should().MatchRegex($@"#region {Regex.Escape(region.Value)}\r?\n");
            }
        }
    }

    [Fact]
    public void Readme_links_to_snippet_files_that_exist()
    {
        var files = ReadmeLink().Matches(Read("README.md")).Select(match => match.Groups["file"].Value).ToList();

        files.Should().NotBeEmpty();
        files.Where(file => !File.Exists(Path.Combine(RepositoryFiles.Root, "example-app", file)))
            .Should().BeEmpty();
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));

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
}
