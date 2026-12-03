## What and why / Ne ve neden

<!-- What does this change and which problem does it solve? Link the issue: Fixes #123 -->

## Checklist / Kontrol listesi

- [ ] `dotnet build Onda.slnx -c Release` has 0 warnings (warnings are errors) / 0 uyarı
- [ ] `dotnet test tests/Onda.Tests -c Release` passes on .NET 10 and .NET Framework 4.8
- [ ] New public API is listed in `PublicAPI.Unshipped.txt`
- [ ] Every user-visible text comes from `OndaStrings` (Turkish and English)
- [ ] Looks right in light and dark theme; new toolbox controls pass `DesignerTests`
- [ ] Screenshots attached for visual changes / Görsel değişiklik için ekran görüntüsü
- [ ] `CHANGELOG.md` updated under `[Unreleased]`
