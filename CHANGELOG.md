# Changelog

All notable changes to `PoliPage.AspNetCore` are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); the project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- The API error code `UNSUPPORTED_FEATURE` (422, not retried: the call needs a feature the API does not support) reaches the default error handler as `PoliPageValidationException`, with the SDK's status and payload. The error tables (README and docs site) list it.
- With this SDK, a render's descriptor can carry `missing-character`, `ignored-attribute` and `ignored-style` diagnostics, which `POST /documents` of the example app returns.
- With this SDK, `ThumbnailOptions.ShortSide` sets the short side of each thumbnail, whatever the page's orientation. `ThumbnailOptions.Width` is its former name, marked `[Obsolete]`: code that treats warnings as errors has to move to `ShortSide`. The API refuses both together.
- Example app: `GET /render/preview`, `GET /documents/{id}/proof`, `GET /documents/{id}/verify` and `GET /me`.
- Example app: the render routes and `POST /documents` read optional `project`, `template` and `name` from the query; `GET /documents/{id}/thumbnails` reads `shortSide` (the short side of each page in pixels) and `format` and answers 400 `VALIDATION_ERROR` on a bad value, in the SDK's error body shape (`requestId` is `null`); a `shortSide` that is not an integer answers `shortSide must be an integer`, as the API contract has it. Without `shortSide`, the route sends none and the API's default applies (it sent 240).

### Changed
- Example app: the demo page lists "Who am I" (`GET /me`) under Identity (was Render).
- With this SDK, API requests send the `User-Agent` `poli-page-sdk-csharp/<version>` (was `poli-page-sdk-dotnet/<version>`).
- Docs: the client's namespaces are `Render`, `Documents` and `Auth`, and the hand-typed method lists give way to a link to the SDK's client reference. The READMEs say the example app shows every SDK method that calls the API, and the example app's README lists `POST /render/file`.
- Between releases the library builds the `PoliPage` SDK from source (0.33.0), at the sdk-csharp commit `sdk.pin` names (was the 0.19.0 package).
- CI runs the integration cases of the API contract commit that SDK pins (v0.33.0-dev.2), and every case must pass: there is no skip list, and the tests fail without `POLI_CONTRACT`.
- Example app: its JSON answers write enums and timestamps as the API does (`"orientation": "portrait"`, `2026-09-29T09:45:22.000Z`).
- Example app: `/` answers the shared Poli Page demo explorer (vendored in `example-app/wwwroot/poli-demo/`), which reads `/demo-manifest.json`: the demo page's calls, each with the handler's own SDK call as its code sample. A test checks every sample against the handler source, the manifest `version` against the pinned `PoliPage` SDK, and the kit files against `STAMP.json`. `/demo.html` is removed. The contract tests compare its calls with the API contract's demo routes, both ways (this needs Python 3.9 or later), and it now lists `GET /render/preview`, `GET /me`, `GET /documents/{id}/proof` and `GET /documents/{id}/verify`.
- Example app: the default `data.name` of the demo routes is `SDK Demo` (was `PoliPage.AspNetCore`).
- Docs: the C# on the concept, getting started and production pages is embedded from `example-app/`, where the build compiles it (the Testing page's examples also run as tests), and the README links to the snippet files instead of repeating the code. The API reference lists its signatures as inline code. The README and the Minimal APIs page list the example app's routes, and the contract tests fail when a demo route is missing from either.

### Fixed
- Example app: `GET /documents/{id}/thumbnails` sends any integer size (now `shortSide`) to the API, which owns its bounds. It refused a width outside 64 to 1200, which the API accepts from 50 to 2000.
- Docs: the Testing page's examples now work as written: the test factory sets a placeholder API key (the host did not start without one), and `HandlerOffFactory` turns the error handler off with `UseSetting` (`ConfigureAppConfiguration` came too late, so the handler stayed on).

## [0.17.0] - 2026-12-01

Requires the `PoliPage` SDK 0.17 (`[0.17.0,0.18.0)`) and passes the Poli Page API contract v0.17.0. There is no 0.16: the package shares its major.minor with the Poli Page API and had nothing to ship for that minor.

### Changed
- **Breaking:** requires `PoliPage` `[0.17.0,0.18.0)` (was `[0.15.0,0.16.0)`) in `Directory.Packages.props`; the packed `.nuspec` declares the same range.
- API contract v0.17.0 (was v0.15.0): the error codes `API_KEY_EXPIRED` (401, not retried; create a new key in the dashboard and update `POLI_PAGE_API_KEY`) and `PROJECT_OUT_OF_SCOPE` (403, not retried; use a key that includes the project) are new, and `INVALID_API_KEY` now also covers a revoked key, a deleted environment and a disabled or deleted service account. Both new codes reach the default error handler as `PoliPageAuthException`, with the SDK's status and payload.
- CI and the Release workflow run the integration cases of the Poli Page API contract v0.17.0 (was v0.15.0).

### Added
- The error documentation (README and docs site) lists `API_KEY_EXPIRED` and `PROJECT_OUT_OF_SCOPE` under `PoliPageAuthException`.

## [0.15.0] - 2026-11-17

Requires the `PoliPage` SDK 0.15 (`[0.15.0,0.16.0)`) and passes the Poli Page API contract v0.15.0. There is no 0.14: the package shares its major.minor with the Poli Page API and had nothing to ship for that minor.

### Changed
- **Breaking:** requires `PoliPage` `[0.15.0,0.16.0)` (was `[0.13.0,0.14.0)`) in `Directory.Packages.props`; the packed `.nuspec` declares the same range.
- Contract tests: CI runs the integration cases of the Poli Page API contract v0.15.0 (was v0.13.0). Its integration cases are unchanged.

## [0.13.1] - 2026-11-05

### Added
- Documentation site at <https://poli-page.github.io/asp/> (Astro Starlight, in `docs/`): install, quick start, configuration, client access, response helpers, Minimal API patterns, streaming, errors, observability, testing, API reference and migration. It replaces `docs/minimal-apis.md`, `docs/responses.md`, `docs/streaming.md` and `docs/testing.md`.
- CodeQL workflow, and test coverage uploaded to Codecov from the Ubuntu / `net10.0` CI leg.

### Fixed
- `PoliPageResponseFactory` (MVC) now writes `Cache-Control` from `DefaultCacheControl` and `X-Content-Type-Options: nosniff` when `SetNoSniffHeader` is on, on `Pdf`, `PdfStream` and `Preview`, as `PoliPageResults` does. It ignored both options before, so MVC answers carried neither header unless the action set them.
- `PoliPageResponseFactory.Pdf` / `PdfStream` with `inline: true` and a filename now write `Content-Disposition: inline; filename=...`, as `PoliPageResults` does. They wrote no `Content-Disposition` before.

## [0.13.0] - 2026-11-04

First release on NuGet. It requires the `PoliPage` SDK 0.13 (`[0.13.0,0.14.0)`) and passes the Poli Page API contract v0.13.0. The package shares its major.minor with the Poli Page API, so its first version is 0.13.0; a 0.11.0 was prepared and never published, and neither was the `0.1.0` pre-release. The *Changed (breaking)*, *Changed*, *Removed* and *Fixed* entries below describe what changed during those lines.

### Added
- `services.AddPoliPageAspNetCore(...)` — three overloads (callback / `IConfiguration` section / `IConfiguration` + callback). Composes the SDK's `AddPoliPage(...)` with this package's services; idempotent under both the symmetric "double `AddPoliPageAspNetCore`" call and the "SDK-first, then `AddPoliPageAspNetCore`" call.
- `PoliPageResults` — static class returning `IResult` for Minimal APIs: `Pdf`, `PdfStream`, `Preview`, `DocumentRedirect`. Sets `Content-Type`, RFC 5987-encoded `Content-Disposition`, `Cache-Control: no-store, private`, and `X-Content-Type-Options: nosniff`. Every result also implements `IEndpointMetadataProvider` so OpenAPI generators (`Microsoft.AspNetCore.OpenApi`, Swashbuckle) auto-discover the status code and content type.
- `PoliPageResponseFactory` — DI-resolvable factory returning `IActionResult` for MVC controllers. Same four methods. Stays thin and delegates to MVC's built-in `FileContentResult`, `FileStreamResult`, `ContentResult`, `RedirectResult`.
- Default error handler for `PoliPageException`, answering with the SDK's `ToPayload()` JSON (status, body and registration under *Changed (breaking)*), and `app.UsePoliPageExceptionHandler()` to place its middleware explicitly. The JSON is written with a `System.Text.Json` source-generated `JsonSerializerContext` (AOT-safe).
- `app.MapPoliPageSmokeTest("/poli-page/smoke")` — endpoint rendering `getting-started/welcome` for post-deploy verification. Logs a one-time `EventId 2001` warning at startup when the endpoint is registered without `.RequireAuthorization(...)` or `.AllowAnonymous()` — quota protection in production.
- `PoliPageAspNetCoreOptions` — `DefaultCacheControl`, `SetNoSniffHeader`, `RegisterExceptionHandler`, `AddProblemDetailsService`. Bindable from `IConfiguration` under `PoliPage:AspNetCore`. A missing or empty `PoliPage:ApiKey` fails host startup (`ValidateOnStart`).
- Example ASP.NET Core app at `example-app/` covering every public SDK method through Minimal API + MVC endpoints. Interactive single-page dashboard at `/demo.html`. Workspace `.env` loader maps shell-style `POLI_PAGE_*` env vars into the `PoliPage:*` config tree the SDK options bind from.
- CI matrix: `net8.0` / `net10.0` × Ubuntu/Windows + `net10.0` × macOS (5 cells): format, build, unit and contract tests, pack.
- Release workflow (`.github/workflows/release.yml`): a `vX.Y.Z` tag checks the version and the CHANGELOG, runs the checks and packs; the `publish` job waits for approval on the `nuget-release` environment, then pushes to nuget.org (Trusted Publishing / OIDC) and creates the GitHub Release.
- API contract tests: the integration cases (`impl.*`) of the Poli Page API contract v0.13.0, including `impl.invalid-response`, run against the example app in CI and in the release workflow, on every OS and target framework, from the pinned `poli-page/api-contract` action. `tests/contract-skip.json` lists the cases allowed to fail (none).
- Release workflow: the tag's major.minor must be the pinned API contract's (a stable contract tag on the commit `ci.yml` pins, not the comment next to it; `release.yml` must pin the same commit) and the required `PoliPage` SDK's (`[X.Y.0,X.(Y+1).0)` as MSBuild evaluates it for each target framework, and in the packed `.nuspec`), checked by `scripts/check-release-versions.sh`; the error names both versions.
- Dependabot: GitHub Actions daily (the API contract in its own group, without the cooldown) and NuGet weekly.
- Startup warning when `ApiKey` does not match `pp_{env}_{32 lowercase hex}` (`EventId` 3001). The host still starts and the API stays the authority on keys; the warning names the expected format and shows no part of the key, not even the `pp_{env}_` prefix. A missing or empty key still fails startup.

### Changed (breaking)
- Requires the `PoliPage` SDK `[0.13.0,0.14.0)` (`>= 0.13.0` and `< 0.14`). With it, a 2xx from the API whose body is not JSON (usually from a proxy) throws `PoliPageInvalidResponseException`, code `invalid_response` (was a raw `System.Text.Json.JsonException`), which the error handler answers `502`; a `RenderToFileAsync` that cannot write its file throws code `io_error` (was a raw `IOException` or `UnauthorizedAccessException`), answered `500` with `"status": null`; and the PDF download is bounded by `RequestTimeout` (an idle timeout for `PdfStreamAsync` and `RenderToFileAsync`).
- Environment API keys (since the SDK 0.11): an API key is `pp_{env}_{32 lowercase hex}` and selects the environment (`pp_sandbox_…`, `pp_live_…`, or one created on Pro+ such as `pp_staging_…`); the old test-key prefix is gone. There are no template versions: inputs are `RenderInput` with no `Version`.
- The error handler answers a `PoliPageException` with the SDK's `ToPayload()` instead of RFC 7807 ProblemDetails: status `ToPayload().Status` (the API's status, `503` for `network_error`, `504` for `timeout`, `502` for `invalid_response`), or `500` when the SDK knows none (as for `aborted` and `io_error`); body exactly `{ "code", "message", "status", "requestId" }` as `application/json`, with `null` for an unknown status or request id. The keys are the SDK's own: the package forwards `ToPayload()` as is and applies no naming policy of its own. A rate-limit error also sets `Retry-After`. The same body as every other Poli Page framework integration.
- The error handler is on by default whether or not the app calls `app.UseExceptionHandler()`: `AddPoliPageAspNetCore` registers it as an `IExceptionHandler`, as a developer exception page filter, and as a middleware at the start of the pipeline. `PoliPageAspNetCoreOptions.RegisterExceptionHandler = false` (`PoliPage:AspNetCore:RegisterExceptionHandler`) turns it off; `app.UsePoliPageExceptionHandler()` still places the middleware explicitly. Each answered error is logged once (`EventId` 1002: code, HTTP status and request id, with the exception; `Error` for a 5xx answer, `Warning` otherwise).
- Removed `PoliPageAspNetCoreOptions.ProblemDetailsTypeUri` and `IncludeRequestIdInProblemDetails`, which only shaped the ProblemDetails answer.
- `MapPoliPageSmokeTest` renders `getting-started/welcome` without a version. The project is published into every organization's `sandbox` environment, so the smoke endpoint works out of the box with a sandbox key.
- Payment grace is `403 ORGANIZATION_PAYMENT_GRACE`, a `PoliPageAuthException` (the SDK dropped `PoliPagePaymentRequiredException`); `PoliPageGoneException` (410) carries `DOCUMENT_GONE`.
- `Microsoft.Extensions.Configuration.Binder` 10.0.9 → 10.0.14, matching the `Microsoft.Extensions.*` floor `PoliPage` 0.13.0 brings in (NU1605 otherwise).
- Example app: `GET /errors/not-found` answers through the default error handler: `404` with the `ToPayload()` body (code `TEMPLATE_NOT_FOUND`). The example app now targets `net8.0` and `net10.0`, like the library (`dotnet run -f net10.0`).

### Changed
- Example app: `POST /render/file` leaves creating `output/` to `RenderToFileAsync`, so a path it cannot write reaches the error handler as `io_error`.
- `PoliPageResults.Pdf` / `PdfStream` now build `Content-Disposition` with ASP.NET Core's `ContentDispositionHeaderValue.SetHttpFileName` (the helper MVC's `FileResult` uses), so the Minimal API and MVC surfaces emit the same header: always the dual `filename=…; filename*=UTF-8''…` form, with the ASCII `filename` left unquoted when it is a plain token (`attachment; filename=invoice.pdf; filename*=UTF-8''invoice.pdf`).

### Removed
- Example app: `GET /render/preview` and `GET /invoices/{id}/preview` (the SDK dropped `Render.PreviewAsync`), with their dashboard button and README rows. `GET /documents/{id}/preview` (`Documents.PreviewAsync`) stays.
- Example app: `GET /errors/bad-version`, replaced by `GET /errors/not-found`, a real render of `getting-started` / `does-not-exist` with `{}`. The dashboard shows the error's `code`, `message`, `status` and `requestId`.

### Fixed
- `PoliPageResults.Pdf` / `PdfStream`: the `Content-Disposition` filename now has `\` escaped as well as `"` (a trailing backslash used to escape the closing quote), and control characters (CR/LF, TAB, DEL, C1) are stripped instead of surviving as `_` / `%0D%0A`. A filename made only of control characters throws `ArgumentException`, like an empty one.
- `PoliPageResponseFactory.Pdf` / `PdfStream`: control characters are stripped from `FileDownloadName`.
- Build: `Microsoft.SourceLink.GitHub` 8.0.0 → 10.0.303 (its `Microsoft.Build.Tasks.Git` 8.0.0 is flagged by GHSA-23fw-v26w-5fgq, which failed restore under `TreatWarningsAsErrors`).

### Deferred
- `IHealthChecksBuilder.AddPoliPage(...)` — the SDK does not yet expose a cheap `PingAsync` probe, and shipping a probe that renders the full welcome template per poll would burn API quota. Until then, the README documents an `IHttpClientFactory`-based health check probing the smoke endpoint URL.

### Notes
- Requires `PoliPage` (the SDK) 0.13.x, `[0.13.0,0.14.0)`, referenced via Central Package Management.
- ASP.NET Core 8 (LTS) and 10 (LTS) only. No `netstandard2.0`, no .NET Framework. .NET Framework consumers use the bare `PoliPage` SDK.
- `<IsAotCompatible>true</IsAotCompatible>` is set on `net10.0`. All logging routes through `[LoggerMessage]` source-gen.

[Unreleased]: https://github.com/poli-page/asp/compare/v0.17.0...HEAD
[0.17.0]: https://github.com/poli-page/asp/compare/v0.15.0...v0.17.0
[0.15.0]: https://github.com/poli-page/asp/compare/v0.13.1...v0.15.0
[0.13.1]: https://github.com/poli-page/asp/compare/v0.13.0...v0.13.1
[0.13.0]: https://github.com/poli-page/asp/releases/tag/v0.13.0
