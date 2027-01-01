<p align="center"><img src="../../assets/icon.png" width="80" alt="Onda"></p>

<h1 align="center">Onda guide</h1>

<p align="center">A modern, themeable, dependency-free component library for WinForms · version 1.15</p>

![Onda](../images/tiles-acik.png)

Onda is a component library for building business application screens (accounts, stock, invoices, service desks, projects and so on) that look as modern as today's web apps. It replaces the standard WinForms controls: the data grid, input fields, pickers, tabs, tree, side menu, notifications and the theme engine all ship in a single DLL.

- **Open core (MIT):** more than 50 components, free, with source available.
- **Onda Pro:** scheduler, kanban, pivot table, draggable dashboard, Gantt and charts.
- **.NET Framework 4.8, .NET 8, .NET 10** with the same API.
- **Turkish-first, English-ready:** built-in fields for Turkish identifiers (TCKN, VKN, IBAN), Turkish-aware text search and Turkish default strings; an English string set is included.

## Contents

The English guide currently covers the pages below. The rest of the guide is available in Turkish only; those pages are linked in the second table.

| | Page | Contents |
|---|---|---|
| 1 | [Getting started](getting-started.md) | Installation, first window, side-menu application shell, theme, language |
| 2 | [Grid (OndaGrid)](grid.md) | Data binding, column kinds, filter row and search, editing, totals, master-detail, row drag and drop |
| 3 | [List and form](list-and-form.md) | Ready-made list/edit screens (`OndaListView`, `OndaEditForm<T>`), form layout, validation |

Pages available in Turkish only:

| Page | Contents |
|---|---|
| [Giriş alanları](../girisler.md) (input fields) | Smart text box, lookup, date/time/number, tag input, selection controls, file drop, address picker, signature pad, mention box, color picker |
| [Kabuk ve gezinme](../kabuk-ve-gezinme.md) (shell and navigation) | Application startup, shell and pages (`OndaApp`, `OndaShell`, `OndaPage`), window, side menu, cards, tabs, toolbar, tree, wizard, splitter, accordion, drawer, command palette, menus and tooltips, product tour, notification center |
| [Geri bildirim](../geri-bildirim.md) (feedback) | Buttons, notifications, message boxes, skeleton, progress, badge, avatar, empty state, timeline, calendar heatmap, status flow, split button, motion |
| [Tema ve yerelleştirme](../tema-ve-yerellestirme.md) (theme and localization) | Theme engine, color palette, UI strings, high DPI, accessibility, writing your own control |
| [Yazdırma ve önizleme](../yazdirma.md) (printing and preview) | Building documents, printing from the grid, print preview, saving to PDF |
| [Geliştirici araçları](../gelistirici-araclari.md) (developer tools) | Server-mode grid for millions of rows, source generator for forms, undo/redo, theme files, code editor |
| [Onda Pro](../pro.md) | Scheduler, kanban, pivot, dashboard, Gantt, charts, grouping and Excel export |
| [Karşılaştırma](../karsilastirma.md) (comparison) | Onda versus large commercial suites and styling libraries |
| [API reference](../api/README.md) | Every property, event, method and enum value of each component (generated from code) |

## At a glance

| Sample application | |
|---|---|
| ![Customers](../images/cust-acik.png) | ![Dark theme](../images/kanban-koyu.png) |
| Customer list: filter row, badges, totals | Dashboard in the dark theme (Onda Pro) |
| ![Master-detail](../images/invoices-acik.png) | ![Gantt](../images/gantt-acik.png) |
| Invoices and their lines (master-detail) | Project schedule (Onda Pro) |

## Demo application

To try every component live, download the demo application from [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda) or run it from the repository:

```powershell
dotnet run --project samples/Onda.Demo -c Release
```

The demo source (`samples/Onda.Demo/Pages`) contains a realistic usage of every component in this guide; you can copy it as a starting point for your own screens.

## Support and contributing

- Bug reports and suggestions: [GitHub Issues](https://github.com/OnderCode/Onda/issues)
- Contribution guidelines: [CONTRIBUTING.md](../../CONTRIBUTING.md)
- Release notes: [CHANGELOG.md](../../CHANGELOG.md)
