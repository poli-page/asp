#region usings
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class InvoiceEndpoint
{
    public static void Map(WebApplication app)
    {
        #region endpoint
        // Minimal API: inject the client, return a static result.
        app.MapGet("/invoices/{id}.pdf", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var pdf = await client.Render.PdfAsync(
                new RenderInput
                {
                    Project = "billing",
                    Template = "invoice",
                    Data = new { InvoiceId = id },
                },
                cancellationToken: cancellationToken);

            return PoliPageResults.Pdf(pdf, $"invoice-{id}.pdf");
        });
        #endregion
    }
}
