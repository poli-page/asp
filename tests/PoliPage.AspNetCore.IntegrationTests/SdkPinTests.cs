using System.Reflection;
using PoliPage.AspNetCore.IntegrationTests.Fixtures;

namespace PoliPage.AspNetCore.IntegrationTests;

// sdk.pin names the commit of poli-page/sdk-csharp the library builds against.
public sealed class SdkPinTests
{
    [Fact]
    public void Sdk_pin_holds_one_full_commit()
        => RepositoryFiles.SdkCommit.Should().MatchRegex("^[0-9a-f]{40}$");

    [Fact]
    public void The_SDK_under_test_is_built_from_the_pinned_commit()
    {
        // SourceLink appends the commit a build comes from: "<version>+<commit>".
        var version = typeof(PoliPageClient).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

        version.Should().EndWith($"+{RepositoryFiles.SdkCommit}");
    }

    [Fact]
    public void Api_contract_pin_is_the_pinned_SDK_commits()
        => File.ReadAllText(Path.Combine(RepositoryFiles.Root, "api-contract.pin")).Should().Be(
            File.ReadAllText(Path.Combine(RepositoryFiles.SdkCheckout, "api-contract.pin")));
}
