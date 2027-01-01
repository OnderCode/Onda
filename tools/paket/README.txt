ONDA v{SURUM} - UI components for WinForms and Blazor
ondercode.com/projeler/onda

IN THIS FOLDER
  demo\       Onda.Demo.exe: no installation, just double-click it.
  kitaplik\   The DLLs for your project (net48, net8.0-windows, net10.0-windows)
  paketler\   The same components as packages, the Blazor package and a project template
  kilavuz\    The guide and API reference: open en\index.html, works offline.

The demo opens in the language of your Windows. To choose it yourself:
  Onda.Demo.exe --lang en

SHORTEST WAY: THE DLL
  1. In kitaplik, open the folder that matches the target of your project.
  2. Add Onda.WinForms.dll and Onda.Core.dll to your project as references
     (Visual Studio: Dependencies > Add Project Reference > Browse).
  3. Derive your form from OndaForm instead of Form:

     using Onda;
     public class MainForm : OndaForm
     {
         public MainForm()
         {
             Text = "Hello";
             Controls.Add(new OndaButton { Text = "Save", Left = 30, Top = 80 });
         }
     }

WITH PACKAGES (assumes you unpacked this folder to C:\Onda)
  dotnet nuget add source C:\Onda\paketler --name Onda
  dotnet add package Onda.WinForms

READY-MADE APPLICATION TEMPLATE (menu, customer list, record form, settings)
  dotnet new install C:\Onda\paketler\Onda.Templates.{SURUM}.nupkg
  dotnet new onda-app -n StockTracker

If "Windows protected your PC" appears: the demo is not digitally signed.
"More info" > "Run anyway".

The demo also shows the Onda Pro pages (scheduler, kanban, pivot, Gantt, charts).
The Pro components are not in the kitaplik and paketler folders.

Terms of use: LICENSE.txt
All companies, people and amounts in the demo are made up.

(c) 2026 Abdurrahman Onder
