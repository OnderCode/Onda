# Changelog

All notable changes to Onda are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/) and the project uses [Semantic Versioning](https://semver.org/).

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
