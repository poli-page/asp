#region usings
using PoliPage.AspNetCore;
#endregion

namespace MyApp;

internal static class Wiring
{
    public static void Run(string[] args)
    {
        #region program
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddPoliPageAspNetCore(builder.Configuration.GetSection("PoliPage"));
        // AddPoliPageAspNetCore also turns on the Poli Page error handler: a PoliPageException is
        // answered with its ToPayload() body and status (see "Errors").
        builder.Services.AddControllers();
        // The app also needs its own authentication scheme (AddAuthentication): the policy needs a
        // signed-in user.
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("Operator", policy => policy.RequireRole("Operator"));

        var app = builder.Build();

        app.UseExceptionHandler();           // for your other exceptions; Poli Page errors don't need it
        app.UseStatusCodePages();            // optional but recommended for 4xx without a body

        app.MapPoliPageSmokeTest()
           .RequireAuthorization("Operator");// or .AllowAnonymous() — see "Smoke testing"

        app.MapControllers();

        app.Run();
        #endregion
    }
}
