using System.Diagnostics;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests.Contract;

/// <summary>
/// <c>check-consumer.py</c> of the pinned API contract, which the build downloads (it needs
/// Python 3.9 or later). The script runs at the repository root and reads the contract at
/// <c>POLI_CONTRACT</c>.
/// </summary>
internal static class ContractCheck
{
    /// <summary><c>manifest</c>: the manifest's calls against the contract's demo routes.</summary>
    public static Task<(int ExitCode, string Output)> ManifestAsync(string manifest) =>
        RunScriptAsync(contract: null, "manifest", manifest);

    /// <summary>
    /// <c>docs</c>: every demo route is documented and a moved pin is in the CHANGELOG.
    /// <paramref name="contract"/> replaces the file <c>POLI_CONTRACT</c> names.
    /// </summary>
    public static async Task<(int ExitCode, string Output)> DocsAsync(string? contract = null)
    {
        await FetchReleaseHistoryAsync();
        return await RunScriptAsync(contract, "docs");
    }

    /// <summary><c>pins</c>: the sdk-csharp commit <c>sdk.pin</c> names tests the pinned contract.</summary>
    public static Task<(int ExitCode, string Output)> PinsAsync() =>
        RunScriptAsync(contract: null, "pins", "--sdk", "poli-page/sdk-csharp");

    // The docs check reads the release tags and refuses a shallow clone. CI checks out one commit
    // without them, so fetch that commit's history and the tags. --force: the checkout of a tag writes
    // it as a lightweight one, which the fetch would otherwise refuse to replace with the annotated one.
    private static async Task FetchReleaseHistoryAsync()
    {
        if (await GitAsync("rev-parse", "--is-shallow-repository") != "true")
        {
            return;
        }

        var head = await GitAsync("rev-parse", "HEAD");
        await GitAsync("fetch", "--quiet", "--unshallow", "--tags", "--force", "origin", head);
    }

    private static async Task<string> GitAsync(params string[] arguments)
    {
        var (exitCode, output) = await RunAsync(new ProcessStartInfo("git", arguments));
        return exitCode == 0
            ? output.Trim()
            : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {output}");
    }

    private static Task<(int ExitCode, string Output)> RunScriptAsync(string? contract, params string[] arguments)
    {
        var script = Path.Combine(
            AppContext.BaseDirectory, "api-contract", RepositoryFiles.ContractCommit, "check-consumer.py");
        var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? "python" : "python3", [script, .. arguments]);
        if (contract is not null)
        {
            start.Environment["POLI_CONTRACT"] = contract;
        }

        return RunAsync(start);
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(ProcessStartInfo start)
    {
        start.WorkingDirectory = RepositoryFiles.Root;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await error);
    }
}
