#region usings
using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
#endregion

namespace MyApp.Tests;

#region tests
[Trait("Category", "Integration")]
public class SmokeEndpointTests
{
    [SandboxFact]
    public async Task Smoke_endpoint_round_trips()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/poli-page/smoke");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/pdf");

        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Should().StartWith("%PDF-"u8.ToArray());
        bytes.Length.Should().BeGreaterThan(1024);
    }
}
#endregion
