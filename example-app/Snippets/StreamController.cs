#region usings
using Microsoft.AspNetCore.Mvc;
using PoliPage;
using PoliPage.AspNetCore;
#endregion

namespace MyApp;

[NonController] // Compiled with the example app, but not one of its routes.
#region controller
public class InvoicesController(
    PoliPageClient client,
    PoliPageResponseFactory responses) : ControllerBase
{
    [HttpGet("invoices/{id}.pdf")]
    public async Task<IActionResult> ShowAsync(string id, CancellationToken cancellationToken)
    {
        var stream = await client.Render.PdfStreamAsync(
            new RenderInput
            {
                Project = "billing",
                Template = "invoice",
                Data = new { InvoiceId = id },
            },
            cancellationToken: cancellationToken);

        return responses.PdfStream(stream, $"invoice-{id}.pdf");
    }
}
#endregion
