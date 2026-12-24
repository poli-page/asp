#region usings
using PoliPage.AspNetCore;
#endregion

namespace MyApp;

internal static class Configuration
{
    public static void PureCode(WebApplicationBuilder builder)
    {
        #region pure-code
        // 1. Pure code: no IConfiguration source.
        builder.Services.AddPoliPageAspNetCore(opts =>
        {
            opts.ApiKey = builder.Configuration["POLI_PAGE_API_KEY"]!;
            opts.MaxRetries = 3;
        });
        #endregion
    }

    public static void Bind(WebApplicationBuilder builder)
    {
        #region bind
        // 2. Bind from IConfiguration (the common case).
        builder.Services.AddPoliPageAspNetCore(builder.Configuration.GetSection("PoliPage"));
        #endregion
    }

    public static void BindThenOverride(WebApplicationBuilder builder)
    {
        #region bind-then-override
        // 3. Both: the binding first, then a code override.
        builder.Services.AddPoliPageAspNetCore(
            builder.Configuration.GetSection("PoliPage"),
            configureClient: opts =>
            {
                opts.MaxRetries = 5; // wins over PoliPage:MaxRetries
                opts.OnRetry = e => Console.WriteLine($"PoliPage retry {e.Attempt}");
            });
        #endregion
    }

    public static void Hooks(WebApplicationBuilder builder)
    {
        #region hooks
        builder.Services.AddPoliPageAspNetCore(
            builder.Configuration.GetSection("PoliPage"),
            configureClient: opts =>
            {
                opts.OnRetry = e => Console.WriteLine($"PoliPage retry {e.Attempt} after {e.Delay}: {e.Reason}");
                opts.OnError = ex => Console.Error.WriteLine($"PoliPage failure: {ex.Message}");
                opts.OnResponse = e => Console.WriteLine($"PoliPage {e.Status} in {e.DurationMs} ms (request id {e.RequestId})");
            });
        #endregion
    }

    public static void WithoutErrorHandler(WebApplicationBuilder builder)
    {
        #region without-error-handler
        builder.Services.AddPoliPageAspNetCore(
            builder.Configuration.GetSection("PoliPage"),
            aspnet => aspnet.RegisterExceptionHandler = false);
        #endregion
    }
}
