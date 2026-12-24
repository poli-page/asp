using System.Text.Json.Nodes;

namespace PoliPage.AspNetCore.IntegrationTests.Contract;

// The harness's own behaviour, on cases written here: no contract file is needed.
public class ImplCaseRunnerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ImplCaseRunnerTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task A_request_body_that_is_not_JSON_is_reported_with_the_other_differences()
    {
        // GET /me sends no body, and the case expects a JSON one.
        var testCase = JsonNode.Parse("""
            {"id":"impl.harness","request":{"method":"GET","path":"/me"},
             "responses":[{"status":404,"json":{"code":"NOT_FOUND","message":"nope"}}],
             "expect":{"status":200,"requests":[{"json":{}}]}}
            """)!.AsObject();

        var problems = await ImplCaseRunner.RunAsync(_factory, testCase);

        problems.Should().Contain(p => p.StartsWith("status: expected 200", StringComparison.Ordinal))
            .And.Contain(p => p.StartsWith("requests[0].json: the body is not JSON", StringComparison.Ordinal));
    }
}
