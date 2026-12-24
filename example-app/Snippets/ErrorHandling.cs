#region usings
using System.Globalization;
using PoliPage;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class ErrorHandling
{
    #region handler
    public static async Task<IResult> RenderAsync(
        PoliPageClient poliPage,
        RenderInput input,
        HttpContext httpContext,
        CancellationToken ct)
    {
        #region catch
        try
        {
            var pdf = await poliPage.Render.PdfAsync(input, cancellationToken: ct);
            return PoliPageResults.Pdf(pdf, "invoice.pdf");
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
    }
    #endregion
}
