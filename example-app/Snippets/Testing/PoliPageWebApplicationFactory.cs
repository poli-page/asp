#region usings
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PoliPage;
#endregion

namespace MyApp.Tests;

#region factory
public class PoliPageWebApplicationFactory : WebApplicationFactory<Program>
{
    public StubPoliPageHttpHandler Stub { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // The host does not start without a key. The stub answers, so any well-formed one does.
        builder.UseSetting("PoliPage:ApiKey", "pp_sandbox_0123456789abcdef0123456789abcdef");
        builder.ConfigureServices(services =>
        {
            // disposeHandler:false so the WebApplication doesn't dispose the singleton
            // stub on shutdown — tests reuse the host across multiple [Fact] methods.
            var stubApi = new HttpClient(Stub, disposeHandler: false)
            {
                BaseAddress = new Uri("https://api.stub.invalid"),
            };
            var stubDownload = new HttpClient(Stub, disposeHandler: false);

            services.RemoveAll<PoliPageClient>();
            services.AddSingleton<PoliPageClient>(sp =>
            {
                var opts = sp.GetRequiredService<IOptions<PoliPageClientOptions>>().Value;
                return new PoliPageClient(opts with
                {
                    HttpClient = stubApi,
                    DownloadHttpClient = stubDownload,
                });
            });
        });
    }
}
#endregion
