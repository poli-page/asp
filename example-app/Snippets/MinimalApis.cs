#region rate-limiting-usings
using Microsoft.AspNetCore.RateLimiting;
#endregion
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;

namespace MyApp;

internal static class MinimalApis
{
    public static void OpenApi(RouteGroupBuilder render)
    {
        #region openapi
        render.MapGet("/invoices/{id}.pdf", DownloadInvoiceAsync)
            .WithName("DownloadInvoice")
            .WithSummary("Download an invoice as a PDF.")
            .Produces<byte[]>(StatusCodes.Status200OK, "application/pdf")
            .Produces<PoliPageErrorPayload>(StatusCodes.Status404NotFound, "application/json")
            .Produces<PoliPageErrorPayload>(StatusCodes.Status429TooManyRequests, "application/json");
        #endregion
    }

    public static void RateLimiting(WebApplicationBuilder builder, WebApplication app, RouteGroupBuilder render)
    {
        #region rate-limiting
        builder.Services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("render", limiter =>
            {
                limiter.PermitLimit = 60;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });

        app.UseRateLimiter();

        render.RequireRateLimiting("render");
        #endregion
    }

    public static void OutputCaching(WebApplicationBuilder builder, WebApplication app)
    {
        #region output-caching
        builder.Services.AddOutputCache(options =>
        {
            options.AddPolicy("preview-15m", policy => policy
                .Expire(TimeSpan.FromMinutes(15))
                .SetVaryByRouteValue("id"));
        });

        app.UseOutputCache();

        app.MapGet("/documents/{id}/preview", PreviewDocumentAsync)
            .CacheOutput("preview-15m");
        #endregion
    }

    public static void Cancellation(WebApplication app, RenderInput input)
    {
        #region cancellation
        app.MapGet("/render/heavy", async (
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var pdf = await client.Render.PdfAsync(input, cancellationToken: cancellationToken);
            return PoliPageResults.Pdf(pdf, "heavy.pdf");
        });
        #endregion
    }

    public static void SmokeTestForOperators(WebApplication app)
    {
        #region smoke-operator
        app.MapPoliPageSmokeTest("/poli-page/smoke")
            .RequireAuthorization("Operator")
            .WithTags("Operations");
        #endregion
    }

    public static void AnonymousSmokeTest(WebApplication app)
    {
        #region smoke-anonymous
        app.MapPoliPageSmokeTest()
            .AllowAnonymous();   // silences the startup warning; documents intent
        #endregion
    }

    private static async Task<IResult> DownloadInvoiceAsync(
        string id,
        PoliPageClient client,
        CancellationToken cancellationToken)
    {
        var input = new RenderInput { Project = "billing", Template = "invoice", Data = new { InvoiceId = id } };
        var pdf = await client.Render.PdfAsync(input, cancellationToken: cancellationToken);
        return PoliPageResults.Pdf(pdf, $"invoice-{id}.pdf");
    }

    private static async Task<IResult> PreviewDocumentAsync(
        string id,
        PoliPageClient client,
        CancellationToken cancellationToken)
    {
        var preview = await client.Documents.PreviewAsync(id, cancellationToken: cancellationToken);
        return PoliPageResults.Preview(preview.Html);
    }
}
