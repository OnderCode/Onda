<p align="center"><img src="../../assets/icon.png" width="80" alt="Onda"></p>

<h1 align="center">Onda guide</h1>

<p align="center">A modern, themeable, dependency-free component library for WinForms · version 1.16</p>

![Onda](../images/tiles-acik.png)

Onda is a component library for building business application screens (accounts, stock, invoices, service desks, projects and so on) that look as modern as today's web apps. It replaces the standard WinForms controls: the data grid, input fields, pickers, tabs, tree, side menu, notifications and the theme engine all ship in a single DLL.

- **Onda (MIT):** more than 50 components, free for commercial use too.
- **Onda Pro:** scheduler, kanban, pivot table, draggable dashboard, Gantt, charts and a report designer.
- **.NET Framework 4.8, .NET 8, .NET 10** with the same API.
- **Turkish-first, English-ready:** built-in fields for Turkish identifiers (TCKN, VKN, IBAN), Turkish-aware text search and Turkish default strings; an English string set is included.

## Contents

| | Page | Contents |
|---|---|---|
| 1 | [Getting started](getting-started.md) | Installation, first window, side-menu application shell, theme, language |
| 2 | [Grid (OndaGrid)](grid.md) | Data binding, column kinds, filter row and search, editing, totals, master-detail, row drag and drop |
| 3 | [List and form](list-and-form.md) | Ready-made list/edit screens (`OndaListView`, `OndaEditForm<T>`), form layout, validation |
| 4 | [Input controls](inputs.md) | Smart text box, lookup, date/time/number, tag input, selection controls, file drop, address picker, signature pad, mention box, colour picker |
| 5 | [Shell and navigation](shell-and-navigation.md) | Application startup, shell and pages, window, side menu, cards, tabs, toolbar, tree, wizard, splitter, drawer, command palette, menus, product tour, notification centre, search, links, notes and stamps |
| 6 | [Feedback](feedback.md) | Buttons, notifications, message boxes, skeleton, progress, badge, avatar, empty state, timeline, heatmap, status flow, split button, motion |
| 7 | [Theme and localization](theme-and-localization.md) | Theme engine, colour palette, UI strings, right to left, high DPI, accessibility, writing your own control |
| 8 | [Printing and preview](printing.md) | Building documents, printing from the grid, print preview, saving to PDF |
| 9 | [Developer tools](developer-tools.md) | Server-mode grid for millions of rows, source generator for forms, undo/redo, theme files, code editor |
| 10 | [Import, settings, rich text](import.md) | CSV and Excel import, storing user settings, rich text editor |
| 11 | [Visual Studio designer](designer.md) | Smart tags, columns and forms from a class, templates |
| 12 | [Onda Pro](pro.md) | Scheduler, kanban, pivot, dashboard, Gantt, charts, report designer, grouping and Excel export |
| 13 | [Comparison](comparison.md) | Onda versus large commercial suites and look-and-feel libraries |
| | [API reference](../api/README.md) | Every property, event, method and enum value of each component (generated from code; descriptions are in Turkish) |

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

- Bug reports and suggestions: the comment box on the [Onda page](https://ondercode.com/projeler/onda?lang=en)
- Contribution guidelines: [CONTRIBUTING.md](../../CONTRIBUTING.md)
- Release notes: [CHANGELOG.md](../../CHANGELOG.md)
