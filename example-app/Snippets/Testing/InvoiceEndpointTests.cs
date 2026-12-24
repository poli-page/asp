#region usings
using System.Net;
using FluentAssertions;
using Xunit;
#endregion

namespace MyApp.Tests;

#region tests
public class InvoiceEndpointTests : IClassFixture<PoliPageWebApplicationFactory>
{
    private readonly PoliPageWebApplicationFactory _factory;

    public InvoiceEndpointTests(PoliPageWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Get_invoice_returns_pdf()
    {
        _factory.Stub.PdfBytes = "%PDF-1.7\n%fixture"u8.ToArray();

        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/invoices/INV-42.pdf");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/pdf");
        response.Content.Headers.ContentDisposition?.DispositionType.Should().Be("attachment");

        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Should().Equal(_factory.Stub.PdfBytes);
    }
}
#endregion
