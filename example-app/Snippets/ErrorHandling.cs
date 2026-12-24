#region usings
using System.Globalization;
using PoliPage;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class ErrorHandling
{
    public static void Map(WebApplication app)
    {
        #region endpoint
        // Keep the handler and answer one error family yourself.
        app.MapGet("/invoices/{id}.pdf", async (
            string id,
            PoliPageClient poliPage,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            #region catch
            try
            {
                var pdf = await poliPage.Render.PdfAsync(
                    new RenderInput
                    {
                        Project = "billing",
                        Template = "invoice",
                        Data = new { InvoiceId = id },
                    },
                    cancellationToken: ct);
                return PoliPageResults.Pdf(pdf, $"invoice-{id}.pdf");
            }
            catch (PoliPageValidationException ex)
            {
                // Validation message useful to surface back to the user.
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["template"] = [ex.Message],
                });
            }
            catch (PoliPageRateLimitException ex)
            {
                var retryAfter = ex.RetryAfter ?? TimeSpan.FromSeconds(5);
                httpContext.Response.Headers.RetryAfter =
                    Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            #endregion
        });
        #endregion
    }
}
