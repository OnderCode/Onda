# Getting started

This page shows how to add Onda to a WinForms project, build the first screen and set up the theme. In about ten minutes you will have a modern window that uses no standard WinForms controls.

- [Requirements](#requirements)
- [Installation](#installation)
- [Starting from a template](#starting-from-a-template)
- [First window](#first-window)
- [Application shell: side menu and pages](#application-shell-side-menu-and-pages)
- [Theme](#theme)
- [Language](#language)
- [Next steps](#next-steps)

## Requirements

| | |
|---|---|
| Target framework | .NET Framework 4.8, .NET 8 (`net8.0-windows`), .NET 10 (`net10.0-windows`) |
| Operating system | Windows 10 and 11 (rounded window corners and shadow on Windows 11) |
| Dependencies | None. Only `Onda.WinForms.dll` and `Onda.Core.dll` |
| Development environment | Visual Studio 2022 or the `dotnet` CLI |

## Installation

Onda is not on nuget.org. Download `Onda-x.y.z.zip` from [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda) and extract it to a folder (`C:\Onda` below). It has four folders: `demo`, `kitaplik` ("library", the DLLs), `paketler` ("packages", the `.nupkg` files) and `kilavuz` (this guide for offline reading; open `index.html`).

### As a package (`dotnet` CLI or Visual Studio)

Register the `paketler` folder as a package source once, then add the package to each project:

```powershell
dotnet nuget add source C:\Onda\paketler --name Onda
dotnet add package Onda.WinForms
```

The `Onda.Core` package is pulled in automatically as a dependency. No internet connection is needed.

### As DLLs (Visual Studio)

The `kitaplik` folder in the zip has one folder per target: `net48`, `net8.0-windows`, `net10.0-windows`. Use **both** files from the folder that matches your project's target: `Onda.WinForms.dll` and `Onda.Core.dll`. The `.xml` files next to them contain the IntelliSense documentation; if they stay in the same folder, Visual Studio picks them up automatically.

1. Copy the DLLs into a folder inside your solution (for example `lib\Onda`) so they are checked into source control with the project.
2. In **Solution Explorer → Dependencies** (**References** in a .NET Framework project) **→ right-click → Add Project Reference… → Browse**, select both DLLs.
3. Build the project once, then open the form in the designer. In .NET 8/10 projects the toolbox lists the controls from your references on its own. In a .NET Framework project, or if the controls do not appear: **Toolbox → right-click → Add Tab** ("Onda") **→ right-click in the tab → Choose Items… → Browse** and select `Onda.WinForms.dll`.
4. Drag the controls onto the form. The designer writes only the properties you changed to code. Theme-derived fonts and colors and default UI strings are not written to code, so the application looks right when it starts in the dark theme or in English.

In the project file the reference looks like this:

```xml
<ItemGroup>
  <Reference Include="Onda.WinForms"><HintPath>..\lib\Onda\Onda.WinForms.dll</HintPath></Reference>
  <Reference Include="Onda.Core"><HintPath>..\lib\Onda\Onda.Core.dll</HintPath></Reference>
</ItemGroup>
```

> **Form base class:** If you derive your form from `OndaForm` instead of `Form`, the window draws its own Windows 11 style title bar. This title bar sits at the top of the form's client area (about 42 pixels). In the designer, place controls below this strip, or put the content in an `OndaPanel` with `Dock = Fill`.

If you use Onda Pro, just replace `Onda.WinForms.dll` with the Pro build; the assembly name is the same and your code does not change.

### Project file

The simplest `csproj` for a new .NET 10 project:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Onda.WinForms" Version="1.16.0" />
  </ItemGroup>
</Project>
```

`ApplicationHighDpiMode` is recommended for sharp rendering on high-resolution displays; Onda draws every control according to the monitor's scale (details: [Theme and localization](theme-and-localization.md)).

## Starting from a template

The fastest way is the `dotnet new` template. It creates a ready-to-edit application with a single command:

```powershell
dotnet new install C:\Onda\paketler\Onda.Templates.1.16.0.nupkg
dotnet new onda-app -n StockTracker --Company "Acme Trading"
cd StockTracker
dotnet run
```

| Option | Default | Description |
|---|---|---|
| `--Framework` | `net10.0-windows` | `net8.0-windows` or `net48` (.NET Framework 4.8) |
| `--Company` | `Şirketim` ("My company") | Shown under the application name in the side menu |
| `--OndaVersion` | the template's version | The `Onda.WinForms` package version to use |

The generated project:

| File | Contents |
|---|---|
| `Program.cs` | `OndaApp` startup, menu and pages; to add a page, add one line in `BuildShell` |
| `Pages/HomePage.cs` | Summary cards, recent activity (`OndaTimeline`), quick actions |
| `Pages/CustomersPage.cs` | Search, filter, new/edit/delete with `OndaListView` + `OndaEditForm<T>` |
| `Pages/SettingsPage.cs` | Theme, accent color, corner radius and animation settings; choices are persisted |
| `Data/SampleData.cs` | In-memory sample data; replace it with your own data access |

Theme, window position and the error log are stored under `%LOCALAPPDATA%\<project name>`.

A generated project needs the `Onda.WinForms` package; registering the `paketler` folder as described in [Installation](#installation) is enough.

## First window

`OndaForm` is a borderless window with a Windows 11 look. Add controls as usual:

```csharp
using Onda;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new AccountCardForm());
    }
}

sealed class AccountCardForm : OndaForm
{
    readonly OndaTextBox _title = new() { Label = "Company name", Required = true };
    readonly OndaTextBox _vkn = new() { Label = "Tax ID (VKN)", Kind = OndaInputKind.Vkn, Required = true };
    readonly OndaTextBox _iban = new() { Label = "IBAN", Kind = OndaInputKind.Iban };
    readonly OndaButton _save = new() { Action = OndaAction.Save, Shortcut = Keys.Control | Keys.S };

    public AccountCardForm()
    {
        Text = "Account card";
        Size = new Size(420, 400);
        _title.SetBounds(24, 70, 360, 0);
        _vkn.SetBounds(24, 140, 360, 0);
        _iban.SetBounds(24, 210, 360, 0);
        _save.Location = new Point(24, 290);
        Controls.AddRange(new Control[] { _title, _vkn, _iban, _save });

        _save.Click += (_, _) =>
        {
            if (!OndaValidate.All(this)) return;   // validates all fields, focuses the first invalid one
            OndaToast.Success("Account saved.");
        };
    }
}
```

Even in an example this small you get the following without extra code: the VKN field (the Turkish tax identification number) accepts digits only and checks the check digit, the IBAN is grouped as you type, `Enter` moves to the next field, the save button works from anywhere on the form with `Ctrl+S` (the shortcut is also shown on the button), and a required field left empty shakes and turns red.

> Input fields given a height of `0` take their natural height (label + box + error line).

## Application shell: side menu and pages

For the usual layout with a menu on the left and a page on the right, use `OndaApp`, `OndaShell` and `OndaPage`. Menu, page switching, back/forward, the `Ctrl+K` palette, an error window with a log, and remembering the theme and window position come built in:

```csharp
static class Program
{
    [STAThread]
    static int Main()
    {
        ApplicationConfiguration.Initialize();      // not needed on .NET Framework
        var app = new OndaApp("Onda ERP") { SingleInstance = true };
        app.Startup = async status => { status.Report("Preparing the database…"); await Db.InitializeAsync(); };
        return app.Run(shell =>
        {
            shell.AddGroup("Sales");
            shell.AddPage<CustomersPage>("Customers", OndaIcons.People, Keys.F2);
            shell.AddPage<InvoicesPage>("Invoices", OndaIcons.Document, Keys.F3).Badge = "3";
            shell.AddDetailPage<InvoicePage>("Invoice");      // not in the menu: shell.Navigate<InvoicePage>(id)
        });
    }
}

sealed class CustomersPage : OndaPage
{
    readonly OndaGrid _grid = new() { Dock = DockStyle.Fill };

    public CustomersPage() => Content.Controls.Add(_grid);

    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        var rows = await Db.CustomersAsync(cancellationToken);
        if (rows.Count == 0) { ShowEmpty("No customers yet", "Add your first customer."); return; }
        _grid.DataSource = rows;
        Subtitle = $"{rows.Count} customers";
    }
}
```

What the page does for you:

- `LoadAsync` runs each time the page is shown and on `F5`. The first load shows a skeleton, later ones a thin bar; quick loads show neither.
- Two loads never overlap. A refresh requested during a load cancels its token and runs `LoadAsync` once more afterwards, so an old query cannot overwrite a newer one.
- If the first load fails, the page shows the error with a "Retry" button. If data is already on screen it stays there and the error appears as a notification.
- Set `HasUnsavedChanges = true` while editing: the shell asks before leaving the page or closing the window.

`Alt+Left` / `Alt+Right` and the mouse side buttons move through the history. Setting `Visible = false` on the entry returned by `AddPage` hides a page from the menu, the palette and the shortcuts. The full reference is in [Shell and navigation](shell-and-navigation.md#ondaapp).

![Application shell](../images/appshell-acik-siparisler.png)

### Returning to the last edited field

`OndaTrail` answers "where was I?" after an interruption. `Ctrl+Shift+Backspace` goes back to the last field the user changed: right window, right record, right field or grid cell. Hold `Ctrl+Shift` to pick from a list that shows old and new values.

```csharp
OndaTrail.Enable();     // once, at startup
// name, stable key, display title, and how to reopen a record whose window was closed
OndaTrail.Register("Product", (Product p) => p.Code, title: p => p.Name, open: code => ProductForm.Open(code));
OndaTrail.SetRecord(this, product);     // in your own forms; OndaEditForm<T> does this by itself
```

Only changes made by hand are remembered. Password fields are never recorded and the history stays in memory.

### Find in this window

`OndaFind` is the browser's `Ctrl+F` for a desktop form. It searches field labels, values, buttons, grid headers and cells, including closed `OndaTabs` pages and `OndaAccordion` sections; each tab shows how many hits it holds. `Enter` opens the right tab and highlights the field, `Esc` closes the bar and leaves the cursor there.

```csharp
OndaFind.Enable();             // once, at startup
OndaFind.Show(this, "due");    // from a button or menu
OndaFind.Ignore(txtSearch);    // don't search here
OndaFind.Include(pnlFinance);  // a panel you show and hide yourself; reveal it in OndaFind.RevealRequested
```

Words are matched against the label and the value together, so `due 45` finds the Due field that contains 45. Fields hidden by your code (`Visible = false`), password values and rows removed by a filter are never found. In a grid with a filter row, the first `Ctrl+F` goes to the filter and the second one opens the search.

![Find in this window](../images/find-acik.png)

### Links to a record

"Open order 1042, go to Finance, look at the due date" becomes a link. `Ctrl+Shift+L` copies one for the record and field under the cursor. A colleague copies your message and returns to their own app: a bar offers the record, and **Open** (or `Ctrl+Shift+O`) shows it on the right tab with the field highlighted.

```csharp
OndaLink.Enable("stockapp");     // after sign-in
OndaLink.Scope = company.Code;   // optional: the same number in another company is another order
OndaLink.Register("Order", (Order o) => o.No, open: no => OrderForm.Open(no));
OndaLink.SetRecord(this, order); // in your own forms; OndaEditForm<T> does this by itself
OndaLink.Opening += (_, e) => e.Cancel = !user.CanOpen(e.RecordType);
```

The link holds the record type, its key and the field name, never a value or the record's title. Opening a link only shows the record. Fields hidden by your code stay hidden. The clipboard is read only when your app comes to the front and the content has changed; set `WatchClipboard = false` to turn that off. Record types are shared with `OndaTrail`, so register them once.

![Links to a record](../images/link-acik.png)

### Sticky notes on a field

"Don't call before noon" belongs on the phone field, not on someone's monitor. `Shift+F2` leaves a note on the current field or grid cell. Its corner folds, and everyone who opens that record reads the note there. `Ctrl+Shift+F2` goes to the next note in the window, opening its tab if needed.

```csharp
OndaSticky.Enable(new OndaStickyFolder(@"\\server\share\notes"), () => session.UserName);   // after sign-in
OndaSticky.Register("Account", (Account a) => a.Id);
OndaSticky.SetRecord(this, account);   // in your own forms; OndaEditForm<T> does this by itself
OndaSticky.SetField(txtPhone, "Phone"); // only if the grid column and the field have different captions
```

Grids need nothing else: any `OndaGrid` whose rows are a registered type shows the notes. **Done** removes a note for everyone, with an undo; only its author can edit it. A note can expire tomorrow, in a week or in a month. `OndaStickyFolder` keeps one file per note in a shared folder; implement the three methods of `IOndaStickyStore` to keep them in your database. Notes are not encrypted, so anyone who can read the store can read them. Notes on hidden fields and columns are not shown, and password fields don't take notes.

![Sticky notes on a field](../images/sticky-acik.png)

### Stamps on a record

The "APPROVED" stamp from paper, on screen. `Ctrl+Shift+D` opens the record's stamps; the one you pick sticks to the mouse and lands where you click. From the keyboard, the arrows move it, `Enter` stamps and `Esc` cancels. It shows who stamped and when, and everyone who opens the record sees it.

```csharp
OndaStamp.Enable(new OndaStampFolder(@"\\server\share\stamps"), () => session.UserName);   // after sign-in
OndaStamp.Define("APPROVED", OndaMessageKind.Success, canUse: _ => session.IsManager);
OndaStamp.Register("Request", (Request r) => r.No);
OndaStamp.SetRecord(this, request);    // in your own forms; OndaEditForm<T> does this by itself
OndaStamp.ShowIn(grid, "Stamp");       // small stamps in this grid column
OndaStamp.Stamping += (s, e) => { if (e.Record is Request { Amount: > 60000 }) e.Cancel("Needs the general manager."); };
```

A stamp never blocks the fields under it: clicks and typing go through, and it fades when the mouse is over it. Only the person who stamped can remove it, unless you set `CanRemove`; both stamping and removing can be undone. Use `Stamped` and `Removed` to change the record's status.

**A stamp is not a signature.** Anyone who can write to the shared folder can create or delete a stamp file under another name. Keep important approvals in your database by implementing the three methods of `IOndaStampStore`, and check permissions there too. A stamp does not lock the record.

![Stamps on a record](../images/stamp-acik.png)

## Theme

Light/dark theme and accent color in one line; every open window updates immediately:

```csharp
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));
OndaTheme.Radius = 8;   // corner radius
```

![Dark theme](../images/cust-koyu.png)

## Language

All text that the components display on screen (`Save`, `No records found`, validation messages, calendar names and so on) comes from the `OndaStrings` class. The default follows the UI culture of Windows: Turkish for `tr`, English otherwise. To fix the language, set it once at application startup:

```csharp
OndaStrings.Current = OndaStrings.English();
```

For details, and for defining your own language, see [Theme and localization](theme-and-localization.md).

## Next steps

- Listing data: [Grid (OndaGrid)](grid.md)
- Ready-made list/edit screens: [List and form](list-and-form.md)
- All input fields: [Input controls](inputs.md)
- Tabs, tree, drawer, command palette: [Shell and navigation](shell-and-navigation.md)
- Notifications, empty states, progress: [Feedback](feedback.md)
- Scheduler, kanban, pivot, dashboard, Gantt: [Onda Pro](pro.md)

[← Guide home](README.md)
