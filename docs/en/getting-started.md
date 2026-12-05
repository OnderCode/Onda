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

### NuGet

```powershell
dotnet add package Onda.WinForms
```

The `Onda.Core` package is pulled in automatically as a dependency.

If the package is not yet visible on nuget.org, download the `.nupkg` files from the [GitHub Releases](https://github.com/OnderCode/Onda/releases) page into a folder and add that folder as a local package source:

```powershell
dotnet nuget add source C:\Packages --name OndaLocal
dotnet add package Onda.WinForms --source OndaLocal
```

### As DLLs (Visual Studio)

The `Onda-x.y.z-dll.zip` file on the [GitHub Releases](https://github.com/OnderCode/Onda/releases) page has one folder per target: `net48`, `net8.0-windows`, `net10.0-windows`. Use **both** files from the folder that matches your project's target: `Onda.WinForms.dll` and `Onda.Core.dll`. The `.xml` files next to them contain the IntelliSense documentation; if they stay in the same folder, Visual Studio picks them up automatically.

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
    <PackageReference Include="Onda.WinForms" Version="1.8.0" />
  </ItemGroup>
</Project>
```

`ApplicationHighDpiMode` is recommended for sharp rendering on high-resolution displays; Onda draws every control according to the monitor's scale (details: [Theme and localization](../tema-ve-yerellestirme.md), Turkish).

## Starting from a template

The fastest way is the `dotnet new` template. It creates a ready-to-edit application with a single command:

```powershell
dotnet new install Onda.Templates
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
| `MainForm.cs` | Side menu and page switching; to add a page, add a menu item and one line in `CreatePage` |
| `Pages/Page.cs` | Page skeleton with a title, a subtitle and a content area |
| `Pages/HomePage.cs` | Summary cards, recent activity (`OndaTimeline`), quick actions |
| `Pages/CustomersPage.cs` | Search, filter, new/edit/delete with `OndaListView` + `OndaEditForm<T>` |
| `Pages/SettingsPage.cs` | Theme, accent color, corner radius and animation settings; choices are persisted |
| `Data/SampleData.cs` | In-memory sample data; replace it with your own data access |
| `AppSettings.cs` | Stores preferences under `%LOCALAPPDATA%` |

If the package is not yet visible on nuget.org, download the `Onda.Templates`, `Onda.WinForms` and `Onda.Core` `.nupkg` files from the [GitHub Releases](https://github.com/OnderCode/Onda/releases) page, install the template with `dotnet new install <path>\Onda.Templates.x.y.z.nupkg`, and add the folder as a local package source as shown above.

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

A real business screen usually has a menu on the left and a page on the right:

```csharp
sealed class MainShell : OndaForm
{
    readonly OndaSideMenu _menu = new() { Title = "Onda ERP", Subtitle = "Head office", UserName = "Jane Doe", UserRole = "Accounting" };
    readonly OndaPanel _content = new() { Dock = DockStyle.Fill };

    public MainShell()
    {
        Text = "Onda ERP";
        Size = new Size(1380, 900);
        _menu.Items.Add(OndaMenuItem.Header("Sales"));
        _menu.Items.Add(new OndaMenuItem("Customers", "\uE716", "customers"));
        _menu.Items.Add(new OndaMenuItem("Invoices", "\uE8A5", "invoices") { Badge = "3" });
        _menu.Items.Add(OndaMenuItem.Header("Stock"));
        _menu.Items.Add(new OndaMenuItem("Products", "\uE7B8", "products"));

        Controls.Add(_content);   // Fill first, then the side menu
        Controls.Add(_menu);
        _menu.SelectedChanged += (_, _) => OpenPage(_menu.SelectedItem?.Tag as string);
    }

    void OpenPage(string? key) { /* place the matching page into _content */ }
}
```

Icons come from the Segoe Fluent Icons font that ships with Windows; write them in code as escape sequences such as `"\uE716"`. For a complete example, see `samples/Onda.Demo/ShellForm.cs` in the repository.

![Onda demo application](../images/cust-acik.png)

## Theme

Light/dark theme and accent color in one line; every open window updates immediately:

```csharp
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));
OndaTheme.Radius = 8;   // corner radius
```

![Dark theme](../images/cust-koyu.png)

## Language

All text that the components display on screen (`Save`, `No records found`, validation messages, calendar names and so on) comes from the `OndaStrings` class. The default is Turkish; to switch to English, set it once at application startup:

```csharp
OndaStrings.Current = OndaStrings.English();
```

For details, and for defining your own language, see [Theme and localization](../tema-ve-yerellestirme.md) (Turkish).

## Next steps

- Listing data: [Grid (OndaGrid)](grid.md)
- Ready-made list/edit screens: [List and form](list-and-form.md)
- All input fields: [Giriş alanları](../girisler.md) (Turkish)
- Tabs, tree, drawer, command palette: [Kabuk ve gezinme](../kabuk-ve-gezinme.md) (Turkish)
- Notifications, empty states, progress: [Geri bildirim](../geri-bildirim.md) (Turkish)
- Scheduler, kanban, pivot, dashboard, Gantt: [Onda Pro](../pro.md) (Turkish)

[← Guide home](README.md)
