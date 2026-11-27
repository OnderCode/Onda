# Changelog

All notable changes to Onda are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- **Onda.Core** (.NET Standard 2.0 + .NET 8): UI-independent rules shared by WinForms and Blazor — `OndaRules` (TCKN, VKN, IBAN, phone, e-mail), `OndaText` (Turkish folding, multi-word search, highlight ranges), `OndaFilter` (`>1000`, `<>0` …), `OndaFormat`.
- 37 new tests (91 in total).

### Changed
- `OndaValidate` (WinForms) and `Onda.Web.Core.OndaFormat` now delegate to Onda.Core; public API unchanged.
- WinForms and Blazor grids share one search rule: every word must appear in at least one column (Blazor no longer matches across column boundaries).
- WinForms grid parses each column filter once per view refresh instead of once per row.

## [0.4.0] — 2026-11-27

### Added
- `Onda.WinForms` now targets both **.NET 8** and **.NET 10**.
- Unit test suite (`tests/Onda.Tests`): TCKN, VKN, IBAN, phone and e-mail validation; grid filter expressions, Turkish-aware search, sorting, totals and `DataTable` binding.
- Continuous integration on GitHub Actions; NuGet packages with README and icon.
- English README.

### Changed
- **Open core.** Grid grouping (with group totals), Excel export, `OndaChart` and `OndaStatCard` moved to **Onda Pro**. Everything else stays MIT.
- `OndaSegmented.Items` is now serialized correctly by the .NET 10 WinForms designer.

### Fixed
- `Gfx.Text` respects the current clip region, so text no longer bleeds into the filter row while the grid scrolls.

## [0.3.0] — 2026-11

- Grid grouping with totals, inline editing with change tracking, xlsx export.
- `Onda.Web` (Blazor) first release.

## [0.2.0] and earlier

- Initial components: grid, inputs, date picker, lookup, side menu, theme engine.
