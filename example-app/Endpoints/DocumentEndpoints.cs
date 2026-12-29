using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using PoliPage.AspNetCore.Results;

namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

internal static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapPost("/documents", CreateAsync);
        endpoints.MapGet("/documents/{id}", GetAsync);
        endpoints.MapGet("/documents/{id}/preview", PreviewAsync);
        endpoints.MapGet("/documents/{id}/thumbnails", ThumbnailsAsync);
        endpoints.MapGet("/documents/{id}/proof", ProofAsync);
        endpoints.MapGet("/documents/{id}/verify", VerifyAsync);
        endpoints.MapDelete("/documents/{id}", DeleteAsync);

        return endpoints;
    }

    private static async Task CreateAsync(HttpContext httpContext)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var descriptor = await client.Render.DocumentAsync(
            DemoInput.FromQuery(httpContext.Request),
            cancellationToken: httpContext.RequestAborted);

        // The descriptor's fields, plus the `id` the demo kit keeps to unlock the calls that need a stored document.
        var json = httpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var payload = JsonSerializer.SerializeToNode(descriptor, json)!.AsObject();
        payload["id"] = descriptor.DocumentId;
        await TypedResults.Ok(payload).ExecuteAsync(httpContext);
    }

    private static async Task GetAsync(HttpContext httpContext, string id)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var descriptor = await client.Documents.GetAsync(id, cancellationToken: httpContext.RequestAborted);
        // 302 to the presigned URL: a browser navigation follows it, but a cross-origin fetch (the demo
        // kit's) is blocked by CORS, as the storage does not answer Access-Control-Allow-Origin.
        await PoliPageResults.DocumentRedirect(descriptor.PresignedPdfUrl).ExecuteAsync(httpContext);
    }

    private static async Task PreviewAsync(HttpContext httpContext, string id)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var preview = await client.Documents.PreviewAsync(id, cancellationToken: httpContext.RequestAborted);
        await PoliPageResults.Preview(preview.Html).ExecuteAsync(httpContext);
    }

    private static async Task ThumbnailsAsync(HttpContext httpContext, string id)
    {
        var options = DemoInput.ThumbnailsFromQuery(httpContext.Request, out var error);
        if (options is null)
        {
            await TypedResults.Json(
                    new { code = "VALIDATION_ERROR", message = error, status = StatusCodes.Status400BadRequest, requestId = (string?)null },
                    statusCode: StatusCodes.Status400BadRequest)
                .ExecuteAsync(httpContext);
            return;
        }

        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var thumbnails = await client.Documents.ThumbnailsAsync(
            id,
            options,
            cancellationToken: httpContext.RequestAborted);
        await TypedResults.Ok(thumbnails).ExecuteAsync(httpContext);
    }

    private static async Task ProofAsync(HttpContext httpContext, string id)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var proof = await client.Documents.ProofAsync(id, cancellationToken: httpContext.RequestAborted);
        await TypedResults.Ok(proof).ExecuteAsync(httpContext);
    }

    // Asks the API which documents have the same PDF hash as this one.
    private static async Task VerifyAsync(HttpContext httpContext, string id)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var descriptor = await client.Documents.GetAsync(id, cancellationToken: httpContext.RequestAborted);
        // A descriptor without a hash sends "", which the API refuses with 400 VALIDATION_ERROR.
        var result = await client.Documents.VerifyAsync(
            descriptor.Sha256 ?? string.Empty,
            cancellationToken: httpContext.RequestAborted);
        await TypedResults.Ok(result).ExecuteAsync(httpContext);
    }

    private static async Task DeleteAsync(HttpContext httpContext, string id)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        await client.Documents.DeleteAsync(id, cancellationToken: httpContext.RequestAborted);
        await TypedResults.NoContent().ExecuteAsync(httpContext);
    }
}
