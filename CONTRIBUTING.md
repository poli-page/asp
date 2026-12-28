# Contributing to PoliPage.AspNetCore

Thanks for your interest in improving this package. This guide covers setup, tests, and conventions.

## Setup

```bash
dotnet restore
```

The `PoliPage` SDK is built from source, at the [sdk-csharp](https://github.com/poli-page/sdk-csharp) commit `sdk.pin` names: the first restore fetches it into `obj/sdk-csharp/<commit>`, so it needs `git` and network access. To move to another commit, change `sdk.pin` and copy that commit's `api-contract.pin` over this one (a test compares them).

Set `POLI_PAGE_API_KEY` to a `pp_sandbox_…` key (and optionally `POLI_PAGE_BASE_URL`) before running integration tests. The runner reports them as skipped unless the key is a well-formed sandbox key (`pp_sandbox_` plus 32 lowercase hex), so they never spend quota in a counted environment.

## Tests

Unit + WebApplicationFactory tests, the contract cases included, so they need `POLI_CONTRACT` (see [Contract tests](#contract-tests)):

```bash
POLI_CONTRACT=/path/to/contract.json dotnet test --filter "Category!=Integration"
```

Unit tests alone, without a contract file:

```bash
dotnet test tests/PoliPage.AspNetCore.Tests
```

Watch mode:

```bash
dotnet watch --project tests/PoliPage.AspNetCore.Tests test
```

Integration tests (real-API round-trip):

```bash
dotnet test --filter "Category=Integration"
```

Integration tests are reported as skipped unless `POLI_PAGE_API_KEY` is a well-formed sandbox key (`pp_sandbox_` plus 32 lowercase hex).

### Contract tests

`tests/PoliPage.AspNetCore.IntegrationTests/Contract` runs the integration cases (`impl.*`) of the [Poli Page API contract](https://github.com/poli-page/api-contract) against the example app (loaded with `WebApplicationFactory<Program>`), its SDK pointed at a local mock server that answers each case's responses. CI downloads the commit `api-contract.pin` names and runs them on every leg. Locally, download that commit's `contract.json` and point `POLI_CONTRACT` at it:

```bash
sha=$(cut -d ' ' -f 1 api-contract.pin)
curl -fsSL -o /tmp/contract.json "https://raw.githubusercontent.com/poli-page/api-contract/$sha/contract.json"
POLI_CONTRACT=/tmp/contract.json dotnet test tests/PoliPage.AspNetCore.IntegrationTests --filter "Category!=Integration"
```

Every `impl.*` case must pass: there is no skip list, and without `POLI_CONTRACT` the contract tests fail.

The same tests compare `example-app/wwwroot/demo-manifest.json` with the contract's demo routes (`implDemo`), both ways, with the contract's `check-consumer.py`. The build downloads it from the pinned commit; running it needs Python 3.9 or later (`python3`, or `python` on Windows).

The script's `docs` check also runs there (`ContractCheck.DocsAsync`): every demo route must be listed both in `README.md` and on the docs site, and a moved `api-contract.pin` must have a CHANGELOG "Unreleased" entry, or an entry in the section of a version not tagged yet, as cut by [the release steps](#per-release). It compares with the last release tag, so on a shallow clone the test first fetches the history and the tags from `origin`.

## Lint, build, pack

```bash
dotnet format --verify-no-changes       # check formatting
dotnet format                           # apply fixes
dotnet build -c Release                 # build
dotnet pack -c Release                  # produce .nupkg
```

CI runs the same commands on `net8.0` + `net10.0` × Ubuntu/Windows + `net10.0` × macOS, with the contract tests.

The Ubuntu / `net10.0` leg also uploads the unit-test coverage (coverlet, Cobertura) to Codecov, and a separate CodeQL workflow scans the C# code on every push and pull request to `main` and weekly.

## Docs site

The documentation site is an Astro Starlight project in `docs/` (the pages are `docs/src/content/docs/**/*.mdx`), published to <https://poli-page.github.io/asp/> by `.github/workflows/docs.yml` when a stable release succeeds, from its tag, and only if that tag is the newest. To deploy the newest release again, run the workflow by hand with its tag. Pull requests only build the site. `docs/src/preset/` is a vendored copy of the shared Poli Page preset: do not edit it (see its README). The .NET build never reads `docs/`.

The C# on the concept, getting started and production pages is not written in them: it lives in `example-app/`, mostly under `Snippets/`, and a page embeds a `#region` of a file with `<Code code={region(file, 'name')} lang="csharp" />` (`docs/src/region.js`). The example app compiles those files, except `Snippets/Testing/`: that is the test code the Testing page shows, which the integration tests compile and run. `DocsSnippetTests` fails on an inline C# fence in any page or the README. The API reference lists its signatures as inline code, which no test compares with the library.

To build the site locally: `cd docs && npm ci && npm run build`. `docs/sdk-surface-audit-2026-06-01.md` is an internal audit, not a site page.

## Pull requests

- Branch off `main`; open the PR against `main`.
- Keep PRs focused — one feature or fix per PR.
- Add an entry under `## [Unreleased]` in `CHANGELOG.md`.
- Match the existing code style; `dotnet format` will flag drift.
- All public symbols carry XML doc comments — IntelliSense and the auto-generated API reference depend on them.

## Releasing

### Versions

`PoliPage.AspNetCore` shares its major.minor with the Poli Page API: package `0.17.x` talks to API `0.17`, passes the [API contract](https://github.com/poli-page/api-contract) `v0.17.0`, and requires the `PoliPage` SDK of the same minor, `[0.17.0,0.18.0)` in `Directory.Packages.props` (NuGet reads it as `>= 0.17.0` and `< 0.18`; a bare `0.17.0` would mean `>= 0.17.0` and let a consumer resolve 0.18 or 1.x). Between releases, `main` builds the SDK from source instead (see [Setup](#setup)). Patch numbers are free: a fix to the package alone is a patch, whatever the API's or the SDK's patch. A change of the API contract, a new feature, and a raise of the minimum .NET or ASP.NET Core version are each a minor. The package may skip minors when it has nothing to ship for one. The Release workflow refuses a tag whose major.minor differs from the contract version pinned in `api-contract.pin` (and `release.yml`, which must pin the same commit) or from the `PoliPage` range, as MSBuild evaluates it and as the packed `.nuspec` declares it.

### How a release runs

Nothing publishes without a maintainer's approval. Pushing a `vX.Y.Z` tag runs `.github/workflows/release.yml`: its `build` job checks that the tag matches `<Version>` in `Directory.Build.props` and that `CHANGELOG.md` has a `## [X.Y.Z]` section, and runs `scripts/check-release-versions.sh`: the pinned API contract commit must carry a stable tag `vX.Y.Z` of the tag's major.minor (the `vX.Y.Z` label next to the commit is not trusted), and `PoliPage` must be required as `[X.Y.Z,X.(Y+1).0)` of the tag's major.minor on every target framework; the error names both versions. It then runs format, build, the unit and contract tests (pinned `poli-page/api-contract`), packs the library and checks the packed `.nuspec`'s `PoliPage` range the same way. Its `publish` job then waits for approval on the `nuget-release` environment, and only on approval pushes the package to nuget.org (Trusted Publishing / OIDC) and creates the GitHub Release from the version's `CHANGELOG.md` section.

The package is [`PoliPage.AspNetCore`](https://www.nuget.org/packages/PoliPage.AspNetCore) on nuget.org. Only the library ships: the `.nupkg` holds `lib/net8.0` and `lib/net10.0` (assembly with its PDB embedded, and XML docs), the README and the package metadata; there is no separate symbol package. The README is the package page and links its code on `main`, so the page of an older version shows the snippets of `main`. The example app and the tests are `IsPackable=false`.

### One-time setup (before the first release)

1. On nuget.org, signed in as the account that owns [`PoliPage`](https://www.nuget.org/packages/PoliPage), open **Trusted Publishing** and add a policy: repository owner `poli-page`, repository `asp`, workflow file `release.yml`, environment `nuget-release`. Under **Select Scopes**, choose **Push new packages and package versions** (a policy limited to new versions rejects the first push of a new ID) with a package glob that matches `PoliPage.AspNetCore` (that exact ID, or `PoliPage.*`).
2. In this repo, **Settings → Environments → New environment** `nuget-release`, with **Required reviewers** set to the maintainers who approve releases (and, optionally, deployment tags limited to `v*.*.*`).
3. In this repo, **Settings → Secrets and variables → Actions**, add the repository secret `NUGET_USER`: the nuget.org profile name of the individual user who owns the policy (not the organization, not an email), the same value `poli-page/sdk-csharp` uses.

### Per release

1. Bump `<Version>` in `Directory.Build.props`.
2. Move `[Unreleased]` to `[X.Y.Z] - YYYY-MM-DD` in `CHANGELOG.md` and fix the compare links at the bottom.
3. If the release breaks the public surface (a minor bump while on 0.x, a major bump from 1.0 on), add a section to `MIGRATION.md`.
4. Go back to the `PoliPage` package of nuget.org (the Release workflow refuses a tag while the library references the SDK's project): in `src/PoliPage.AspNetCore/PoliPage.AspNetCore.csproj`, replace the `ProjectReference` with `<PackageReference Include="PoliPage" />` (its version goes in `Directory.Packages.props`) and remove the `FetchPoliPageSdk` target, its properties and the `InitialTargets` attribute of `<Project>`; remove `ShouldUnsetParentConfigurationAndPlatform` from `Directory.Build.props`; delete `sdk.pin`, `SdkPinTests` and the SDK members of `RepositoryFiles`; and make the manifest version test of `ExampleAppDemoTests` read `Directory.Packages.props`.
5. For a new minor `X.Y`: require `PoliPage` `[X.Y.0,X.(Y+1).0)` in `Directory.Packages.props`, set `version` in `example-app/wwwroot/demo-manifest.json` to the new `PoliPage` version (a test checks it), pin the API contract's `vX.Y.Z` commit in `api-contract.pin`, update the compatibility table in `README.md`, and check them with `./scripts/check-release-versions.sh X.Y.Z` (it needs the .NET SDK, `jq` and network access to list the contract's tags).
6. Merge the release commit to `main`.
7. Run the pre-flight checks locally:
   ```bash
   dotnet format --verify-no-changes
   dotnet build --configuration Release -warnaserror
   POLI_CONTRACT=/path/to/contract.json \
     dotnet test --configuration Release --no-build --filter "Category!=Integration"
   dotnet pack src/PoliPage.AspNetCore/PoliPage.AspNetCore.csproj --configuration Release --no-build --output ./nupkg
   ./scripts/check-release-versions.sh X.Y.Z ./nupkg/PoliPage.AspNetCore.X.Y.Z.nupkg
   ```
8. Inspect the package contents (`unzip -l ./nupkg/PoliPage.AspNetCore.X.Y.Z.nupkg`).
9. Tag the release commit on `main` and push the tag: `git tag vX.Y.Z && git push origin vX.Y.Z`.
10. Approve the `publish` job in the Actions run (environment `nuget-release`). It pushes to nuget.org and creates the GitHub Release.
11. Go back to building the SDK from source (see [Setup](#setup)): restore what step 4 removed, and set `sdk.pin` to the SDK commit to follow, with that commit's `api-contract.pin`.

## Reporting issues

Open an issue in this repo. Include:

- Package version
- ASP.NET Core / .NET version (`dotnet --info`)
- A minimal reproduction (one `Program.cs` is best)
- The relevant `PoliPageException` (if any), including the `RequestId` printed in its message
