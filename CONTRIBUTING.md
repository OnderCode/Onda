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

## Pull requests

1. Fork and create a branch from `main`.
2. Keep the PR focused; one feature or fix per PR.
3. Describe what changed and add a screenshot for visual changes.
4. Make sure CI is green.

By contributing you agree that your contribution is licensed under the MIT License.
