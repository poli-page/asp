namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/me", WhoAmIAsync);
        return endpoints;
    }

    // Who the API key belongs to: its organisation, its environment and how it authenticates.
    private static async Task WhoAmIAsync(HttpContext httpContext)
    {
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        var identity = await client.Auth.WhoAmIAsync(cancellationToken: httpContext.RequestAborted);
        await TypedResults.Ok(identity).ExecuteAsync(httpContext);
    }
}
