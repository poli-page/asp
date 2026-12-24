#region usings
using Microsoft.AspNetCore.HttpOverrides;
#endregion

namespace MyApp;

internal static class ReverseProxy
{
    public static void Use(WebApplication app)
    {
        #region forwarded-headers
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
        });
        app.UseExceptionHandler();
        #endregion
    }
}
