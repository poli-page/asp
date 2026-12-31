# `poli-page/asp` example app

Minimal ASP.NET Core host (net8.0 and net10.0) demonstrating every method of the Poli Page .NET SDK that calls the API, through the integration. Each Minimal API route maps 1:1 to a step in the SDK's canonical demo, and a parallel MVC controller mirrors the response shape through `PoliPageResponseFactory`. `Documents.VerifyBytesAsync` and `Documents.VerifyFileAsync` hash a PDF locally, then make the same call as `Documents.VerifyAsync`: they have no route of their own.

## Setup

```bash
cd example-app
# POLI_PAGE_API_KEY (a pp_sandbox_… key) and the optional POLI_PAGE_BASE_URL are sourced
# from the nearest .env walking up from here, via Scripts/PoliPageWorkspaceEnvFile — no
# per-app .env needed. Real shell exports always win, so you can override inline:
POLI_PAGE_API_KEY=pp_sandbox_… dotnet run -f net10.0

# Or, with a .env in this directory or any parent holding POLI_PAGE_API_KEY:
dotnet run -f net10.0
```

The host listens on `http://localhost:5044` (per `Properties/launchSettings.json`).

## Interactive demo (recommended)

Open **<http://localhost:5044/>** — it answers the shared Poli Page demo explorer (light and Midnight themes). Pick a call in the list, edit its fields under it, run it, and see the handler's real SDK call and the result. "Run all" runs them in order.

- **Render** — PDF, stream, preview and file renders of the welcome template, and who the API key belongs to.
- **Documents** — store a document, then Get / Preview / Thumbnails / Proof / Verify / Delete unlock ("Needs a stored document" until then). "Delete" clears the stored document and locks them again.
- **Errors** — renders the `getting-started` project's `does-not-exist` template; the API answers `404 TEMPLATE_NOT_FOUND`, the SDK throws `PoliPageNotFoundException`, and the integration's error handler answers `404` with the error's `ToPayload()` body. The panel shows its `code`, `message`, `status` and `requestId`.

PDFs render in an embedded viewer and JSON responses pretty-print. Built with vanilla HTML/CSS/JS — no build step, no Razor.

If you'd rather drive the routes manually (curl, scripts, integration tests), the JSON / PDF endpoints below are unchanged and still respond.

## Routes (Minimal API)

| SDK demo step | URL | What it does |
|---|---|---|
| 1. `Render.PdfAsync` | `GET /render/pdf` | Returns the welcome PDF as `application/pdf` (inline). |
| 2. `Render.PdfStreamAsync` | `GET /render/stream` | Same PDF but streamed via `PoliPageResults.PdfStream`. |
| 3. `RenderToFileAsync` | `POST /render/file` | Writes the PDF to `output/welcome.pdf` under the app, and returns its path and size as JSON. |
| `Render.PreviewAsync` | `GET /render/preview` | The welcome document as HTML, without producing a PDF. |
| 5. `Render.DocumentAsync` | `POST /documents` | Stores the document, returns descriptor JSON. |
| 6. `Documents.GetAsync` | `GET /documents/{id}` | 302 to the presigned PDF URL via `PoliPageResults.DocumentRedirect`. |
| 7. `Documents.ThumbnailsAsync` | `GET /documents/{id}/thumbnails` | Page thumbnails as JSON. |
| 8. `Documents.PreviewAsync` | `GET /documents/{id}/preview` | Stored document's HTML preview. |
| 9. `Documents.DeleteAsync` | `DELETE /documents/{id}` | Soft-delete, `204 No Content`. |
| `Documents.ProofAsync` | `GET /documents/{id}/proof` | The signed proof of a stored document, as JSON. |
| `Documents.VerifyAsync` | `GET /documents/{id}/verify` | Reads the document's SHA-256, then lists the documents with that hash. |
| `Auth.WhoAmIAsync` | `GET /me` | Who the API key belongs to, as JSON. |
| 10. Error handling | `GET /errors/not-found` | Renders `getting-started` / `does-not-exist` with `{}`: the API's `404 TEMPLATE_NOT_FOUND` becomes a `404 application/json` answer from the integration's default error handler, with the `ToPayload()` body `{ "code", "message", "status", "requestId" }`. |
| (smoke probe) | `GET /poli-page/smoke` | The integration's `MapPoliPageSmokeTest()` — renders `getting-started/welcome`. |

## Routes (MVC twin — `PoliPageResponseFactory`)

The same render call paired with the MVC factory yields a `FileContentResult` instead of an `IResult`:

| URL | What it does |
|---|---|
| `GET /invoices/{id}.pdf` | Renders `getting-started/welcome` with `Data = { name = "invoice {id}" }` and returns it via `PoliPageResponseFactory.Pdf`. |

## Quick smoke (no browser)

```bash
curl -o welcome.pdf http://localhost:5044/render/pdf
open welcome.pdf
```

If you see a styled welcome PDF, the integration + SDK + your API key all work end-to-end.

## Query parameters

`GET /render/pdf`, `GET /render/stream`, `GET /render/preview`, `POST /render/file` and `POST /documents` read optional `project`, `template` and `name` (sent as `data.name`); they default to `getting-started`, `welcome` and `SDK Demo`. `GET /documents/{id}/thumbnails` reads optional `shortSide` (the short side of each page in pixels, an integer whose bounds the API checks) and `format` (`png`, `jpeg`, `webp`); without them the API's defaults apply, and an invalid value answers 400 `VALIDATION_ERROR` with `{ code, message, status, requestId }`.

```bash
curl -o ada.pdf "http://localhost:5044/render/pdf?name=Ada"
```

## Snippets

`Snippets/` holds the C# the docs show: the concept, getting started and production pages embed named `#region`s of these files (the Testing page also one of `Program.cs`), and the repository README links to them. `Snippets/*.cs` is compiled with the example app, so a snippet that stops compiling fails the build, but nothing calls them: they add no route. `Snippets/Testing/*.cs` is the test code of the Testing page: the integration test project compiles and runs it. `DocsSnippetTests` fails when a page carries an inline C# fence, imports a file or a region that does not exist, or when the README links to a missing file. To change what a page shows, change the region here.

## Architecture notes

- **`Scripts/PoliPageWorkspaceEnvFile.cs`** is invoked by `Program.cs` before `AddPoliPageAspNetCore(...)`. It walks up from the working directory looking for `.env`, parses `KEY=VALUE` lines, and maps the known `POLI_PAGE_*` shell-style names into the hierarchical `PoliPage:*` config keys the SDK + integration options bind from. Real shell exports always win.
- **`Program.cs`** relies on the error handler `AddPoliPageAspNetCore` turns on by default: every `PoliPageException` is answered with its `ToPayload()` body and status. `app.UseExceptionHandler()` is there for the app's other exceptions; the Poli Page answer does not depend on it.
- **`wwwroot/poli-demo/`** is the shared demo page, vendored and stamped (`STAMP.json` lists the sha256 of each file): never edit it here. `Program.cs` serves it under `/poli-demo/` and answers `/` with its `index.html`.
- **`wwwroot/demo-manifest.json`** is the manifest the page reads: the framework, the `PoliPage` SDK and its pinned version, and the demo page's calls, each with its `code`, copied verbatim from the handler. `ExampleAppDemoTests` fails when a `code` drifts from the handler source, when `version` differs from the SDK's at `sdk.pin`, or when a kit file no longer matches `STAMP.json`; `ContractTests` fails when the calls differ from the API contract's demo routes.
- **`Endpoints/{Render,Document,Error,Auth}Endpoints.cs`** group the Minimal API routes. Each handler resolves `PoliPageClient` from `HttpContext.RequestServices` (rather than the typed-parameter Minimal API binder) so the host stays AOT-friendly under `IsAotCompatible=true`.
- **`Controllers/InvoicesController.cs`** demonstrates `PoliPageResponseFactory` via the MVC convention. Wired through `builder.Services.AddControllers()` + `app.MapControllers()`.
