#region usings
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using PoliPage;
using Xunit;
#endregion

namespace MyApp.Tests;

public class ErrorPayloadTests : IClassFixture<PoliPageWebApplicationFactory>
{
    private readonly PoliPageWebApplicationFactory _factory;

    public ErrorPayloadTests(PoliPageWebApplicationFactory factory) => _factory = factory;

    #region validation
    [Fact]
    public async Task Validation_failure_answers_422_with_the_error_payload()
    {
        _factory.Stub.SetException(new PoliPageValidationException(
            PoliPageErrorCode.ValidationError,
            422,
            "template data missing required field 'amount'",
            requestId: "req_123"));

        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/invoices/INV-42.pdf");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        payload.GetProperty("code").GetString().Should().Be(PoliPageErrorCode.ValidationError);
        payload.GetProperty("message").GetString().Should().Be("template data missing required field 'amount'");
        payload.GetProperty("status").GetInt32().Should().Be(422);
        payload.GetProperty("requestId").GetString().Should().Be("req_123");
    }
    #endregion
}
