#region usings
using Microsoft.AspNetCore.Http.HttpResults;
using PoliPage;
#endregion

namespace MyApp;

internal static class PreviewUnion
{
    public static void Map(WebApplication app)
    {
        #region endpoint
        app.MapGet("/documents/{id}/preview", async Task<Results<ContentHttpResult, NotFound>> (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var preview = await client.Documents.PreviewAsync(id, cancellationToken: cancellationToken);

                return TypedResults.Content(preview.Html, "text/html; charset=utf-8");
            }
            catch (PoliPageNotFoundException)
            {
                return TypedResults.NotFound();
            }
        });
        #endregion
    }
}
