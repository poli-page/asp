using PoliPage.AspNetCore.Results;

namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

internal static class RenderEndpoints
{
    public static IEndpointRouteBuilder MapRenderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/render/pdf", RenderPdfAsync);
        endpoints.MapGet("/render/stream", RenderStreamAsync);
        endpoints.MapPost("/render/file", RenderFileAsync);
        endpoints.MapGet("/render/preview", RenderPreviewAsync);

        return endpoints;
    }

    private static async Task RenderPdfAsync(HttpContext httpContext)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var pdf = await client.Render.PdfAsync(DemoInput.FromQuery(httpContext.Request), cancellationToken: httpContext.RequestAborted);
        await PoliPageResults.Pdf(pdf, "welcome.pdf", inline: true).ExecuteAsync(httpContext);
    }

    private static async Task RenderStreamAsync(HttpContext httpContext)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var stream = await client.Render.PdfStreamAsync(DemoInput.FromQuery(httpContext.Request), cancellationToken: httpContext.RequestAborted);
        await PoliPageResults.PdfStream(stream, "welcome-stream.pdf", inline: true).ExecuteAsync(httpContext);
    }

    // The document as HTML, without producing a PDF.
    private static async Task RenderPreviewAsync(HttpContext httpContext)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var preview = await client.Render.PreviewAsync(DemoInput.FromQuery(httpContext.Request), cancellationToken: httpContext.RequestAborted);
        await PoliPageResults.Preview(preview.Html).ExecuteAsync(httpContext);
    }

    private static async Task<IResult> RenderFileAsync(
        PoliPageClient client,
        IWebHostEnvironment environment,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        // The SDK creates the missing output/ directory; a path it cannot write throws
        // io_error, which the default error handler answers 500 with "status": null.
        var path = Path.Combine(environment.ContentRootPath, "output", "welcome.pdf");
        await client.RenderToFileAsync(DemoInput.FromQuery(request), path, cancellationToken: cancellationToken);

        var sizeBytes = new FileInfo(path).Length;
        return TypedResults.Ok(new RenderFileResponse(path, sizeBytes));
    }

    private sealed record RenderFileResponse(string Path, long SizeBytes);
}
