#region usings
using Microsoft.AspNetCore.RateLimiting;
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class RenderProgram
{
    public static void Run(string[] args)
    {
        #region program
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddPoliPageAspNetCore(builder.Configuration.GetSection("PoliPage"));
        builder.Services.AddRateLimiter(options =>
            options.AddFixedWindowLimiter("render", limiter =>
            {
                limiter.PermitLimit = 60;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            }));
        // The app also needs its own authentication scheme (AddAuthentication): both policies need
        // a signed-in user.
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("Renderer", policy => policy.RequireAuthenticatedUser())
            .AddPolicy("Operator", policy => policy.RequireRole("Operator"));

        var app = builder.Build();
        app.UseRateLimiter();

        var render = app.MapGroup("/render")
            .RequireAuthorization("Renderer")
            .RequireRateLimiting("render")
            .WithTags("PoliPage");

        render.MapGet("/invoices/{id}.pdf", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var pdf = await client.Render.PdfAsync(
                new RenderInput
                {
                    Project = "billing",
                    Template = "invoice",
                    Data = new { InvoiceId = id },
                },
                cancellationToken: cancellationToken);

            return PoliPageResults.Pdf(pdf, $"invoice-{id}.pdf");
        });

        app.MapPoliPageSmokeTest().RequireAuthorization("Operator");

        app.Run();
        #endregion
    }
}
