namespace PoliPage.AspNetCore.IntegrationTests.Fixtures;

// The repository's files, found from the test's output directory.
internal static class RepositoryFiles
{
    public static string Root { get; } = FindRoot();

    /// <summary>The poli-page/sdk-csharp commit <c>sdk.pin</c> names.</summary>
    public static string SdkCommit => File.ReadAllText(Path.Combine(Root, "sdk.pin")).Trim();

    /// <summary>Where the library's project file checks that commit out.</summary>
    public static string SdkCheckout => Path.Combine(Root, "obj", "sdk-csharp", SdkCommit);

    /// <summary>The poli-page/api-contract commit <c>api-contract.pin</c> names.</summary>
    public static string ContractCommit => File.ReadAllText(Path.Combine(Root, "api-contract.pin"))[..40];

    /// <summary>The manifest the example app's demo page reads.</summary>
    public static string DemoManifest => Path.Combine(Root, "example-app", "wwwroot", "demo-manifest.json");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PoliPage.AspNetCore.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
