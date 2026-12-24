#region usings
using Microsoft.AspNetCore.Hosting;
#endregion

namespace MyApp.Tests;

#region factory
public sealed class HandlerOffFactory : PoliPageWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting, not ConfigureAppConfiguration: the flag is read while Program.cs runs.
        builder.UseSetting("PoliPage:AspNetCore:RegisterExceptionHandler", "false");
        base.ConfigureWebHost(builder);
    }
}
#endregion
