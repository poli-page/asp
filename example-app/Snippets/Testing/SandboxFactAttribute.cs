#region usings
using System.Text.RegularExpressions;
using Xunit;
#endregion

namespace MyApp.Tests;

#region attribute
// A live-API test that runs only with a sandbox key. xUnit 2 has no runtime skip, so Skip is set at
// discovery and the runner reports the test as skipped instead of passing it without a request.
public sealed class SandboxFactAttribute : FactAttribute
{
    public SandboxFactAttribute()
    {
        if (!IsSandboxKey(Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")))
            Skip = "POLI_PAGE_API_KEY is not a sandbox key (pp_sandbox_ + 32 lowercase hex).";
    }

    // \z, not $: .NET's $ also matches before a final "\n".
    internal static bool IsSandboxKey(string? key) =>
        key is not null && Regex.IsMatch(key, @"^pp_sandbox_[0-9a-f]{32}\z");
}
#endregion
