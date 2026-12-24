#region usings
using System.Net;
using System.Text;
using PoliPage;
#endregion

namespace MyApp.Tests;

#region stub
public sealed class StubPoliPageHttpHandler : DelegatingHandler
{
    public byte[] PdfBytes { get; set; } = "%PDF-1.7\n%stub"u8.ToArray();
    public PoliPageException? NextException { get; private set; }

    public void SetException(PoliPageException ex) => NextException = ex;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (NextException is { } ex) throw ex;

        var path = request.RequestUri!.AbsolutePath;

        // POST /v1/render → descriptor JSON pointing at a stub presigned URL
        if (path.EndsWith("/v1/render", StringComparison.Ordinal))
        {
            var descriptor = $$"""
                {
                  "documentId": "doc_stub",
                  "organizationId": "org_stub",
                  "projectSlug": "getting-started",
                  "templateSlug": "welcome",
                  "environment": "sandbox",
                  "format": "pdf",
                  "pageCount": 1,
                  "sizeBytes": {{PdfBytes.Length}},
                  "createdAt": "2026-06-08T00:00:00Z",
                  "presignedPdfUrl": "https://stub.invalid/storage/doc_stub.pdf",
                  "expiresAt": "2026-06-08T00:15:00Z"
                }
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(descriptor, Encoding.UTF8, "application/json"),
            });
        }

        // GET /storage/... → the canned PDF bytes
        if (path.Contains("/storage/", StringComparison.Ordinal))
        {
            var content = new ByteArrayContent(PdfBytes);
            content.Headers.ContentType = new("application/pdf");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
#endregion
