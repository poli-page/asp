using PoliPage;

namespace MyApp;

internal static class RequestServices
{
    public static PoliPageClient Resolve(HttpContext httpContext)
    {
        #region resolve-client
        var client = httpContext.RequestServices.GetRequiredService<PoliPageClient>();
        #endregion
        return client;
    }
}
