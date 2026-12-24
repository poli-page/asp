#region usings
using Microsoft.AspNetCore.Mvc;
using PoliPage;
using PoliPage.AspNetCore;
#endregion

namespace MyApp;

[NonController] // Compiled with the example app, but not one of its routes.
#region controller
// MVC: inject the client and the response factory.
public class ReportsController(
    PoliPageClient client,
    PoliPageResponseFactory responses) : ControllerBase
{
    [HttpGet("reports/{id}.pdf")]
    public async Task<IActionResult> ShowAsync(string id, CancellationToken cancellationToken)
    {
        var pdf = await client.Render.PdfAsync(
            new RenderInput
            {
                Project = "billing",
                Template = "invoice",
                Data = new { InvoiceId = id },
            },
            cancellationToken: cancellationToken);

        return responses.Pdf(pdf, $"report-{id}.pdf");
    }
}
#endregion
