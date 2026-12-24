using System.Collections.Concurrent;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace PoliPage.AspNetCore.IntegrationTests.Contract;

// Conformance with the Poli Page API contract (https://github.com/poli-page/api-contract).
//
// CI downloads contract.json from the commit api-contract.pin names and sets POLI_CONTRACT to
// its path; without it the suite fails. Every `kind: "impl"` case runs against the example app,
// loaded in-process by WebApplicationFactory, with its SDK pointed at a local HTTP server that
// answers the case's responses in order and records each request (ImplCaseRunner). The SDK keeps
// its default retry settings. The last test fails unless every impl case passed, so none can
// drop out of a green run.
//
// Locally: `POLI_CONTRACT=/path/to/contract.json dotnet test`.

/// <summary>Runs <see cref="ContractTests.Every_impl_case_passed"/> after the cases it counts.</summary>
public sealed class EveryCasePassedLast : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
        => testCases.OrderBy(t => t.TestMethod.Method.Name == nameof(ContractTests.Every_impl_case_passed));
}

[TestCaseOrderer(
    "PoliPage.AspNetCore.IntegrationTests.Contract.EveryCasePassedLast",
    "PoliPage.AspNetCore.IntegrationTests")]
public sealed class ContractTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    /// <summary>The row of a contract that cannot be run, so the failure shows.</summary>
    private const string Unavailable = "(contract unavailable)";

    private static readonly ConcurrentDictionary<string, bool> Passed = new(StringComparer.Ordinal);

    /// <summary>One row per impl case id, in contract order.</summary>
    public static TheoryData<string> Cases
    {
        get
        {
            var contract = ContractFile.Current;
            var data = new TheoryData<string>();
            if (contract.UnavailableReason is not null || contract.ImplIds.Count == 0)
            {
                data.Add(Unavailable);
                return data;
            }

            foreach (var id in contract.ImplIds)
                data.Add(id);
            return data;
        }
    }

    [Fact]
    public void Contract_is_valid()
    {
        var problems = ContractFile.Current.Problems;
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Case(string id)
    {
        var contract = ContractFile.Current;
        if (contract.UnavailableReason is { } reason)
            Assert.Fail(reason);
        Assert.True(contract.ImplCases.TryGetValue(id, out var testCase), $"the contract has no impl case {id}");

        var problems = await ImplCaseRunner.RunAsync(factory, testCase);
        var title = testCase["title"]?.GetValue<string>() ?? id;
        Assert.True(problems.Count == 0, $"{title}\n{string.Join("\n", problems)}");
        Passed.TryAdd(id, true);
    }

    [Fact]
    public void Every_impl_case_passed()
    {
        var ids = ContractFile.Current.ImplIds;
        Assert.NotEmpty(ids);
        Assert.Equal(ids.Order(StringComparer.Ordinal), Passed.Keys.Order(StringComparer.Ordinal));
    }
}
