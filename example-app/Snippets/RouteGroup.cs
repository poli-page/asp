#region usings
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class RouteGroup
{
    public static void Map(WebApplication app)
    {
        #region group
        var render = app.MapGroup("/render")
            .RequireAuthorization("Renderer")
            .WithTags("PoliPage");

        render.MapGet("/invoices/{id}.pdf", async (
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

        // The group's other routes go the same way:
        // render.MapGet("/statements/{accountId}.pdf", …);
        // render.MapGet("/contracts/{id}.pdf", …);
        #endregion
    }
}
