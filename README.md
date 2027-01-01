<p align="center"><img src="assets/icon.png" width="96" alt="Onda"></p>

<h1 align="center">Onda</h1>

<p align="center">
  <b>Modern, themeable, dependency-free components for WinForms and Blazor.</b><br>
  Write ERP screens that look like 2026 — without the stock WinForms controls.
</p>

<p align="center">
  <a href="https://github.com/OnderCode/Onda/actions"><img src="https://github.com/OnderCode/Onda/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="MIT"></a>
</p>

<p align="center"><a href="#türkçe">Türkçe</a> · <a href="docs/en/README.md">Guide (English)</a> · <a href="docs/README.md">Kullanım kılavuzu (Türkçe)</a> · <a href="docs/karsilastirma.md">Comparison</a> · <a href="https://ondercode.com/projeler/onda">Demo download</a></p>

![Onda grid](assets/screenshots/grid.png)

## Why Onda?

WinForms is still where a huge amount of line-of-business software lives — but the stock controls look like 2005, and the modern alternatives are expensive commercial suites. Onda is a small, focused alternative:

- **Zero third-party dependencies.** No runtime, no designer packages, no license server — just Onda and .NET.
- **Dark and light theme in one line**, applied to every open window instantly.
- **Built for data entry.** Keyboard-first grid, `Enter` moves to the next field, inputs that validate and format Turkish IDs, tax numbers, IBANs and phone numbers.
- **Same design language on the web.** `Onda.Web` brings the same components to Blazor (Server, WebAssembly, MAUI Hybrid).
- **Used in real apps** — see [Built with Onda](#built-with-onda).

## Install

Onda is not on nuget.org. Download the zip from [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda), extract it to `C:\Onda` and register its `paketler` (packages) folder once:

```powershell
dotnet nuget add source C:\Onda\paketler --name Onda
dotnet add package Onda.WinForms   # WinForms (.NET Framework 4.8 / .NET 8 / .NET 10)
dotnet add package Onda.Web        # Blazor
```

Prefer plain references? Add the two DLLs from the `kitaplik` folder to your project.

Or start a new app from the project template (side menu, dashboard, customer list with edit form, theme settings):

```powershell
dotnet new install C:\Onda\paketler\Onda.Templates.1.15.0.nupkg
dotnet new onda-app -n MyApp            # --Framework net8.0-windows | net48, --Company "My Company"
```

## Quick start

```csharp
using Onda;

public class CustomerForm : OndaForm
{
    readonly OndaTextBox taxId = new() { Label = "Tax ID (VKN)", Kind = OndaInputKind.Vkn, Required = true };
    readonly OndaTextBox iban  = new() { Label = "IBAN", Kind = OndaInputKind.Iban };
    readonly OndaButton  save  = new() { Action = OndaAction.Save };

    public CustomerForm()
    {
        Text = "Customer";
        taxId.SetBounds(24, 70, 300, 0);
        iban.SetBounds(24, 140, 300, 0);
        save.Location = new Point(24, 220);
        Controls.AddRange(new Control[] { taxId, iban, save });

        save.Click += (_, _) =>
        {
            if (!OndaValidate.All(this)) return;   // validates every field, focuses the first invalid one
            OndaToast.Success("Saved.");
        };
    }
}

// Anywhere, any time:
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));
```

### The grid

```csharp
var grid = new OndaGrid { Dock = DockStyle.Fill, AllowEdit = true };
grid.Columns.Add(new OndaGridColumn("Name", "Customer", 260));
grid.Columns.Add(new OndaGridColumn("City", "City", 120));
grid.Columns.Add(new OndaGridColumn("Balance", "Balance", 140, OndaColumnKind.Money) { ShowTotal = true });
grid.DataSource = customers;          // List<T>, BindingList<T> or DataTable
```

Type `>1000` in a numeric filter cell, `ist` in a text filter, or search several words at once — matching is accent- and Turkish-case-insensitive (`ışık` finds `IŞIK`) and highlighted.

## Components

| WinForms (`Onda.WinForms`) | |
|---|---|
| `OndaGrid` | Virtual rendering, filter row with expressions (`>1000`, `<>0`), multi-word highlighted search, sorting, inline editing with change tracking and validation, totals, badge/progress/check cells, smooth scrolling, column resizing, frozen columns, drag-to-reorder columns, master-detail rows |
| `OndaRewind`, `OndaChangeLog<T>` | Time bar for the grid: drag back to see the list as it was at any moment — old values, deleted rows, who changed what — with sorting, filters and totals of that moment; restore a single value |
| `OndaPeek`, `OndaPeekCard<T>` | Hold Space on a grid row to see the record as a card, release to close; browse with the arrow keys while it is open. Built from the columns with one line, or your own card with late-loading values |
| `OndaPostcard` | Turns the selected grid rows into an image that reads well on a phone: `Ctrl+Shift+C` previews it, `Enter` copies it, ready to paste into a message. Columns can be removed in the preview, columns you mark `NeverShow` can never get in, and it asks before sharing if records of two customers are selected together |
| `OndaTrail` | "Where was I?" for the whole app: `Ctrl+Shift+Backspace` returns to the last edited field — right window, right record, right cell — and reopens the record if its window was closed; hold `Ctrl+Shift` for a list with old and new values |
| `OndaFind` | Browser-style `Ctrl+F` for the whole window: searches labels, values, buttons, grid headers and cells, including closed tabs and sections (each shows its hit count). `Enter` opens the right tab and highlights the field, `Esc` leaves the cursor there. Fields your app hides are never revealed |
| `OndaLink` | Links to a record and a field: `Ctrl+Shift+L` copies one, a colleague copies your message and their own app offers to open the same record on the right tab with the field highlighted. Carries no values, respects hidden fields, permission hook and company scope |
| `OndaSticky` | Sticky notes on a field of a record: `Shift+F2` leaves one, the field's corner folds, and everyone who opens that record — in a form or in a grid — reads it there. Notes can expire, **Done** removes one for everyone with undo. Stored in a shared folder or your own database |
| `OndaStamp` | An "APPROVED" stamp on the record itself: `Ctrl+Shift+D`, pick one, click where it goes. It shows who stamped and when, lets clicks and typing through, and appears small in the grid. Rules for who may stamp, a hook that refuses with a reason, undo. Stored in a shared folder or your own database; it is not a signature |
| `OndaTextBox` | Text, password (reveal), integer, decimal, money, **TCKN, VKN, IBAN, phone, e-mail** — key filtering, formatting and validation |
| `OndaLookup`, `OndaComboBox`, `OndaDatePicker` | Searchable multi-column lookup, type-to-jump combo, date picker with quick typing (`5` → 5th of this month) |
| `OndaButton` | 8 styles, predefined actions (`OndaAction.Save`), shortcuts, badges, `Busy` state |
| `OndaSwitch`, `OndaCheckBox`, `OndaRadio`, `OndaSegmented` | Animated selection controls |
| `OndaApp`, `OndaShell`, `OndaPage` | Application layer: startup with splash, single instance, error window and log; menu, history, shortcuts and `Ctrl+K`; pages with loading, empty and error states |
| `OndaSideMenu`, `OndaForm`, `OndaCard`, `OndaPanel` | App shell: grouped side menu, borderless Windows 11 window, cards |
| `OndaToast`, `OndaMessageBox` | Notifications and themed dialogs |
| `OndaListView`, `OndaEditForm<T>` | Ready-made CRUD screens: searchable list with New/Edit/Delete, and an edit form with field binding, dirty tracking, validation and "unsaved changes" guard |
| `OndaTabs`, `OndaToolbar` | Tabs with closable pages, badges and scrolling; action toolbar with drop-down buttons and overflow menu |
| `OndaTreeView` | Virtual tree with Turkish-aware search and highlighting, tri-state check boxes, keyboard navigation |
| `OndaWizard` | Step-by-step wizard with step indicator and per-step validation |
| `OndaCommandPalette` | `Ctrl+K` command palette: grouped, highlighted search over commands, pages and records |
| `OndaDateRangePicker` | Date range with presets (this month, last 30 days, this quarter…), two-month calendar and typed ranges |
| `OndaNumericUpDown`, `OndaTimePicker` | Number input with spin buttons and Turkish formatting; time input with quick typing (`930` → 09:30) and a time list |
| `OndaSplitContainer`, `OndaFileDrop` | Draggable, collapsible split panes with saved layout; drag-and-drop file area with type/size/count limits |
| `OndaTagBox` | Tag/chip input with Turkish-aware suggestions, custom tags, validation and drag-to-reorder |
| `OndaDrawer`, `OndaAccordion` | Sliding side panel (dimmed or pinned, resizable); collapsible, reorderable sections |
| `OndaTimeline` | Activity feed with relative times, day groups and virtual drawing |
| `OndaAvatar`, `OndaBadge`, `OndaProgress`, `OndaEmptyState`, `OndaRating` | Building blocks: avatars with presence, status badges, bar/ring progress, empty states, star ratings |
| `OndaContextMenu`, `OndaTooltip`, `OndaSkeleton` | Right-click menus, modern tooltips, loading skeletons |
| `OndaTour` | In-app product tours: dimmed overlay with a spotlight on the target, arrowed balloon, progress dots, show-once |
| `OndaNotificationBell`, `OndaNotificationCenter` | Bell with unread badge and a notification panel: day groups, unread tab, mark read, inline actions |
| `OndaAddressPicker` | Turkish address input: 81 provinces and 973 districts with Turkish-aware search, neighbourhood suggestions, postal code checks |
| `OndaSignaturePad` | Smooth, speed-sensitive signature ink; PNG/SVG export and a compact text format for databases |
| `OndaCalendarHeatmap` | GitHub-style yearly heatmap and month view of daily values, with tooltips and range selection |
| `OndaPrintDocument`, `OndaPrintPreview` | Dependency-free printing: A4 pagination with repeated table headers, print preview with thumbnails and zoom, print or save as PDF; `FromGrid` prints any grid |
| `OndaCodeEditor` | Code editor drawn from scratch: SQL, JSON, C# and XML highlighting, completion provider, find/replace, diagnostics with tooltips |
| `OndaMentionBox` | Comment box with `@` people and `#` record mentions as chips, async suggestions, markup storage |
| `OndaStatusFlow`, `OndaSplitButton` | Workflow status strip (done / current / failed steps, vertical when narrow); main action with a drop-down menu |
| `OndaColorPicker` | Colour input with saturation square, hue/alpha bars, hex/RGB/HSL entry, palettes and an eyedropper |
| `OndaTheme`, `OndaValidate` | Theme engine (mode, accent, corner radius, density, JSON theme files) and form-wide validation |

### Developer tools (1.6)

- **Server mode for millions of rows:** `grid.SetDataProvider(new OndaQueryableDataProvider<Order>(db.Orders))` — pages load asynchronously while you scroll, and the filter row, sorting and search become an `IQueryable` expression tree that EF Core runs in the database.
- **Source generator:** put `[OndaForm]` on a class and get an edit form and grid columns at compile time — no reflection, AOT-friendly, eleven diagnostics.
- **Undo / redo everywhere:** `OndaUndo.Attach(form)` makes Ctrl+Z / Ctrl+Y work for every Onda input on the form, plus grid edits and your own commands.
- **Theme files:** export, edit and load themes as JSON, with WCAG contrast checks; the demo includes a theme editor.
- **SourceLink and symbol packages:** step into Onda's source while debugging.

| Blazor (`Onda.Web`) | |
|---|---|
| `OndaShell`, `OndaGrid` | App shell; grid with search, sorting, paging, totals, templates and xlsx export |
| Inputs | `OndaTextBox`, `OndaNumberBox`, `OndaSelect`, `OndaDateBox`, `OndaTimeBox` |
| Display | `OndaCard`, `OndaStatCard`, `OndaChart`, `OndaDonut`, `OndaModal`, `OndaToastHost`, `OndaBadge`, `OndaProgress`, `OndaEmpty`, `OndaAvatar` |

```csharp
// Program.cs
builder.Services.AddOnda();
app.MapStaticAssets();
```
```razor
<!-- App.razor <head> -->
<OndaStyles Accent="#E11D48" />
```

### Language

Every text the components show (buttons, dialogs, validation messages, grid footer, date picker) comes from `OndaStrings`. The default follows the UI culture of the current thread: Turkish for `tr`, English otherwise. Pick one explicitly once at startup:

```csharp
OndaStrings.UseTurkish();
OndaStrings.Current = OndaStrings.English();
OndaStrings.Current = OndaStrings.Turkish().With(s => s.Save = "Kaydet ve kapat");   // change a single text
```

## Architecture

| Package | What it contains |
|---|---|
| `Onda.Core` | UI-independent logic shared by every UI: the grid data engine (`OndaDataView` — filters, search, sorting, totals), TCKN/VKN/IBAN/phone validation (`OndaRules`), Turkish-aware search and highlighting (`OndaText`), filter expressions (`OndaFilter`), Turkish formatting (`OndaFormat`). Targets .NET Standard 2.0 and .NET 8. |
| `Onda.WinForms` | WinForms controls (rendering and input only). |
| `Onda.Web` | Blazor components. Same rules as WinForms, because both use `Onda.Core`. |

## Onda Pro

Onda is open core. Everything above is MIT. **Onda Pro** (WinForms) adds grid **grouping with group totals**, **Excel (xlsx) export**, **charts** and **KPI cards**, plus a **scheduler** (day/week/month/resource timeline with drag-to-reschedule), a **Kanban board** (Trello-style drag and drop, WIP limits), a **pivot grid** (field panel, heat map, drill-down), a **tile dashboard** (drag, resize, saved layouts) and a **Gantt chart** (dependencies, auto-scheduling) — free for individuals, open-source projects and small companies. See [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda).

| Grouping (Pro) | Dashboard (Pro) |
|---|---|
| ![Grouping](assets/screenshots/grouping.png) | ![Dashboard](assets/screenshots/dashboard.png) |

## Built with Onda

- **OnderCode Mesai** — fingerprint attendance and payroll
- **OnderCode Otel, Otopark, Eczane** — open-source desktop apps in [OnderCode.Suite](https://github.com/OnderCode/OnderCode.Suite)
- **OnderCode Sinema** — cinema management on the web with `Onda.Web`

## Building from source

```powershell
dotnet build Onda.slnx
dotnet test tests/Onda.Tests
dotnet run --project samples/Onda.Demo
```

Requires the .NET 10 SDK (the library itself targets .NET Framework 4.8, .NET 8 and .NET 10). Contributions are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Türkçe

**Onda, WinForms ve Blazor için modern, temalı ve bağımlılıksız bir bileşen çatısıdır.** ERP ekranlarınızı standart WinForms kontrollerine dokunmadan, tek satırla koyu temaya geçebilen modern bir görünümle yazın.

- **Sıfır dış bağımlılık.** Ek çalışma zamanı, tasarımcı paketi ya da lisans sunucusu yok; yalnız Onda ve .NET.
- **Açık/koyu tema tek satır:** `OndaTheme.Apply(OndaThemeMode.Dark, renk)` bütün açık pencerelere anında uygulanır.
- **Veri girişi için tasarlandı:** klavyeyle hızlı grid, Enter ile sonraki alan; **TCKN, VKN, IBAN, telefon** doğrulama ve biçimlendirme.
- **Türkçe arama:** `ışık` yazınca `IŞIK` da bulunur; filtre satırında `>1000`, `<>0` gibi ifadeler.
- **1.6 geliştirici araçları:** milyonlarca satırı belleğe almadan gösteren sunucu modlu tablo (EF Core sorgusu veritabanında çalışır), `[OndaForm]` ile derleme anında form ve kolon üreten kaynak üretici, formun her yerinde Ctrl+Z / Ctrl+Y, JSON tema dosyaları ve kod düzenleyici. Ayrıntılar: [Geliştirici araçları](docs/gelistirici-araclari.md).
- **Aynı tasarım web'de:** `Onda.Web` ile Blazor Server, WebAssembly ve MAUI Hybrid.
- **.NET Framework 4.8 desteği:** `Onda.WinForms` .NET Framework 4.8, .NET 8 ve .NET 10'da çalışır; mevcut .NET Framework ERP uygulamalarınıza iki DLL ile eklenir.
- **Dil:** bütün metinler `OndaStrings`'te; varsayılan dil arayüz kültürünü izler (`tr` ise Türkçe, değilse İngilizce). `OndaStrings.UseTurkish()` ya da `OndaStrings.Current = OndaStrings.English();` ile elle seçilir.
- **Sağdan sola:** `RightToLeft = Yes` verilen Onda kontrolleri ve formlar Arapça/İbranice düzeninde yansıtılarak çizilir.

Onda nuget.org'da değildir. [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda) sayfasından zip'i indirip `C:\Onda` klasörüne açın; içindeki `paketler` klasörünü bir kez paket kaynağı olarak tanıtın:

```powershell
dotnet nuget add source C:\Onda\paketler --name Onda
dotnet add package Onda.WinForms
```

Paket kullanmak istemiyorsanız `kitaplik` klasöründeki iki DLL'i projenize başvuru olarak ekleyin. Hazır şablonla yeni bir uygulama başlatmak için (yan menü, ana sayfa, müşteri listesi ve kayıt formu, tema ayarları):

```powershell
dotnet new install C:\Onda\paketler\Onda.Templates.1.15.0.nupkg
dotnet new onda-app -n StokTakip
```

Onda açık çekirdeklidir: yukarıdaki her şey MIT lisanslıdır. **Onda Pro**; grid'de gruplama ve grup toplamları, Excel'e aktarma, grafikler, KPI kartları, randevu takvimi, iş panosu (kanban), pivot tablo, sürüklenebilir yönetici panosu ve Gantt proje çizelgesi ekler. Bireyler, açık kaynak projeler ve küçük şirketler için ücretsizdir.

**Kullanım kılavuzu:** [docs/README.md](docs/README.md) — başlarken, bütün bileşenler, Onda Pro ve [diğer kütüphanelerle karşılaştırma](docs/karsilastirma.md).

**API başvurusu:** [docs/api](docs/api/README.md) — her bileşenin bütün özellikleri, olayları ve metotları (128 sayfa, koddan üretilir).

Demo indirme ve ayrıntılar: [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda)

---

<p align="center">Abdurrahman Önder · <a href="https://ondercode.com">ondercode.com</a> · MIT</p>
