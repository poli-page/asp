#region usings
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class StreamEndpoint
{
    public static void Map(WebApplication app)
    {
        #region endpoint
        app.MapGet("/invoices/{id}.pdf", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var stream = await client.Render.PdfStreamAsync(
                new RenderInput
                {
                    Project = "billing",
                    Template = "invoice",
                    Data = new { InvoiceId = id },
                },
                cancellationToken: cancellationToken);

            return PoliPageResults.PdfStream(stream, $"invoice-{id}.pdf");
        });
        #endregion
    }
}
