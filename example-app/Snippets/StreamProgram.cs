#region usings
using PoliPage;
using PoliPage.AspNetCore;
using PoliPage.AspNetCore.Results;
#endregion

namespace MyApp;

internal static class StreamProgram
{
    public static void Run(string[] args)
    {
        #region program
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddPoliPageAspNetCore(builder.Configuration.GetSection("PoliPage"));

        var app = builder.Build();

        // The result owns the stream: do not wrap it in a using.
        app.MapGet("/invoices/{id}.pdf", async (
            string id,
            PoliPageClient client,
            CancellationToken cancellationToken) =>
        {
            var stream = await client.Render.PdfStreamAsync(
                new RenderInput
                {
                    Project = "billing",
                    Template = "invoice",
                    Data = new { InvoiceId = id },
                },
                cancellationToken: cancellationToken);

            #region inline
            return PoliPageResults.PdfStream(stream, $"invoice-{id}.pdf", inline: true);
            #endregion
        });

        app.Run();
        #endregion
    }
}
