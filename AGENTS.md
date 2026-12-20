# HealthChecks working rules

## Choose validation by the change

Formatting blocks completion of every .NET change. Keep `.editorconfig`, Roslynator and `TreatWarningsAsErrors=true` in force. Resolve formatting and analyzer findings. Never relax settings or add suppressions to pass CI unless explicitly requested.

- **Package** — Get both project paths from its workflow under `.github/workflows/`. Follow [shared CI](.github/workflows/reusable_ci_workflow.yml) for the source and its paired tests, even if only one changed. From the repository root, set `$project` to each `.csproj` path in turn. Restore it before checking it.

  ```powershell
  dotnet restore $project
  dotnet format --no-restore --verify-no-changes --severity warn $project
  ```

- **UI** — Restore and check every project in the [UI workflow](.github/workflows/healthchecks_ui_ci.yml) with the same flags. Use its current list, including storage providers.
- **Shared code, build or dependencies** — Include all affected consumers. Changes to `test/_SHARED/**`, `src/ApiMarker.cs`, `src/CallerArgumentExpressionAttribute.cs`, `build/docker-images/HealthChecks.UI.Image/**`, shared `Directory.Build.props`, `Directory.Build.targets` or `Directory.Packages.props` require broader validation. Use the solution-wide check for changes across the repository.

  ```powershell
  dotnet format AspNetCore.Diagnostics.HealthChecks.sln --verify-no-changes --severity warn
  ```

- **Public API** — For new and existing packages using the [shared approval test](test/_SHARED/ApiApprovalTests.cs), include the paired test project on `net8.0`. Other targets omit this test. Inspect the actual API diff before accepting a new `<assembly>.approved.txt` baseline. After accepting an intentional change, rerun the test. Never approve a `.received.txt` file just to make the test pass.
- **Documentation only** — Verify the diff, links and any documented commands against their owning files. If the change also affects .NET inputs, apply the relevant gates above.

After formatting passes, run representative `dotnet build` or `dotnet test` commands when practical. For C# or MSBuild edits, report the exact format, build and test commands, results and any skipped checks with reasons. A failed or unrun required check leaves the change incomplete.

## Before changing NuGet versions

Run the repository checker first.

```powershell
.\tools\Get-NuGetEraUpdates.ps1 -OnlyOutdated
```

- Check each project's actual target frameworks, [source defaults](src/Directory.Build.props), [test defaults](test/Directory.Build.props), central conditions and local `VersionOverride` entries. Investigate checker errors and inspect every applicable `ConditionReviewNeeded` condition manually before editing.
- Keep `net8.0` on the latest appropriate .NET 8-era versions. For `net10.0` and `net11.0`, select compatible versions for each respective era. The [checker](tools/Get-NuGetEraUpdates.ps1) defaults `netstandard` to era 8. Verify actual asset support for `netstandard2.0` and `netstandard2.1`.
- Avoid blanket upgrades, especially for ASP.NET Core, Microsoft.Extensions, Microsoft.Data.Sqlite, EF Core and its providers, and System packages. Preserve intentional ranges such as [RabbitMQ v6](src/HealthChecks.Rabbitmq.v6/HealthChecks.Rabbitmq.v6.csproj) unless the user explicitly asks to cross that boundary.

## Adding a health check

Match the closest provider family. Check each item before declaring the package complete.

1. Include source and test projects, solution membership, central versions and dependency-injection registration with comparable public API and registration options.
2. Cover behavior, conformance or equivalent registration tests, and API approval. Include the reviewed approval baseline in the test project.
3. Include a package README, the [root package catalog](README.md) and [roadmap](ROADMAP.md) updates.
4. Match comparable CI workflows, source/test paths, [Codecov flags](.github/codecov.yml) and [labeler entries](.github/labeler.yml).

State every intentional omission and its reason, including for roadmap packages. Any reduction in API, registration options, documentation, CI or validation requires the user's explicit acceptance.
