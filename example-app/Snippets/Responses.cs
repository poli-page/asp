#region usings
using PoliPage;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class Responses
{
    public static void OpenApiMetadata(WebApplication app, byte[] pdf)
    {
        #region openapi-metadata
        app.MapGet("/invoices/{id}.pdf", (string id) =>
            PoliPageResults.Pdf(pdf, $"invoice-{id}.pdf"));
        // OpenAPI sees: 200 application/pdf — no manual .Produces() needed.
        #endregion
    }

    public static void StoredDocument(WebApplication app)
    {
        #region stored-document
        // Redirect to the stored PDF of a document. The presigned URL lives 15 minutes.
        app.MapGet("/documents/{id}/pdf", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var descriptor = await client.Documents.GetAsync(id, cancellationToken: cancellationToken);
            return PoliPageResults.DocumentRedirect(descriptor.PresignedPdfUrl);
        });

        // Show the stored HTML of the same document in the browser.
        app.MapGet("/documents/{id}/html", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var preview = await client.Documents.PreviewAsync(id, cancellationToken: cancellationToken);
            return PoliPageResults.Preview(preview.Html);
        });
        #endregion
    }
}
