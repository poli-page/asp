using System.Diagnostics;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests.Contract;

/// <summary>
/// <c>check-consumer.py manifest</c> of the pinned API contract, which the build downloads (it needs
/// Python 3.9 or later). The script reads the contract at <c>POLI_CONTRACT</c>.
/// </summary>
internal static class ManifestCheck
{
    /// <summary>The script's exit code and what it wrote: one line per problem.</summary>
    public static async Task<(int ExitCode, string Output)> RunAsync(string manifest)
    {
        var script = Path.Combine(
            AppContext.BaseDirectory, "api-contract", RepositoryFiles.ContractCommit, "check-consumer.py");
        var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? "python" : "python3")
        {
            ArgumentList = { script, "manifest", manifest },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await error);
    }
}
