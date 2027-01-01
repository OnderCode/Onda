# Onda and other WinForms libraries

There are two kinds of libraries for WinForms: **large commercial suites** (DevExpress, Telerik, Syncfusion) and **look-and-feel libraries** (Bunifu, Guna UI2, AntdUI, MaterialSkin, Krypton…). Onda stands in a different place between the two: a component framework in a single DLL without dependencies, designed for data entry and business screens, that brings the interaction of modern web applications to the desktop.

This page says honestly which is the better fit in which case. Onda does not try to do everything; knowing what it does well and what it does not makes the right choice easier.

- [In short](#in-short)
- [General comparison](#general-comparison)
- [Where Onda stands out](#where-onda-stands-out)
- [Where the large suites are ahead](#where-the-large-suites-are-ahead)
- [How it differs from look-and-feel libraries](#how-it-differs-from-look-and-feel-libraries)
- [Which one in which case?](#which-one-in-which-case)
- [Moving over: matching concepts](#moving-over-matching-concepts)

> The information about other products is general information as of January 2027. Licence terms and prices can change; check the vendor's current page before deciding.

## In short

| Your question | Short answer |
|---|---|
| I want to build business screens such as grids, search, filters, validation, master-detail and CRUD with a modern look, for free. | **Onda** |
| I also need a calendar, kanban, pivot, draggable dashboard, Gantt chart or report designer. | **Onda Pro** |
| I need a Ribbon, spreadsheet, map, PDF viewer, hundreds of ready-made controls and a corporate support team. | A large suite such as DevExpress, Telerik or Syncfusion |
| I only want nicer buttons and boxes; I have no data screens. | A look-and-feel library will do; Onda does this too |

## General comparison

| | **Onda** | **Onda Pro** | Large commercial suites<br>(DevExpress, Telerik, Syncfusion) | Commercial look-and-feel libraries<br>(Bunifu, Guna UI2) | Open-source theme libraries<br>(AntdUI, Krypton, MaterialSkin) |
|---|---|---|---|---|---|
| Licence | MIT | Separate terms | Commercial (Syncfusion has a conditional free community licence) | Commercial | Open source (AntdUI Apache-2.0, Krypton BSD-3) |
| Cost model | Free | Onda Pro terms | Yearly subscription per developer | Licence per developer | Free |
| Source code | Not in the zip; compiled DLLs only | Closed | Source access usually in the top package | Closed | Open |
| Licence key / activation | None | None | Depends on the product | Depends on the product | None |
| Distribution | 1 DLL (~1.4 MB) + `Onda.Core` (~0.4 MB) | The same two DLLs, Pro version | Many DLLs (tens of MB) | 1 to a few DLLs | 1 to a few DLLs |
| Target frameworks | .NET Framework 4.8, .NET 8, .NET 10 | Same | Wide | Depends on the product | AntdUI and Krypton support current .NET; older ones .NET Framework |
| Active development | Yes | Yes | Yes | Yes | Depends on the project; some have not been updated for years |
| Data grid (filter, editing, totals, master-detail) | Yes | + grouping, Excel | Very extensive | Basic or none | AntdUI has its own table; the others theme DataGridView |
| Calendar, kanban, pivot, Gantt, dashboard | — | Yes | Yes (extensive) | None | None |
| Printing and preview | Yes | Yes | Yes | None | Varies |
| Report designer | — | Yes (invoices, lists; single-level grouping, no barcodes or charts) | Very extensive | None | None |
| Rich text | Basic | Basic | Very extensive | None | Varies |
| Ribbon | — | — | Yes | None | Krypton has one |
| Spreadsheet, map, PDF viewer | — | — | Yes | None | None |
| User community | Very small, new | Very small, new | Very large | Medium | AntdUI and Krypton have reached hundreds of thousands of downloads |
| Turkish inputs and validation (TCKN, VKN, IBAN, phone) | Built in | Built in | By hand with masks | None | None |
| Search ignoring Turkish letters (ı/İ, accents) | Built in, everywhere | Built in | Depends on settings and culture | None | None |
| Default UI language | Turkish or English, from the system language (can be changed) | Same | English (localization packages available) | English | English |
| Dark theme | One line, applied at once to all open windows | Same | Yes (rich themes/skins) | Yes | Varies |
| High DPI (Per-Monitor V2) | Yes | Yes | Yes | Varies | Varies |
| The same design language in Blazor | Yes (`Onda.Web`) | — | A separate product | None | None |
| Visual Studio designer support | Medium (smart tags, generating columns and forms from a class) | Medium | Very advanced | Advanced | Basic |

## Where Onda stands out

### 1. Interaction that feels like a web application, in every component

Users today are used to web applications such as Linear, Notion and Trello. Onda brings this feel to the desktop, in the components themselves rather than as a separate add-on:

- **Drag and drop in the same language everywhere:** grid rows, tabs, tree nodes, tag chips, accordion sections, kanban cards and dashboard tiles. The held item lifts with an opaque shadow, neighbours slide to make room, it settles when dropped, and `Esc` cancels. Each has a keyboard equivalent.
- **Command palette (`Ctrl+K`):** pages, actions and records in one box, with highlighted search that ignores Turkish letter differences.
- **Notifications and undo:** notifications that slide in from the right, pause on hover, can be swiped away and have an "Undo" button.
- **Loading and empty states:** shimmering skeleton rows (`OndaGrid.IsLoading`, `OndaSkeleton`) and empty-state screens with an icon and buttons (`OndaEmptyState`).
- **Fine motion:** springy switches, check marks that draw themselves, a soft focus ring, dialogs that dim their owner. All of it turns off by itself if visual effects are off in Windows (`OndaTheme.Animations`).

### 2. Ready for business software in Turkey

- `OndaTextBox` kinds: **TCKN, VKN, IBAN, phone, e-mail, money, decimal**. Key filtering, formatting and check-digit validation are inside the box; `CleanText` gives the plain value ready to store (IBAN without spaces, 10-digit phone).
- **Search ignoring Turkish letters:** "isik" finds "IŞIK", "ışık" and "Işık"; the same rule applies in the grid, tree, lookup, command palette and tag suggestions.
- Money, date and number formats come with Turkish defaults; all UI texts are changed from one class (`OndaStrings`).

### 3. Small, no dependencies, no licence trouble

- The core is a single DLL (~1.4 MB) and a small `Onda.Core` (~0.4 MB). It needs no installer, runtime package or licence server.
- There is no licence key or activation step; it works the same on a build server, on a customer's computer or in a closed network.
- The core is MIT licensed: it can be used for free in commercial programs and distributed to your customers. The terms are in `LICENSE.txt` in the zip.

### 4. The same API on old and new .NET

The same code compiles on .NET Framework 4.8, .NET 8 and .NET 10. You can modernise an old .NET Framework application screen by screen and move it to .NET 10 later without rewriting the component code.

### 5. Code-first, readable API

The components are designed to be built in code: short property names, event-based flow, sensible defaults. For example a ready-made list/edit screen:

```csharp
var liste = new OndaListView { Dock = DockStyle.Fill };
// give the columns and the data source; search and the New/Edit/Delete and Excel buttons are ready
```

Details: [List and form](list-and-form.md).

### 6. The same look on desktop and web

`Onda.Web` brings the same design language to Blazor (Server, WebAssembly, MAUI Hybrid). The desktop and web sides of a product look like the same application to the user.

### 7. Robustness

- More than 2,100 automated tests run on .NET Framework 4.8 and .NET 10 at every change.
- The public API is locked (`PublicApiAnalyzers`): a change that would break your code cannot slip in from one version to the next.
- Correct roles and names for screen readers, full keyboard use.

### 8. Small ready-made components for business screens

Components often needed in business software that come in the core of Onda without an extra package or licence:

- **Product tour (`OndaTour`):** introduces a screen with dimming, a highlight and a balloon with an arrow; `ShowOnce` shows it only at the first start. [Shell and navigation](shell-and-navigation.md#ondatour)
- **Notification centre (`OndaNotificationBell`, `OndaNotificationCenter`):** bell with a badge, read/unread, grouped panel, notifications with an action button. [Shell and navigation](shell-and-navigation.md#ondanotificationbell-and-ondanotificationcenter)
- **Turkish address input (`OndaAddressPicker`, `OndaTurkey`):** 81 provinces, 973 districts, postcode check; the data is in `Onda.Core`, independent of the UI. [Input controls](inputs.md#ondaaddresspicker-ondaaddress-and-ondaturkey)
- **Signature pad (`OndaSignaturePad`):** a pen that thickens with speed; export as PNG, SVG and database text. [Input controls](inputs.md#ondasignaturepad)
- **Calendar heatmap (`OndaCalendarHeatmap`):** yearly and monthly density calendar with range selection. [Feedback](feedback.md#ondacalendarheatmap)
- **Printing and preview (`OndaPrintDocument`, `OndaPrintPreview`):** A4 preview, printer and PDF output from a grid or a document built by hand. [Printing and preview](printing.md)
- **Search across the whole window (`OndaFind`)**, **returning to the last changed field (`OndaTrail`)**, **links to records (`OndaLink`)**, **sticky notes on fields (`OndaSticky`)** and **stamps on records (`OndaStamp`)**: added to a whole program with a few lines. [Shell and navigation](shell-and-navigation.md#ondatrail)

The counterparts of these components in other packages are not compared here; see the vendors' current product pages for your own needs.

## Where the large suites are ahead

For the right choice this must be said openly too. Suites such as DevExpress, Telerik and Syncfusion:

- **Are far broader:** hundreds of controls; an extensive report engine, Ribbon, spreadsheet, PDF viewer, map, diagram, gauges. Onda has none of these; the report designer of Onda Pro is for invoices, delivery notes and list reports: single-level groups, and no barcodes, charts or subreports.
- **Are deeply integrated with the Visual Studio designer:** visual layout editors, wizards, template galleries. Onda has smart tags and generates columns and forms from a class ([Visual Studio designer](designer.md)), but it is still a code-first library.
- **Carry years of maturity:** many edge cases, performance proven in large organisations, a wide community, plenty of samples and forum content.
- **Have a crowd of users:** someone has probably already asked about your problem. Onda is new and developed by one person; that is a risk to take into account for a long-lived project.
- **Offer corporate support:** a support team, service-level commitments, long-term version support.

If your application really needs one of these, a large suite is the right choice. You can also use it together with Onda: a separate reporting tool for reports, for example, and Onda for the screens.

## How it differs from look-and-feel libraries

Bunifu, Guna UI2, MaterialSkin and the like mainly change the **look**: round buttons, gradient panels, stylish text boxes. They make a beautiful sign-in screen, but the real load of an ERP screen is still yours:

| What a business screen needs | Look-and-feel libraries | Onda |
|---|---|---|
| A grid that shows thousands of rows smoothly, with a filter row and totals | Usually a theme for the standard DataGridView | `OndaGrid` (virtual drawing, filter expressions, totals, editing) |
| Master-detail (invoice → lines) | None | `OndaGrid.DetailSource` |
| Multi-column searchable selection (customer, stock) | None | `OndaLookup` |
| Validation across the form, focus on the first invalid field | None | `OndaValidate.All(this)` |
| Ready-made list/add/edit/delete screen | None | `OndaListView` + `OndaEditForm<T>` |
| Unsaved-changes warning | None | `OndaEditForm<T>` |
| Date range and ready-made periods (this month, last 30 days, this quarter) | None | `OndaDateRangePicker` |
| Dark theme for the whole application in one line | Partly | `OndaTheme.Apply(...)` |

In short, look-and-feel libraries give you "a pretty control"; Onda gives you "a pretty, ready-made business screen".

### AntdUI and Krypton

Among the free options these two are closest to Onda, and not every row of the table above applies to them:

- **AntdUI** (Apache-2.0): an active, owner-drawn project with the Ant Design look, many controls and its own table. It has many times more users than Onda. If you want the Ant Design look and do not need the Turkish rules (TCKN, VKN, IBAN, ı/İ search) it is a good choice.
- **Krypton** (BSD-3): a mature package of many years that replaces the standard controls, with a Ribbon, dockable panels and Office themes. If you want the classic Office look, Krypton is ahead.
- **Onda** differs from both on the business-screen side: ready-made lists and record forms, validation across the form, master-detail, undo, search in the window, notes and stamps on records, and fields specific to Turkey.

## Which one in which case?

| Scenario | Suggestion |
|---|---|
| Small and medium ERP, bookkeeping, stock, CRM, service tracking | Onda; Onda Pro if you need a calendar/kanban/pivot |
| Modernising an old .NET Framework application step by step | Onda (.NET 4.8 → .NET 10 with the same API) |
| Installations in a closed network without access to a licence server | Onda (no activation) |
| A product whose desktop and web sides must look the same | Onda + Onda.Web |
| End users will change the invoice, delivery note or quote template | Onda Pro (`OndaReportDesigner`) |
| Heavy reporting: nested groups, reports with charts and barcodes | A large suite (or Onda + a separate reporting tool) |
| An Office-like Ribbon is a must | A large suite or Krypton |
| A spreadsheet, map or PDF viewer will be embedded | A large suite |
| A large community, many samples and forum answers matter | A large suite, AntdUI or Krypton |
| Only the look of a few screens will change, with little data | Onda or a look-and-feel library |

## Moving over: matching concepts

If you come from another package or from standard WinForms, the counterparts are:

| Standard WinForms | Counterpart in the large suites (example) | Onda |
|---|---|---|
| `Form` | The package's own form class | `OndaForm` |
| `DataGridView` | Grid control (GridControl and so on) | `OndaGrid` |
| `TextBox` + `MaskedTextBox` | TextEdit / masked input | `OndaTextBox` (TCKN, VKN, IBAN… through `Kind`) |
| `ComboBox` | LookUpEdit / ComboBoxEdit | `OndaLookup`, `OndaComboBox` |
| `DateTimePicker` | DateEdit | `OndaDatePicker`, `OndaDateRangePicker`, `OndaTimePicker` |
| `NumericUpDown` | SpinEdit | `OndaNumericUpDown` |
| `CheckBox`, `RadioButton` | CheckEdit | `OndaCheckBox`, `OndaRadio`, `OndaSwitch`, `OndaSegmented` |
| `TabControl` | Tab control | `OndaTabs` |
| `TreeView` | TreeList | `OndaTreeView` |
| `ToolStrip`, `MenuStrip` | Bar manager / Ribbon | `OndaToolbar`, `OndaContextMenu` (no Ribbon) |
| `SplitContainer` | SplitContainerControl | `OndaSplitContainer` |
| `MessageBox` | The package's message box | `OndaMessageBox` |
| — | Alert / toast component | `OndaToast` |
| — | Accordion / navigation pane | `OndaAccordion`, `OndaSideMenu` |
| — | Scheduler | `OndaScheduler` (Pro) |
| — | Pivot grid | `OndaPivotGrid` (Pro) |
| — | Gantt | `OndaGantt` (Pro) |
| — | Dashboard / tile board | `OndaDashboard` (Pro) |
| — | Report designer | `OndaReportDesigner` (Pro; invoices and list reports) |
| `RichTextBox` | RichEdit | `OndaRichTextEditor` (basic formatting) |

[← Guide contents](README.md)
