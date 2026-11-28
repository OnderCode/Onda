# Contributing to Onda

Thanks for your interest! Bug reports, ideas and pull requests are all welcome. Türkçe yazabilirsiniz.

## Before you start

- For anything bigger than a small fix, please open an issue first so we can agree on the approach.
- Onda has **zero dependencies** by design. Please don't add NuGet packages to `src/`.
- Grid grouping, Excel export and charts live in Onda Pro and are not part of this repository.

## Development

```powershell
dotnet build Onda.slnx
dotnet test tests/Onda.Tests
dotnet run --project samples/Onda.Demo
```

- Warnings are errors (`TreatWarningsAsErrors`). Keep the build clean on both `net8.0-windows` and `net10.0-windows`.
- Every behaviour change in validation, formatting or grid data logic needs a test.
- Check your change in **both light and dark themes** and at 100% and 150% display scaling.
- Keep public API names consistent with the existing `Onda*` naming and with `Onda.Web` where a component exists in both.

## Public API changes

The public API of Onda.Core, Onda.WinForms and Onda.Web is locked with `Microsoft.CodeAnalysis.PublicApiAnalyzers`. Removing or changing a public member, or adding one that is not recorded, fails the build (RS0016/RS0017).

- When you add or change a public member, add its signature to `PublicAPI.Unshipped.txt` in the project folder (copy it from the RS0016 error message).
- If the API differs per target framework, put the difference in `PublicAPI/<tfm>/PublicAPI.Unshipped.txt` instead.
- When a version is released, move the lines from `PublicAPI.Unshipped.txt` to `PublicAPI.Shipped.txt`. Breaking a shipped member needs a major version bump.

## Pull requests

1. Fork and create a branch from `main`.
2. Keep the PR focused; one feature or fix per PR.
3. Describe what changed and add a screenshot for visual changes.
4. Make sure CI is green.

By contributing you agree that your contribution is licensed under the MIT License.
