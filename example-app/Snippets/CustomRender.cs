#region usings
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class CustomRender
{
    public static void Map(RouteGroupBuilder render)
    {
        #region endpoint
        render.MapPost("/custom", async (
            [FromBody] RenderRequest request,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var pdf = await client.Render.PdfAsync(
                new RenderInput
                {
                    Project = "billing",
                    Template = request.Template,
                    Data = (object?)request.Data ?? new { }, // Data is required: {} when the caller sends none
                },
                cancellationToken: cancellationToken);

            return PoliPageResults.Pdf(pdf, "custom.pdf");
        });
        #endregion
    }
}

#region request
// In Program.cs, type declarations go after the top-level statements.
public sealed record RenderRequest(string Template, JsonElement? Data);
#endregion
