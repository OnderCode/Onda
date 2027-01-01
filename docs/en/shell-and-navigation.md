# Application shell, layout and navigation

This page covers the components that form the skeleton of an Onda application: startup (`OndaApp`), shell (`OndaShell`) and page (`OndaPage`), the frameless window, side menu, containers such as card and panel, tabs, toolbar, tree, wizard, splitter, accordion, drawer, command palette, context menu and tooltip. All are used with `using Onda;` and follow the theme (light/dark, accent colour) and DPI scale by themselves.

Contents:

- [OndaApp](#ondaapp)
- [OndaShell](#ondashell)
- [OndaPage](#ondapage)
- [OndaForm](#ondaform)
- [OndaSideMenu and OndaMenuItem](#ondasidemenu-and-ondamenuitem)
- [OndaPanel](#ondapanel)
- [OndaCard](#ondacard)
- [OndaLabel](#ondalabel)
- [OndaTabs](#ondatabs)
- [OndaToolbar](#ondatoolbar)
- [OndaTreeView](#ondatreeview)
- [OndaWizard](#ondawizard)
- [OndaSplitContainer](#ondasplitcontainer)
- [OndaAccordion](#ondaaccordion)
- [OndaDrawer](#ondadrawer)
- [OndaCommandPalette](#ondacommandpalette)
- [OndaContextMenu](#ondacontextmenu)
- [OndaTooltip](#ondatooltip)
- [OndaTour](#ondatour)
- [OndaNotificationBell and OndaNotificationCenter](#ondanotificationbell-and-ondanotificationcenter)
- [OndaTrail](#ondatrail)
- [OndaFind](#ondafind)
- [OndaLink](#ondalink)
- [OndaSticky](#ondasticky)
- [OndaStamp](#ondastamp)

---

## OndaApp
Application startup. It takes over the parts that are rewritten in every program: culture, single-instance check, splash screen, unexpected-error window and log, and remembering the theme and window position.

```csharp
[STAThread]
static int Main()
{
    ApplicationConfiguration.Initialize();          // not needed on .NET Framework
    var app = new OndaApp("Stok Takip")
    {
        Culture = new CultureInfo("tr-TR"),
        SingleInstance = true,
    };
    app.Startup = async durum =>
    {
        durum.Report("Veritabanı hazırlanıyor…");
        await Veritabani.HazirlaAsync();
    };
    return app.Run(shell =>
    {
        shell.AddPage<BugunPage>("Bugün", OndaIcons.Home, Keys.F2);
        shell.AddPage<SiparislerPage>("Siparişler", OndaIcons.Cart, Keys.F3);
    });
}
```

To run with your own main window: `app.Run(() => new MainForm())`.

| Member | Default | Description |
|---|---|---|
| `Name` | — | Display name; the settings and log folder is also derived from it (`%LOCALAPPDATA%\<name>`). |
| `Settings` | from the name | Settings store. For a portable installation give `OndaSettingsStore.ForFile(path)`; it also becomes `OndaSettingsStore.Default`. |
| `Culture` | Windows setting | Culture of all threads. |
| `SingleInstance` | `false` | When the program is started a second time the existing window comes forward (`Activated` event). Copies that use the same settings file count as the same program. |
| `RememberWindow`, `RememberTheme` | `true` | The window position and the theme the user chose. Only the theme values the user changed are stored, so you can change the program's default colour later. |
| `Startup` | — | Work to do before the window. Runs in the background; a splash screen appears if it takes longer than 0.3 seconds. If it fails the program does not open and `Run` returns 1. |
| `Error` | — | On an unexpected error this event comes first; `Handled = true` hides the window. |
| `Report(ex)`, `Log(ex)` | — | Reports an error you caught with the window / only writes it to the log. |
| `LogFile` | — | `hata.log`; when it passes 1 MB the old one becomes `hata.log.old`. |

- `Startup` does not run on the UI thread: do not touch controls in it, and report progress with `Report`.
- In .NET an unhandled error on a background thread (`new Thread`) always ends the program; Onda logs and reports it but cannot stop that.

---

## OndaShell
Application shell: side menu, pages, back/forward history, shortcuts and the `Ctrl+K` command palette. Derives from `OndaForm`; use it on its own or with `OndaApp`.

![Application shell](../images/appshell-acik-siparisler.png)

```csharp
var shell = new OndaShell { Text = "Sipariş Takip" };
shell.SideMenu.Subtitle = "Merkez şube";

shell.AddGroup("Günlük");
shell.AddPage<BugunPage>("Bugün", OndaIcons.Home, Keys.F2);
shell.AddPage<SiparislerPage>("Siparişler", OndaIcons.Cart, Keys.F3).Badge = "4";
shell.AddDetailPage<SiparisPage>("Sipariş");                      // not shown in the menu

shell.AddGroup("Yönetim");
shell.AddPage<KullanicilarPage>("Kullanıcılar", OndaIcons.Lock).Visible = oturum.Yonetici;
shell.AddPage("rapor", "Raporlar", OndaIcons.Document, () => servisler.GetRequiredService<RaporPage>());

shell.AddCommand("Yeni sipariş", () => shell.Navigate<SiparislerPage>()?.Yeni(), OndaIcons.Add, Keys.Control | Keys.N);
```

A page can be an `OndaPage` or any control. It is created when first opened and then stays in memory.

| Member | Description |
|---|---|
| `AddGroup`, `AddPage<T>`, `AddPage(anahtar, …, işlev)` | Menu heading and page. `AddPage` returns an `OndaShellEntry`: `Badge`, `Text`, `Visible`, `InMenu`. |
| `AddDetailPage<T>` | A detail page not shown in the menu; its header gets a back button and the page it came from stays selected in the menu. |
| `AddCommand` | A command: its shortcut works everywhere and it appears in the palette; `inMenu: true` also adds it to the menu. |
| `Navigate<T>(değer)`, `Navigate(anahtar, değer)` | Opens the page. `Navigate<T>` returns the page, or `null` if it could not be opened. |
| `GoBack`, `GoForward`, `CanGoBack`, `CanGoForward` | History; the page is remembered with its parameter. |
| `ReloadCurrentAsync` | Refreshes the open page (after a record changed in a window). |
| `Navigating`, `Navigated` | Before (`Cancel`) and after navigation. |
| `SideMenu`, `Palette` | The underlying components. Add record search with `Palette.Provider`. |

| Key | Action |
|---|---|
| `Alt+Left`, `Alt+Right`, side buttons of the mouse | Back, forward |
| `F5` | Refreshes the open page |
| `Ctrl+K` | Command palette (turn off with `UsePalette = false`) |

- `Visible = false` removes the page from the menu, palette and shortcuts, and `Navigate` does not open it either. This only simplifies the UI; the real permission check must stay in your business layer.
- The user is asked when leaving a page with unsaved changes and when closing the window (`OndaPage.HasUnsavedChanges`).

---

## OndaPage
Application page: title, buttons at the top right, content area and every state of loading data.

![Skeleton while loading](../images/appshell-acik-yukleniyor.png)

```csharp
sealed class SiparislerPage : OndaPage
{
    readonly OndaGrid _liste = new() { Dock = DockStyle.Fill };

    public SiparislerPage()
    {
        var yeni = new OndaButton { Text = "Yeni sipariş", Icon = OndaIcons.Add, Width = 140 };
        yeni.Click += (_, _) => Yeni();
        AddHeaderActions(yeni);
        Content.Controls.Add(_liste);                              // controls are added to Content
        _liste.RowActivated += (_, e) => Shell?.Navigate<SiparisPage>(((Siparis)e.Item).No);
    }

    protected override async Task LoadAsync(CancellationToken iptal)
    {
        var kayitlar = await Db.SiparislerAsync(iptal);
        if (kayitlar.Count == 0) { ShowEmpty("Henüz sipariş yok", "İlk siparişi ekleyin.", "Yeni sipariş", Yeni); return; }
        _liste.DataSource = kayitlar;
        Subtitle = $"{kayitlar.Count} sipariş";
    }
}
```

**Loading.** `LoadAsync` runs each time the page is shown, on `F5` and when `ReloadAsync()` is called.
- A skeleton is shown on the first load and a thin bar at the top on later ones. Neither appears when loading is quick.
- Two loads never run at the same time. If a refresh is requested during a load, the cancellation token fires and the method runs once more when that load ends; the result of an old query cannot overwrite a new one.
- If the first load fails, the page shows the error and "Try again". If data arrived earlier it stays on screen and the error is reported with a notification. The `LoadFailed` event comes before either.
- Calling `ReloadAsync` inside `LoadAsync` (or from the event of a filter filled there) does nothing, so there is no endless loop.

| Member | Default | Description |
|---|---|---|
| `Title`, `Subtitle` | name in the menu, `""` | Title and the dimmed text below it. |
| `Content` | — | The area controls are added to. |
| `AddHeaderActions(…)` | — | The buttons at the top right. |
| `LayoutContent(alan)` | — | Override to place controls by hand; called on every resize. Not needed if you use Dock. |
| `ContentMargin`, `ShowHeader` | `28`, `true` | Margin; page without a header. |
| `ShowEmpty`, `ShowContent`, `State` | — | Empty state and the state of the page (`Ready`, `Loading`, `Empty`, `Error`). |
| `RefreshOnShow` | `true` | If off, data loads only the first time the page is shown and when the parameter changes. |
| `Parameter`, `OnNavigatedTo(değer)` | — | The value passed to `Navigate`. |
| `HasUnsavedChanges`, `ConfirmLeave()` | `false` | Unsaved-changes flag; override `ConfirmLeave` to ask your own "save / discard" question. |

> If a search has no results use the list's `EmptyText`, not `ShowEmpty`: the empty state hides the search box too.

---

## OndaForm
A borderless window with a Windows 11 look: its own title bar, minimise/maximise/close buttons, resizing from the edges and theme support. Derive your forms from `OndaForm` instead of `Form`. When maximised it does not cover the taskbar (it fits the working area).

The window habits of Windows work: `Win+Left` / `Win+Right` snap it to half the screen, and so do dragging the title bar to a screen edge and double-clicking it to maximise. On Windows 11, resting on the maximise button opens the snap layouts. When another program becomes active, the title text and buttons fade.

![Onda window, dark theme](../images/cust-koyu.png)

### Quick start
```csharp
using Onda;

sealed class AnaForm : OndaForm
{
    public AnaForm()
    {
        Text = "Onda Ticaret – Cari yönetimi";
        TitleIcon = "";            // Segoe Fluent Icons glyph
        Size = new Size(1280, 800);
        MinimumSize = new Size(1000, 640);
        CloseOnEscape = false;
        AnimateOpen = true;              // must be set before the form is shown

        // content with Dock = Fill goes below the title bar
        Controls.Add(new OndaPanel { Dock = DockStyle.Fill });
    }
}

// Modal dialog: the owner form dims slightly
sealed class AyarForm : OndaForm
{
    public AyarForm() { Text = "Ayarlar"; DimOwner = true; AnimateOpen = true; CloseOnEscape = true; ShowMaximizeButton = false; Resizable = false; }
}

// using var dlg = new AyarForm(); dlg.ShowDialog(this);
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Text in the title bar. |
| `TitleIcon` | `string` | `""` | Icon glyph to the left of the title (Segoe Fluent Icons). |
| `CaptionHeight` | `int` | `42` | Height of the title bar (logical pixels, at least 28). |
| `ShowMinimizeButton` | `bool` | `true` | Minimise button. |
| `ShowMaximizeButton` | `bool` | `true` | Maximise/restore button (hidden if `Resizable` is off). |
| `Resizable` | `bool` | `true` | Resizing from the edges; if off, the maximise button is hidden too. |
| `CloseOnEscape` | `bool` | `false` | Esc closes the window. |
| `DimOwner` | `bool` | `false` | With `ShowDialog` a veil covers the owner window and is removed on close. |
| `AnimateOpen` | `bool` | `false` | Scale (96% → 100%) and fade animation on opening (150 ms). |
| `DisplayRectangle` | `Rectangle` | — | Usable area without the title bar and edge grips; `Dock`/`Anchor` work relative to it. |

### Events
`OndaForm` uses the events of `Form` (`Shown`, `FormClosing`, `Resize` and so on) as they are; it defines no extra ones.

### Keyboard
| Key | Action |
|---|---|
| `Win+Sol`, `Win+Sağ` | Snaps the window to half the screen (if `Resizable` is on). |
| `Win+Yukarı`, `Win+Aşağı` | Maximises, restores, minimises. |
| `Esc` | Closes the window if `CloseOnEscape` is on. |
| `OndaButton.Shortcut` | The `Shortcut` key of any `OndaButton` on the form clicks that button while the form is active (if it is visible and enabled). |

### Tips
- `DimOwner` works only for modal forms (`ShowDialog`) that have an owner. For `OndaMessageBox` the same behaviour is controlled by `OndaMessageBox.DimOwner` (`true` by default).
- Set `AnimateOpen` before `Show`/`ShowDialog` (in the constructor); setting it later has no effect. If motion is off (`OndaTheme.Animations = false` or the system setting) the animation is skipped.
- The form background and border update by themselves when the theme changes. Do not set `BackColor`/`ForeColor` yourself.
- The title bar is not part of `DisplayRectangle`; docked controls sit below it. With an absolute `Location`, coordinates are counted from the top left corner of the form, so keep Y larger than `CaptionHeight`. To avoid confusion use `Dock` or an `OndaPanel`.

---

## OndaSideMenu and OndaMenuItem
ERP side menu: brand area, grouped menu (headings), counter badges, sliding collapse, a user card at the bottom and a one-click light/dark button. Used for the main navigation on the left; place the content panel on the right with `Dock = Fill`.

![Side menu and page body](../images/look-acik.png)

### Quick start
```csharp
using Onda;

var menu = new OndaSideMenu
{
    Title = "Onda ERP",
    Subtitle = "Onda Ticaret A.Ş.",
    UserName = "Ayşe Kaya",
    UserRole = "Muhasebe müdürü",
};
var panel = new OndaPanel { Dock = DockStyle.Fill };

var cari = new OndaMenuItem("Cari hesaplar", "", "cari") { Badge = "12" };
menu.Items.Add(OndaMenuItem.Header("Satış"));
menu.Items.Add(cari);
menu.Items.Add(new OndaMenuItem("Faturalar", "", "fatura"));
menu.Items.Add(OndaMenuItem.Header("Stok"));
menu.Items.Add(new OndaMenuItem("Ürünler", "", "urun"));

Controls.Add(panel);
Controls.Add(menu);                       // Dock = Left by itself

menu.SelectedChanged += (_, _) => Goster(menu.SelectedItem?.Tag as string);
menu.SelectedItem = cari;                 // first page
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Items` | `List<OndaMenuItem>` | empty | Menu rows and headings. |
| `SelectedItem` | `OndaMenuItem?` | `null` | The selected item; a heading cannot be selected. Setting it raises `SelectedChanged`. |
| `Title` | `string` | `"Onda"` | Brand name (its first letter appears in the logo box). |
| `Subtitle` | `string` | `"ERP"` | Dimmed line below the brand. |
| `UserName` | `string` | `""` | If set, a user card at the bottom (initials become the avatar). |
| `UserRole` | `string` | `""` | Line below the user name. |
| `ShowThemeToggle` | `bool` | `true` | Light/dark button at the bottom. |
| `Collapsed` | `bool` | `false` | Collapsed (icons only) view; the change is animated. |
| `ExpandedWidth` | `int` | `256` | Expanded width (logical pixels). |
| `CollapsedWidth` | `int` | `72` | Collapsed width. |

`OndaMenuItem` members:

| Member | Type | Description |
|---|---|---|
| `Text` | `string` | Row text. |
| `Icon` | `string` | Segoe Fluent Icons glyph. |
| `Badge` | `string?` | Counter badge on the right; becomes a red dot in the collapsed menu. |
| `Tag` | `object?` | Free data such as a page key. |
| `IsHeader` | `bool` | Heading row (cannot be selected). |
| `OndaMenuItem.Header(text)` | static | Creates a heading item. |

### Events
| Event | When |
|---|---|
| `SelectedChanged` | When `SelectedItem` changes (click, keyboard or code). |

### Keyboard
| Key | Action |
|---|---|
| `↑` / `↓` | Previous / next item (headings are skipped). |
| `Home` / `End` | First / last item. |

Clicking the brand area or the arrow on the right collapses/expands the menu. In the collapsed menu, hovering an item shows its name as a tooltip. If the list does not fit it scrolls with the mouse wheel.

### Tips
- `Items` is a plain `List<>` without change notification. If you add/remove items while the menu is on screen, call `menu.Invalidate()` afterwards. Most applications add items in the constructor and do not need this.
- The simplest pattern is to put a page key (`string`) in `Tag` and switch pages in `SelectedChanged`. Create pages when first opened and cache them so the form opens quickly.
- The menu scrolls in short windows such as 780 pixels; group many items with headings.
- If `UserName` is empty and `ShowThemeToggle` is off, no bottom area is reserved.

---

## OndaPanel
A flicker-free plain container that follows the theme. Used for the page background and for grouping areas; replaces the standard `Panel`.

### Quick start
```csharp
using Onda;

var zemin = new OndaPanel { Dock = DockStyle.Fill };                    // background colour
var kutu  = new OndaPanel { UseSurface = true, Height = 120, Dock = DockStyle.Top };  // card colour

kutu.Controls.Add(new OndaLabel { Text = "Dönem özeti", Style = OndaLabelStyle.Title, Location = new Point(16, 16) });
zemin.Controls.Add(kutu);
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `UseSurface` | `bool` | `false` | `true`: card colour (`Surface`); `false`: page background colour (`Background`). |

For subclasses the helpers `Dpi(int)`, `Dpi(float)`, `DpiScale` and `OnDpiScaleChanged()` are available as `protected`.

### Tips
- The colour updates by itself when the theme changes; do not set `BackColor`.
- If you derive your own component from `OndaPanel`, scale sizes with `Dpi(...)`.

---

## OndaCard
A card with a title and rounded corners. Controls can be placed in it (designer supported). `Hoverable` makes it rise on hover and `Clickable` makes it clickable.

### Quick start
```csharp
using Onda;

var kart = new OndaCard
{
    Title = "Vadesi geçen faturalar",
    Icon = "",
    Size = new Size(360, 180),
    Hoverable = true,
    Clickable = true,
};
var tutar = new OndaLabel { Text = "₺ 184.250,00", Style = OndaLabelStyle.Header };
tutar.Location = new Point(kart.Padding.Left, kart.ContentTop);   // start below the title
kart.Controls.Add(tutar);
kart.Click += (_, _) => FaturaListesiniAc();
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Title; if set, a 52 px title band is drawn at the top. |
| `Icon` | `string` | `""` | Icon glyph in a coloured box to the left of the title. |
| `Hoverable` | `bool` | `false` | Rises by 2 px on hover, the shadow deepens and the border moves to the accent colour. It rises only when `Dock = None`. |
| `Clickable` | `bool` | `false` | Hand cursor, pressed state, focus with `Tab` and `Click` with `Enter`/`Space`. |
| `ContentTop` | `int` (read-only) | — | The Y where the content area starts (below the title if there is one). |
| `Padding` | `Padding` | 16 | Padding. |

### Events
Standard control events such as `Click` and `MouseEnter` are used. With `Clickable`, releasing `Enter`/`Space` also raises `Click`.

### Keyboard
| Key | Action |
|---|---|
| `Enter` / `Boşluk` | Raises `Click` on a `Clickable` card. |

### Tips
- On a card with a title, docked children start below the title band; with an absolute `Location` use `ContentTop`.
- `Hoverable` draws the card 4 px inwards (room for the shadow); space the cards accordingly. In the dark theme a slight highlight replaces the shadow.
- Moving onto a control inside the card does not end the hover state; the highlight stays while the cursor is inside the card.

---

## OndaLabel
Text that follows the theme. `Style` selects formats such as heading, caption and code.

### Quick start
```csharp
using Onda;

var baslik = new OndaLabel { Text = "Cari kart", Style = OndaLabelStyle.Header, Location = new Point(16, 16) };
var alt    = new OndaLabel { Text = "Ege Yapı Malzemeleri Ltd. Şti.", Style = OndaLabelStyle.Muted, Location = new Point(16, 52) };
var kod    = new OndaLabel { Text = "TR33 0006 1005 1978 6457 8413 26", Style = OndaLabelStyle.Code, Location = new Point(16, 80) };
Controls.AddRange(new Control[] { baslik, alt, kod });
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Style` | `OndaLabelStyle` | `Body` | `Body`, `Strong` (semi-bold), `Muted` (dimmed), `Caption` (small, dimmed), `Title`, `Header` (large heading), `Code` (monospaced). |
| `AutoSize` | `bool` | `true` | Comes from `Label`; for a fixed size set it to `false` and give a `Size`. |

### Tips
- The font and colour are applied again when the theme changes; a `Font`/`ForeColor` you set is overwritten at the next theme change.
- The background is transparent, so it looks natural on cards and panels.
- Mnemonics are off (`UseMnemonic = false`); the `&` character is written as is.

---

## OndaTabs
A tabbed container: a drawn tab strip at the top (sliding accent line, badge, close button, scroll arrows on overflow) and the selected page below. Tabs can be reordered by dragging. Good for screens with many sections, such as an account card or settings.

![Tabs and toolbar](../images/tabs-acik.png)

### Quick start
```csharp
using Onda;

var sekmeler = new OndaTabs { Dock = DockStyle.Fill };

var genel   = new OndaTabPage("Genel")     { Icon = "" };
var hareket = new OndaTabPage("Hareketler") { Icon = "", Badge = "12" };
var notlar  = new OndaTabPage("Notlar")     { Icon = "", Closable = true };

genel.Controls.Add(new OndaTextBox { Label = "Unvan", Text = "Ege Yapı Malzemeleri Ltd. Şti.", Location = new Point(18, 18), Width = 360 });
sekmeler.TabPages.Add(genel);
sekmeler.TabPages.Add(hareket);
sekmeler.TabPages.Add(notlar);

sekmeler.TabClosing += (_, e) =>
{
    if (!OndaMessageBox.Ask(FindForm(), "Notlar sekmesi kapatılsın mı?", "Sekmeyi kapat")) e.Cancel = true;
};
sekmeler.TabsReordered += (_, e) => OndaToast.Info($"{e.Page.Text}: {e.OldIndex + 1} → {e.NewIndex + 1}");
Controls.Add(sekmeler);
```

### Main properties
`OndaTabs`:

| Property | Type | Default | Description |
|---|---|---|---|
| `TabPages` | `OndaTabPageCollection` | empty | The pages; `Add`/`Remove` put the page into / take it out of the control. |
| `SelectedIndex` | `int` | `-1` (`0` once the first page is added) | Index of the selected tab. |
| `SelectedTab` | `OndaTabPage?` | — | The selected page; can be set. |
| `AllowTabReorder` | `bool` | `true` | Reordering tabs with the mouse or keyboard. |
| `PageArea` | `Rectangle` | — | The page area below the strip (read-only). |

`OndaTabPage` (derives from `OndaPanel`, controls are added to it):

| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Tab title (shortened with `…` beyond 220 px, the full text is in the tooltip). |
| `Icon` | `string` | `""` | Glyph in the title. |
| `Badge` | `string` | `""` | Badge text next to the title; none if empty. |
| `Closable` | `bool` | `false` | Close (x) button on the tab. |

Methods: `CloseTab(page)` (raises `TabClosing` first; if not cancelled, removes the tab and disposes the page), `SelectNext(int dir)` (+1/-1, cycling), `MoveTab(oldIndex, newIndex)`.

### Events
| Event | When |
|---|---|
| `SelectedIndexChanged` | When the selected tab changes. |
| `TabClosing` | Before closing; `e.Cancel = true` prevents it. |
| `TabClosed` | After a tab is closed. |
| `TabsReordered` | When the order changes (`OldIndex`, `NewIndex`, `Page`). |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | Next / previous tab (cycling). |
| `←` / `→` | Previous / next tab while the strip has the focus. |
| `Ctrl+Shift+←` / `Ctrl+Shift+→` | Moves the selected tab left / right (if `AllowTabReorder` is on). |
| `Delete` | Closes a `Closable` tab. |
| `Esc` | Cancels dragging. |

The middle mouse button closes a `Closable` tab; on an overflowing strip the wheel and the arrows scroll the tabs.

### Tips
- Add pages with `TabPages.Add`; do not set the page's `Dock`, `OndaTabs` sizes it to fill the area below the strip.
- `CloseTab` disposes the page. If you want to show the tab again later, hide it with your own logic instead, or create a new `OndaTabPage`.
- In `TabClosing` you can warn about unsaved changes and cancel with `e.Cancel = true`.
- Each page should arrange its content in its `Resize` event; the page size follows the strip and the window.

---

## OndaToolbar
ERP button strip: flat (ghost) buttons, separator, right-aligning spacer and drop-down buttons. Items that do not fit go to the "…" menu on the right. The height is fixed (44 logical pixels).

### Quick start
```csharp
using Onda;

var bar = new OndaToolbar { Dock = DockStyle.Top };

bar.AddAction(OndaAction.New,  (_, _) => YeniCari());
bar.AddAction(OndaAction.Save, (_, _) => Kaydet()).Hint = "Kaydet (Ctrl+S)";
bar.AddSeparator();

var yazdir = bar.AddAction(OndaAction.Print);                       // drop-down button
yazdir.DropDownItems.Add(new OndaToolbarButton("Cari ekstre", "", (_, _) => Ekstre()));
yazdir.DropDownItems.Add(new OndaToolbarButton("Bakiye özeti", "", (_, _) => Ozet()));
yazdir.DropDownItems.Add(new OndaToolbarSeparator());
yazdir.DropDownItems.Add(new OndaToolbarButton("Etiket yazdır", "", (_, _) => Etiket()));

bar.AddSpacer();                                                    // the following items align right
bar.AddButton("Excel'e aktar", "", (_, _) => Aktar());
Controls.Add(bar);
```

### Main properties
`OndaToolbar`:

| Member | Type | Description |
|---|---|---|
| `Items` | `OndaToolbarItemCollection` | Button, separator and spacer items. |
| `AddButton(text, icon, onClick)` | `OndaToolbarButton` | Adds a button with text/icon. |
| `AddAction(OndaAction, onClick)` | `OndaToolbarButton` | Adds a ready-made action (Save, New, Delete, Print, Excel…); text, icon and colour come from `OndaActions`. |
| `AddSeparator()` | `OndaToolbarSeparator` | Vertical separator line. |
| `AddSpacer()` | `OndaToolbarSpacer` | Fills the remaining space; the items after it align right. |
| `PerformClick(button)` | `void` | Runs the button as if clicked (opens the menu of a drop-down button). |
| `CloseMenu()` | `void` | Closes the open menu. |
| `VisibleItemCount` / `OverflowCount` | `int` | Number of items visible in the bar / moved to the overflow menu. |

`OndaToolbarButton`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Button text. |
| `Icon` | `string` | `""` | Icon glyph. |
| `Hint` | `string` | `""` | Tooltip shown on hover. |
| `Enabled` | `bool` | `true` | If disabled it cannot be clicked and the keyboard focus skips it. |
| `Action` | `OndaAction?` | `null` | Setting it takes the text and icon from the ready-made action. |
| `DropDownItems` | `Collection<OndaToolbarItem>` | empty | If filled, a click opens a drop-down menu (buttons and separators can be added; nested menus are supported). |
| `Tag` | `object?` | `null` | Free data. |

`OndaAction` values: `None, Save, New, Edit, Delete, Cancel, Close, Ok, Search, Refresh, Print, Export, Excel, Filter, Back, Next, Send, Upload, Download, Settings, Copy`.

### Events
| Event | When |
|---|---|
| `OndaToolbar.ItemClicked` | When a button or drop-down item runs (`e.Item`). |
| `OndaToolbarButton.Click` | When that button runs (also for drop-down items). |

### Keyboard
| Key | Action |
|---|---|
| `←` / `→` | Moves between buttons. |
| `Home` / `End` | First / last button. |
| `Enter` / `Boşluk` | Runs the button; opens the menu if it has one. |
| `↓` / `F4` | Opens the menu of a drop-down button. |

### Tips
- When the bar is narrow, overflowing items go to the "…" menu and spacers (`AddSpacer`) are dropped; put the most important actions first.
- A menu item added with `OndaAction.Delete` is drawn as dangerous (red) in the menu.
- The height of the bar is fixed; setting `Height` has no effect. Give the width with `Dock = Top`.
- On drop-down buttons `Click` is raised only when a sub-item is picked; clicking the parent button opens the menu.

---

## OndaTreeView
A virtually drawn tree: expand/collapse arrows, check boxes (three-state), search and highlighting that ignore Turkish letter differences, a thin scroll bar, full keyboard support and drag-and-drop editing. Good for charts of accounts, folders and permission trees, and smooth with thousands of nodes (only visible rows are drawn).

![Chart of accounts tree and wizard](../images/tree-acik.png)

### Quick start
```csharp
using Onda;

var agac = new OndaTreeView { Dock = DockStyle.Fill, CheckBoxes = true, AllowNodeDrag = true };

agac.BeginUpdate();
var kasa = agac.Nodes.Add("100 Kasa", "", badge: "₺ 84.250");
kasa.Children.Add("100.01 TL Kasası", "", badge: "₺ 61.400");
kasa.Children.Add("100.02 Döviz Kasası (USD)", "", badge: "₺ 22.850");
var banka = agac.Nodes.Add("102 Bankalar", "", badge: "₺ 1.920.600");
banka.Children.Add("102.01 Ziraat Bankası Vadesiz", "");
kasa.Expanded = true;
agac.EndUpdate();

arama.TextChanged += (_, _) => agac.FilterText = arama.Text.Trim();   // "isik" finds "Işık" too
agac.NodeActivated += (_, e) => HesapAc(e.Node.Tag);
agac.NodeChecked   += (_, e) => Say($"{agac.CheckedNodes().Count(n => n.Children.Count == 0)} hesap işaretli");
agac.NodeDropped   += (_, e) => OndaToast.Success($"{e.Node.Text} taşındı.");
```

### Main properties
`OndaTreeView`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Nodes` | `OndaTreeNodeCollection` | empty | Root nodes. `Add(text, icon, tag, badge)` creates a node; `AddRange` adds many. |
| `SelectedNode` | `OndaTreeNode?` | `null` | The selected node (setting it scrolls it into view). |
| `CheckBoxes` | `bool` | `false` | A check box at the start of each row. |
| `RowHeight` | `int` | `32` | Row height (logical, at least 20). |
| `Indent` | `int` | `20` | Indent per level (logical, at least 8). |
| `FilterText` | `string` | `""` | Search; matching nodes and their ancestors stay visible and the match is highlighted. |
| `EmptyText` | `string` | "No matching records" | Text shown when the search finds nothing. |
| `AllowNodeDrag` | `bool` | `false` | Rearranging nodes by dragging. |
| `BeginUpdate()` / `EndUpdate()` | `void` | — | For postponing repaints while adding many nodes. |
| `ExpandAll()` / `CollapseAll()` | `void` | — | Expand / collapse all. |
| `AllNodes()` | `IEnumerable<OndaTreeNode>` | — | All nodes (depth first). |
| `Find(predicate)` | `OndaTreeNode?` | — | First node that satisfies the condition. |
| `CheckedNodes()` | `IEnumerable<OndaTreeNode>` | — | Checked nodes (leaves and parents). |
| `EnsureVisible(node)` | `void` | — | Expands the ancestors and scrolls the node into view. |

`OndaTreeNode`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Text`, `Icon`, `Badge` | `string` | `""` | Text, icon glyph, small badge on the right (balance, count and so on). |
| `Tag` | `object?` | `null` | Free data. |
| `Children` | `OndaTreeNodeCollection` | empty | Child nodes. |
| `Parent` | `OndaTreeNode?` | — | Parent (`null` at the root). |
| `Expanded` | `bool` | `false` | Whether the children are expanded. |
| `Checked` | `bool` | `false` | Setting a parent spreads to all children; the parent updates when children change. |
| `CheckState` | `OndaCheckState` | — | `Unchecked`, `Checked`, `Indeterminate` (three states). |
| `AllowDrag` / `AllowDrop` | `bool` | `true` | Whether the node can be dragged / nodes can be dropped into it. |
| `Depth` | `int` | — | How many levels below the root. |

### Events
| Event | When |
|---|---|
| `SelectedNodeChanged` | When the selected node changes. |
| `NodeActivated` | Double click or `Enter` (`e.Node`). |
| `NodeChecked` | When the check state of a node changes. |
| `NodeDragging` | When the target/position changes while dragging; `e.Cancel = true` forbids dropping there (`Node`, `Target`, `Position`: `Before`/`After`/`Inside`). |
| `NodeDropped` | After the node has moved (`OldParent`, `OldIndex`, `NewParent`, `NewIndex`). |

### Keyboard
| Key | Action |
|---|---|
| `↑` / `↓` | Previous / next row. |
| `→` | Expands if collapsed, otherwise goes to the first child. |
| `←` | Collapses if expanded, otherwise goes to the parent. |
| `Home` / `End` / `PageUp` / `PageDown` | To the start, to the end, page by page. |
| `Boşluk` | Changes the check mark if `CheckBoxes` is on. |
| `Enter` | `NodeActivated`. |
| `Ctrl+↑` / `Ctrl+↓` | Moves the node among its siblings if `AllowNodeDrag` is on. |
| `Ctrl+←` | Moves it one level up. |
| `Ctrl+→` | Moves it into the previous sibling. |
| `Esc` | Cancels dragging. |

### Tips
- When adding many nodes, work between `BeginUpdate()` and `EndUpdate()`.
- During a search the tree keeps the ancestors of matches expanded; when the search box is cleared the earlier expand/collapse state returns.
- A node cannot be dropped into its own subtree; for other restrictions use `Cancel` in `NodeDragging` or set `AllowDrop = false` on the node.
- Setting `Checked` on a parent overwrites all children checked so far; in permission trees set the leaves first and then the parent.

---

## OndaWizard
A step-by-step wizard: a numbered step indicator at the top (check mark when done, highlighted when active, dimmed when ahead), the panel of the step in the middle and Back / Next / Finish buttons at the bottom. Pressing "Next" validates the current step.

### Quick start
```csharp
using Onda;

var sihirbaz = new OndaWizard { ShowCancel = true, FinishText = "Kaydı oluştur", Dock = DockStyle.Fill };

var kimlik = new OndaWizardStep("Kimlik", "Carinin resmî bilgileri");
var unvan = new OndaTextBox { Label = "Ünvan", Required = true, Location = new Point(0, 4), Width = 400 };
var vkn   = new OndaTextBox { Label = "Vergi kimlik no", Kind = OndaInputKind.Vkn, Required = true, Location = new Point(0, 80), Width = 400 };
kimlik.Controls.AddRange(new Control[] { unvan, vkn });
kimlik.Validate = () => { bool a = unvan.ValidateInput(), b = vkn.ValidateInput(); return a && b; };

var ozet = new OndaWizardStep("Özet", "Bilgileri gözden geçirin");
sihirbaz.Steps.Add(kimlik);
sihirbaz.Steps.Add(new OndaWizardStep("İletişim", "Telefon, e-posta ve adres"));
sihirbaz.Steps.Add(ozet);

sihirbaz.StepChanged += (_, e) => { if (e.NewIndex == 2) OzetiDoldur(); };
sihirbaz.Finished  += (_, _) => { OndaToast.Success("Cari kaydı oluşturuldu."); sihirbaz.CurrentIndex = 0; };
sihirbaz.Cancelled += (_, _) => OndaToast.Warning("Kayıt iptal edildi.");
```

### Main properties
`OndaWizard`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Steps` | `OndaWizardStepCollection` | empty | The steps; an added step is placed inside the wizard. |
| `CurrentIndex` | `int` | `0` | The active step. Setting it jumps **without validation**; use `Next()` to move forward. |
| `CurrentStep` | `OndaWizardStep?` | — | Active step. |
| `IsLast` | `bool` | — | Whether it is on the last step. |
| `FinishText` | `string` | "Finish" | Text of the button on the last step. |
| `ShowCancel` | `bool` | `false` | Cancel button at the bottom left. |
| `StepAnnouncementFormat` | `string` | "Step {0} / {1}: {2}" | Step text read by the screen reader. |
| `Next()` | `bool` | — | Validates the active step and moves forward if it passes. |
| `Back()` | `bool` | — | Goes back one step (no validation). |
| `Finish()` | `bool` | — | On the last step only: validates and raises `Finished`. |

`OndaWizardStep` (an `OndaPanel`; controls are added to it):

| Member | Type | Description |
|---|---|---|
| `Title` | `string` | Name shown in the step indicator and the content heading. |
| `Description` | `string` | Short description below the heading. |
| `Validate` | `Func<bool>?` | If it returns `false` the wizard does not move forward; this function shows the error message itself. |
| `StepValidating` | event (`CancelEventHandler`) | `e.Cancel = true` prevents moving forward. |
| `ValidateStep()` | `bool` | Runs the validation. |

### Events
| Event | When |
|---|---|
| `StepChanged` | When the step changes (`OldIndex`, `NewIndex`). |
| `Finished` | When Finish is pressed on the last step and validation passes. |
| `Cancelled` | When Cancel is pressed (if `ShowCancel` is on). |

### Tips
- You lay out the controls of a step in its `Resize` event; the step panel fills the area between the indicator and the buttons by itself.
- Clicking a completed step in the indicator returns to it; a later step cannot be clicked.
- If you reset the form after `Finished`, clear the fields and set `CurrentIndex = 0`.
- When validating, keep the results of `OndaTextBox.ValidateInput()` in separate variables so that both fields run (`&&` short-circuits and the second field's error is not shown).

---

## OndaSplitContainer
A container with two panes, a splitter and a collapse button (left|right or top/bottom). The splitter moves by mouse, keyboard or code, and its position can be saved automatically.

### Quick start
```csharp
using Onda;

var bolme = new OndaSplitContainer
{
    Dock = DockStyle.Fill,
    Orientation = Orientation.Vertical,      // left | right
    DefaultSplitterDistance = 280,
    Panel1MinSize = 200,
    Panel2MinSize = 360,
    FixedPanel = OndaFixedPanel.Panel1,      // the left pane stays fixed when the window grows
    AutoSaveKey = "cari-liste-bolme",        // the position and collapse state are saved
};

bolme.Panel1.Controls.Add(new OndaTreeView { Dock = DockStyle.Fill });
bolme.Panel2.Controls.Add(new OndaGrid { Dock = DockStyle.Fill });
bolme.SplitterMoved += (_, _) => Debug.WriteLine(bolme.SplitterDistance);
Controls.Add(bolme);
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Panel1` / `Panel2` | `OndaPanel` | — | Left (top) and right (bottom) pane; add child controls to these. |
| `Orientation` | `Orientation` | `Vertical` | `Vertical`: left\|right, `Horizontal`: top/bottom. |
| `SplitterDistance` | `int` | `200` | Splitter position (logical pixels). |
| `DefaultSplitterDistance` | `int?` | `null` | Initial position, and the one a double click returns to; the middle if empty. |
| `Panel1MinSize` / `Panel2MinSize` | `int` | `120` | Smallest size of the panes (logical). |
| `FixedPanel` | `OndaFixedPanel` | `None` | The pane that stays fixed when the window size changes (`None`, `Panel1`, `Panel2`). |
| `Panel1Collapsed` / `Panel2Collapsed` | `bool` | `false` | Collapses / expands the pane (animated). |
| `ShowCollapseButton` | `bool` | `true` | The collapse arrow in the middle of the splitter. |
| `AutoSaveKey` | `string?` | `null` | If set, the position and collapse state are saved and restored at startup. |
| `LayoutFilePath` | `string?` (static) | `null` | The file they are saved in; `%LOCALAPPDATA%\Onda\layout.txt` if empty. |
| `ResetSplitter()` | `void` | — | Returns the splitter to the default position (the middle if none). |
| `SplitterText`, `CollapseText`, `ExpandText` | `string` | `OndaStrings` | Screen reader names. |

### Events
| Event | When |
|---|---|
| `SplitterMoved` | When the splitter is moved by dragging, keyboard or code. |
| `CollapsedChanged` | When a pane is collapsed or expanded. |

### Keyboard
While the splitter has the focus:

| Key | Action |
|---|---|
| `←` / `→` (vertical), `↑` / `↓` (horizontal) | Moves the splitter by 10 px (50 px with `Shift`). |
| `Home` / `End` | Moves the splitter to the start / end (up to the minimum sizes). |
| `Enter` | Collapses / expands the pane. |

Double-clicking the splitter returns it to `DefaultSplitterDistance` (or the middle).

### Tips
- If a window has several splitters, give each a different `AutoSaveKey`.
- For multi-user/portable installations change where it is saved with `OndaSplitContainer.LayoutFilePath`; do this before the first splitter is created.
- Children with `Dock = Fill` scale correctly when a pane narrows; a collapsed pane is hidden (`Visible = false`).
- `SplitterDistance` is in logical pixels and scales with the DPI. The minimum sizes use the same unit.

---

## OndaAccordion
Expandable sections: each section is a card, and clicking its header opens the content with a height animation. Used to group long forms. Sections can be reordered by dragging their headers.

![Accordion and timeline](../images/accordion-acik.png)

### Quick start
```csharp
using Onda;

var akordeon = new OndaAccordion { Dock = DockStyle.Fill, SingleExpand = false };

akordeon.Sections.Add(new OndaAccordionSection("Genel bilgiler", GenelForm(), expanded: true)
{
    Subtitle = "Unvan, vergi bilgileri ve kategori",
    Icon = "",
});
akordeon.Sections.Add(new OndaAccordionSection("Banka bilgileri", BankaForm())
{
    Subtitle = "Ödeme yapılacak hesaplar",
    Icon = "",
    Badge = "2 hesap",
    ContentHeight = 150,           // logical pixels; if not given, the height of the content when it was added
});

akordeon.SectionExpandedChanged += (_, e) => Say($"{e.Section.Title}: {(e.Section.Expanded ? "açıldı" : "kapandı")}");
akordeon.SectionsReordered      += (_, e) => Say($"{e.Section.Title} {e.OldIndex + 1} → {e.NewIndex + 1}");
Controls.Add(akordeon);
```

### Main properties
`OndaAccordion`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Sections` | `OndaAccordionSectionCollection` | empty | The sections. |
| `SingleExpand` | `bool` | `false` | `true`: only one section stays open at a time. |
| `AllowReorder` | `bool` | `true` | Reordering by dragging the header (or with `Ctrl+Shift+↑/↓`). Sections fold while dragging and return to their state on release. |
| `FocusedIndex` | `int` | — | The section with the keyboard focus. |
| `Expand(i)` / `Collapse(i)` / `Toggle(i)` | `void` | — | Expand / collapse / toggle a section. |
| `ExpandAll()` / `CollapseAll()` | `void` | — | Expand all (only the first if `SingleExpand` is on) / collapse all. |
| `MoveSection(old, new)` | `bool` | — | Moves a section; `SectionsReordered` is raised. |
| `EmptyTitle`, `EmptyText` | `string` | `OndaStrings` | Empty-state text shown when there are no sections. |
| `ExpandActionText`, `CollapseActionText`, `AccessibleListName` | `string` | `OndaStrings` | Screen reader texts. |

`OndaAccordionSection`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Title. |
| `Subtitle` | `string` | `""` | Dimmed description below the title. |
| `Icon` | `string` | `""` | Glyph to the left of the title. |
| `Badge` | `string` | `""` | Badge text to the right of the title. |
| `Content` | `Control?` | `null` | The content shown when expanded. |
| `ContentHeight` | `int` | `0` | Content height (logical pixels); if `0`, the height at the moment `Content` was set. |
| `Expanded` | `bool` | `false` | Setting it expands/collapses with an animation; the others close if `SingleExpand` is on. |
| `Tag` | `object?` | `null` | Free data. |

### Events
| Event | When |
|---|---|
| `SectionExpandedChanged` | When a section is expanded or collapsed. |
| `SectionsReordered` | When the order changes (dragging, keyboard or `MoveSection`). |

### Keyboard
| Key | Action |
|---|---|
| `↑` / `↓` | Previous / next header. |
| `Home` / `End` | First / last header. |
| `Boşluk` / `Enter` | Expands/collapses the section. |
| `→` / `←` | Expands / collapses the section. |
| `Ctrl+Shift+↑` / `Ctrl+Shift+↓` | Moves the focused section up / down. |
| `Esc` | Cancels dragging. |

### Tips
- The accordion sets the width of the control you give as content; the height is `ContentHeight`, or the height the control had when added. To re-arrange the content when the width changes use the `Resize` event of the content panel.
- If the content does not fit, the accordion itself scrolls vertically and an expanded section is scrolled into view.
- In long forms `SingleExpand = true` saves vertical space and keeps the user on one topic.

---

## OndaDrawer
A sliding side panel (detail drawer): it slides in from the edge of the owner form, dims what is behind, and closes on an outside click or `Esc`. It has a title, subtitle, a scrollable `Content` and a fixed button strip at the bottom. Drag the inner edge to resize. `OndaDrawer` is not a control but an `IDisposable` helper class; keep it as a field of your page and dispose it on close.

![Customer detail drawer](../images/drawer-acik.png)

### Quick start
```csharp
using Onda;

readonly OndaDrawer _detay = new()
{
    Side = OndaDrawerSide.Right,
    Width = 520,
    ShowPinButton = true,        // a "pin" button in the header
};
bool _kirli;                     // are there unsaved changes

// Attach once in the constructor
void CekmeceyiKur()
{
    _detay.Closing += (_, e) =>
    {
        if (_kirli && !OndaMessageBox.Ask(FindForm(), "Kaydedilmemiş değişiklik var. Kapatılsın mı?"))
            e.Cancel = true;
    };
    _detay.Closed += (_, _) => { _detay.Content.Controls.Clear(); _detay.ClearButtons(); };
}

void MusteriAc(Musteri m)
{
    var form = FindForm();
    if (form == null) return;

    _detay.Title = m.Unvan;
    _detay.Subtitle = $"{m.Kod}  •  {m.Sehir}";
    _detay.Content.Controls.Clear();
    _detay.Content.Controls.Add(new MusteriDetayPanel(m) { Dock = DockStyle.Top });

    _detay.ClearButtons();
    _detay.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => _detay.Close());
    _detay.AddButton("Kaydet", OndaButtonKind.Primary, (_, _) => { Kaydet(m); _kirli = false; OndaToast.Success("Kaydedildi."); });

    if (!_detay.IsOpen) _detay.Show(form);
}
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Side` | `OndaDrawerSide` | `Right` | The edge it opens from: `Right`, `Left`, `Bottom`. Cannot be changed while open. |
| `Title` / `Subtitle` | `string` | `""` | Title and the line below. |
| `Content` | `OndaPanel` | — | Add controls here; scrolls vertically if they do not fit. |
| `Width` | `int` | `480` | Width of a left/right drawer (logical pixels). |
| `Height` | `int` | `360` | Height of a bottom drawer. |
| `MinWidth` / `MaxWidth` | `int` | `320` / `960` | Width limits. |
| `MinHeight` / `MaxHeight` | `int` | `160` / `720` | Height limits (bottom drawer). |
| `Resizable` | `bool` | `true` | Resizing by dragging the inner edge (or with `Ctrl+arrow`). |
| `CloseOnOutsideClick` | `bool` | `true` | Closes when the dimmed area is clicked. |
| `CloseOnEscape` | `bool` | `true` | Closes with `Esc`. |
| `ShowCloseButton` | `bool` | `true` | Close button in the header. |
| `ShowPinButton` | `bool` | `false` | Pin/unpin button in the header. |
| `Pinned` | `bool` | `false` | `true`: no dimming; the drawer stays beside the form content, which narrows. |
| `IsOpen` | `bool` | — | Whether it is open (`true` until the closing animation ends). |
| `Show(Form owner)` | `void` | — | Slides the drawer in over the form. |
| `Close()` | `void` | — | Raises `Closing` first; closes unless cancelled. |
| `AddButton(text, kind, onClick)` | `OndaButton` | — | Adds a button to the bottom strip (left to right, the strip is right-aligned). |
| `ClearButtons()` | `void` | — | Removes the buttons from the bottom strip. |
| `CloseText`, `PinText`, `UnpinText`, `ResizeText` | `string` | `OndaStrings` | Accessible names of the buttons and the grip. |

`OndaButtonKind` values: `Primary, Secondary, Outline, Ghost, Soft, Danger, Success, Warning` (the default for `AddButton` is `Secondary`).

### Events
| Event | When |
|---|---|
| `Shown` | When the panel becomes visible. |
| `Closing` | Before closing; `e.Cancel = true` keeps it open (for an unsaved-changes warning). |
| `Closed` | After the panel is closed and removed. |
| `PinnedChanged` | When the pinned mode changes. |
| `WidthChanged` / `HeightChanged` | When the size is changed by the user or code. |

### Keyboard
| Key | Action |
|---|---|
| `Esc` | Closes the drawer (if `CloseOnEscape` is on). |
| `Tab` / `Shift+Tab` | In dimmed mode the focus cycles inside the drawer. |
| `Ctrl+←` / `Ctrl+→` | Changes the width of a left/right drawer. |
| `Ctrl+↑` / `Ctrl+↓` | Changes the height of a bottom drawer. |

### Tips
- In `Pinned` mode the main content of the form must use `Dock = Fill`; the drawer docks to the edge and narrows the rest.
- To move to another record while the drawer is open do not call `Show`; just update `Title` and `Content`. `Show` has no effect on an open drawer.
- In dimmed mode an image of the form behind is captured; on a very large form (4K, many controls) the first opening can lag by a frame.
- Dispose the drawer together with the page; it closes itself if open while the form closes, but `Dispose` also frees its timer.

---

## OndaCommandPalette
`Ctrl+K` command palette: a keyboard-driven search window that opens over the owner form and filters as you type. It brings going to pages, running actions and finding records into one box. The search ignores Turkish letter differences (`isik` finds "Işık").

![Command palette](../images/palette-acik.png)

### Quick start
```csharp
using Onda;

readonly OndaCommandPalette _palet = new();

void PaletiKur()
{
    _palet.Commands.Add(new OndaCommand("Cari hesaplar sayfasına git", () => SayfaAc("cari"), "Sayfalar", "")
    {
        Keywords = "müşteri alıcı",
        Hint = "Sayfa",
    });
    _palet.Commands.Add(new OndaCommand("Yeni fatura", () => YeniFatura(), "Eylemler", "")
    {
        Shortcut = Keys.Control | Keys.N,          // display only; does not bind the key
        Keywords = "satış belge oluştur",
    });
    _palet.Commands.Add(new OndaCommand("Koyu temaya geç", () => OndaTheme.Apply(OndaThemeMode.Dark), "Eylemler"));

    // search records as the user types
    _palet.Provider = metin => Musteriler
        .Where(m => OndaText.MatchesAll(OndaText.Words(metin), new[] { m.Unvan, m.Kod, m.Sehir }))
        .Take(8)
        .Select(m => new OndaCommand(m.Unvan, () => KartAc(m), "Kayıtlar", "") { Hint = $"{m.Kod} · {m.Sehir}" });

    _palet.Attach(this);                           // Ctrl+K; call after the form handle is created
}

// To open it from a button: _palet.Show(this);
```

### Main properties
`OndaCommandPalette`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Commands` | `List<OndaCommand>` | empty | Fixed commands. |
| `Provider` | `Func<string, IEnumerable<OndaCommand>>?` | `null` | Produces extra commands (records) for the typed text. An error in it does not break the search. |
| `MaxResults` | `int` | `50` | Maximum number of results shown. |
| `Recent` | `IReadOnlyList<OndaCommand>` | empty | Recently used (newest first, at most 5); shown at the top for an empty search. |
| `IsOpen` | `bool` | — | Whether the palette is open. |
| `Placeholder`, `EmptyText`, `RecentGroupText`, `FooterText` | `string` | `OndaStrings` | Visible texts. |
| `Attach(Form form, Keys hotkey = Ctrl+K)` | `void` | — | Binds the shortcut to the form. |
| `Detach()` | `void` | — | Removes the shortcut binding. |
| `Show(IWin32Window owner)` | `void` | — | Opens the palette yourself. |
| `Close()` | `void` | — | Closes the palette. |
| `Search(commands, text, recent, maxResults, recentGroupText)` | static | — | Filtering/sorting logic (you can use it in your own UI). |

`OndaCommand`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Name shown in the row. |
| `Group` | `string` | `""` | Group heading ("Pages", "Actions", "Records"…). Groups appear in the order of their first command. |
| `Icon` | `string` | `""` | Icon glyph. |
| `Hint` | `string` | `""` | Dimmed description on the right. |
| `Shortcut` | `Keys` | `None` | Shortcut shown on the right (display only). |
| `Keywords` | `string` | `""` | Extra words that match in a search (separated by spaces). |
| `Execute` | `Action?` | `null` | What runs when it is selected. |
| `Tag` | `object?` | `null` | Free data. |

Constructor: `new OndaCommand(text, execute, group, icon)`.

### Events
| Event | When |
|---|---|
| `Executed` | When a command is selected and run (`e.Command`); `Execute` is called after this. |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+K` | Opens the palette (if bound with `Attach`, while the form is active). |
| `↑` / `↓` | Moves through the results. |
| `PageUp` / `PageDown` | Jumps 6 rows. |
| `Enter` | Runs the selected command. |
| `Esc` | Closes the palette. |

### Tips
- Every word typed must occur in `Text`, `Group` or `Keywords`; matches at the start of `Text` come first in their group. Add synonyms to `Keywords` to make commands easier to find.
- Call `Attach` after the form handle is created (for example in `OnShown` or when the page is first shown).
- `Shortcut` is only displayed; bind the actual key yourself (for example `OndaButton.Shortcut` or `ProcessCmdKey`).
- `Provider` runs on every keystroke; limit the results (`Take`) and cache heavy queries on large sources.

---

## OndaContextMenu
A right-click / button menu like those in web applications: icon, shortcut text, heading, check mark, submenu, dangerous item, opening animation and full keyboard use. The menu is not a control; it is created in code and attached to a control or shown by hand.

![Context menu and tooltips](../images/menus-acik.png)

### Quick start
```csharp
using Onda;

// A new menu is built for every right click (and Menu key / Shift+F10)
OndaContextMenu.Attach(dosyaKarti, () =>
{
    var m = new OndaContextMenu();
    m.AddHeader("Dosya");
    m.Add("Aç", "", () => Ac(), "Enter");
    m.AddKeyed("Yeniden adlandır", "", () => Adlandir(), Keys.F2);
    m.AddKeyed("Kopyala", "", () => Kopyala(), Keys.Control | Keys.C);

    var tasi = m.AddSubMenu("Taşı", "");
    tasi.SubItems.Add(new OndaContextMenuItem("Arşiv", "", () => Tasi("Arşiv")));
    tasi.SubItems.Add(new OndaContextMenuItem("Muhasebe", "", () => Tasi("Muhasebe")));

    m.AddSeparator();
    var fav = m.Add("Sık kullanılanlara ekle", "", () => FavoriDegistir());
    fav.Checked = favorideMi;
    m.Add("Sürüm geçmişi", "", null).Enabled = false;
    m.AddSeparator();
    m.AddKeyed("Sil", "", () => Sil(), Keys.Delete).Danger = true;
    return m;
});

// To show it yourself:
// menu.Show(control, new Point(20, 20));      // client coordinates of the control
// menu.ShowBelow(control, button.Bounds);     // below a button
```

### Main properties
`OndaContextMenu`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Items` | `Collection<OndaContextMenuItem>` | empty | Menu items. |
| `Animated` | `bool` | `true` | Opening animation (fade + 4 px slide). |
| `IsOpen` | `bool` | — | Whether the menu is open. |
| `Add(text, icon, onClick, shortcut)` | `OndaContextMenuItem` | — | Adds an item; `shortcut` is only text. |
| `AddKeyed(text, icon, onClick, Keys)` | `OndaContextMenuItem` | — | Creates the shortcut text from a `Keys` value. |
| `AddSubMenu(text, icon)` | `OndaContextMenuItem` | — | An item with a submenu; add its items to `SubItems`. |
| `AddSeparator()` / `AddHeader(text)` | `OndaContextMenuItem` | — | Separator line / small dimmed heading. |
| `Show(Control owner, Point clientPoint)` | `void` | — | Opens at a point in the control's client coordinates. |
| `Show(Point screenPoint)` | `void` | — | Opens at screen coordinates. |
| `ShowBelow(Control owner, Rectangle anchor)` | `void` | — | Opens below a rectangle inside the control. |
| `Close()` | `void` | — | Closes the menu and its submenus. |
| `Attach(Control, Func<OndaContextMenu>)` | static | — | Binds opening to the right click and the Menu key / `Shift+F10`. |
| `Detach(Control)` | static | — | Removes the binding. |

`OndaContextMenuItem`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Item text. |
| `Icon` | `string` | `""` | Icon glyph. |
| `Shortcut` | `string` | `""` | Shortcut text shown on the right (for example "Ctrl+C"). |
| `Enabled` | `bool` | `true` | A disabled item cannot be selected. |
| `Checked` | `bool` | `false` | Check mark on the left. |
| `CheckOnClick` | `bool` | `false` | Toggles `Checked` when clicked. |
| `Danger` | `bool` | `false` | A dangerous action; drawn in the error colour. |
| `SubItems` | `Collection<OndaContextMenuItem>` | empty | Opens a submenu if filled. |
| `Tag` | `object?` | `null` | Free data. |
| `OndaContextMenuItem.Separator()` / `Header(text)` | static | — | Creates a separator / heading item. |

### Events
| Event | When |
|---|---|
| `OndaContextMenu.Opened` / `Closed` | When the menu opens / closes. |
| `OndaContextMenu.ItemClicked` | When an item is run (after the menu closes). |
| `OndaContextMenuItem.Click` | When that item is run. |

### Keyboard
| Key | Action |
|---|---|
| `↑` / `↓` | Moves between items. |
| `Home` / `End` | First / last item. |
| `→` | Opens the submenu. |
| `←` | Returns from the submenu to the level above. |
| `Enter` / `Boşluk` | Runs the item (opens it if it has a submenu). |
| `Esc` | Closes the submenu, then the menu. |
| Letter / digit | Jumps to the item starting with it. |
| `Tab` | Closes the menu. |
| `Menu` key / `Shift+F10` | Opens the menu in the middle of a control bound with `Attach`. |

### Tips
- `Attach` takes a factory function (`Func<OndaContextMenu>`), not a menu object, so each time you can reflect the current state for the selected record (for example `Checked`).
- It closes when the user clicks outside, or when the owner window moves, is resized or loses activation.
- A menu with only separators and headings (no selectable items) does not open.
- Drop-down buttons in the toolbar and the "…" overflow menu use this component too, with the same look and keyboard use.

---

## OndaTooltip
A modern tooltip: dark rounded balloon, small arrow, appearing after about 500 ms; with an optional title, description and shortcut badge. Only one tooltip is visible at a time; the standard `ToolTip` is not used. It is a static class.

### Quick start
```csharp
using Onda;

// Tooltip bound to a control: title + description + shortcut
OndaTooltip.Set(kaydetDugmesi, "Değişiklikleri kaydeder.", "Kaydet", "Ctrl+S");
OndaTooltip.Set(silDugmesi, "Seçili dosyayı çöp kutusuna taşır.", "Sil", "Del");
OndaTooltip.Set(paylasDugmesi, "Bağlantıyı e-postayla gönderir.");        // text only

// To remove it:
OndaTooltip.Remove(paylasDugmesi);

// Area-based tooltip in a control you draw yourself (in MouseMove):
protected override void OnMouseMove(MouseEventArgs e)
{
    base.OnMouseMove(e);
    var hucre = HucreAt(e.Location);
    if (hucre != null) OndaTooltip.Show(this, hucre.Bounds, hucre.TamMetin);
    else OndaTooltip.Hide();
}
```

### Main properties
| Member | Description |
|---|---|
| `Set(control, text, title = null, shortcut = null)` | Shows a tooltip when the control is hovered. Empty text removes it; calling again for the same control updates the text. |
| `Remove(control)` | Removes a tooltip given with `Set` (removed by itself when the control is disposed). |
| `Show(owner, area, text, title = null, delayMs = 500, shortcut = null, placement = Auto)` | Requests a tooltip for an area inside a control; repeated calls for the same area do not restart the delay. |
| `Hide()` | Hides the tooltip and cancels a pending request. |
| `OndaTooltipPlacement` | `Auto` (below, above if it does not fit) or `Right` (to the right of the area). |

### Tips
- The tooltip appears about 500 ms after the mouse enters the control; if another was visible recently the delay drops to 100 ms, so moving along a row feels fluid.
- The balloon is at most 280 px wide and long text wraps. Keep it short and about the action.
- No tooltip is shown while the form is inactive or once the mouse has left the area; clicking hides it.
- Components such as `OndaTabs`, `OndaToolbar` (`Hint`) and `OndaSideMenu` (collapsed) manage tooltips themselves; you do not need to do anything.

---

## OndaTour

An in-app product tour that introduces the screen step by step to a new user. It dims the owner form, highlights one control per step with a rounded "hole" and shows a balloon with an arrow next to it. The hole and balloon slide between steps. It is a `Component`, so keep it as a field of the form.

![Tour in progress](../images/tour-acik-run.png)

### Quick start
```csharp
using Onda;

readonly OndaTour _tur = new();

void TuruKur()
{
    _tur.Steps.Add(new OndaTourStep(null, "Müşteriler ekranına hoş geldiniz",
        "Bu kısa tur listeyi bulmanın ve dışa aktarmanın yollarını gösterir."));   // no target: balloon in the middle
    _tur.Steps.Add(new OndaTourStep(_arama, "Arama",
        "Ünvan, şehir ya da kodun bir parçasını yazın.", OndaTourPlacement.Bottom));
    _tur.Steps.Add(new OndaTourStep(_tablo, "Müşteri listesi",
        "Satıra çift tıklayarak kartı açın.", OndaTourPlacement.Top) { Padding = 4 });
    _tur.Steps.Add(new OndaTourStep(_disaAktar, "Dışa aktarma", "Görünen listeyi tek tıkla dışa aktarın."));

    _tur.Finished += (_, e) =>
    {
        if (e.Completed) OndaToast.Success("Tur tamamlandı.");
    };
}

// show only at the first start
protected override void OnShown(EventArgs e)
{
    base.OnShown(e);
    _tur.ShowOnce(this, "musteriler-turu");
}

// "Help > Restart the tour" button
void TuruTekrarla() => _tur.Start(this);
```

### Main properties
`OndaTour`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Steps` | `List<OndaTourStep>` | empty | The steps. Do not change them while the tour is running. |
| `ShowProgress` | `bool` | `true` | Dot indicator and "2 / 5" text in the balloon. |
| `AllowSkip` | `bool` | `true` | "Skip tour" link (not shown on the last step). |
| `CloseOnOverlayClick` | `bool` | `false` | Clicking the dimmed area (outside the hole and balloon) closes the tour. |
| `AllowTargetInteraction` | `bool` | `false` | The hole passes clicks to the highlighted control (for example to ask the user to press the button). |
| `DimOpacity` | `float` | `0.55` | How dark the dimming is (0 – 0.95). |
| `NextText`, `BackText`, `FinishText`, `SkipText` | `string?` | `null` | Button texts; from `OndaStrings` if empty ("Next", "Back", "Finish", "Skip tour"). |
| `IsRunning` | `bool` | — | Whether the tour is showing. |
| `CurrentIndex` | `int` | — | Index of the step being shown; `-1` if not running. |
| `Start(Form owner)` | method | | Starts the tour from the first step. Closes it first if it is running; does nothing without steps. |
| `Next()`, `Back()`, `GoTo(int)`, `Stop()` | method | | Next, previous, a given step, close. On the last step `Next()` ends the tour as "completed". |
| `ShowOnce(Form owner, string key)` | `bool` | | Starts the tour if it has not been finished for this key, and returns `true`. |
| `WasShown(string key)` | static `bool` | | Whether the tour was completed or skipped for the key. |
| `Reset(string key)` | static | | Deletes the record of the key; `ShowOnce` shows the tour again. |

`OndaTourStep`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Target` | `Control?` | `null` | The control to highlight. If `null` or not visible, the balloon appears in the middle of the form without a hole. |
| `Title`, `Text` | `string` | `""` | Title and description of the balloon. |
| `Placement` | `OndaTourPlacement` | `Auto` | `Auto`, `Top`, `Bottom`, `Left`, `Right`. If it does not fit, the opposite side is used, and then the best one. |
| `Padding` | `int` | `6` | Space around the target (logical pixels). |
| `Icon` | `string` | `""` | Segoe Fluent Icons character next to the title; no icon if empty. |
| `BeforeShow` | `Action?` | `null` | Runs just before the step is shown (for example to open the right tab). The target is measured after this. |
| `Tag` | `object?` | `null` | Free object. |

Constructor: `new OndaTourStep(target, title, text = "", placement = Auto)`.

### Events
| Event | When |
|---|---|
| `StepChanged` | When the step changes, the first included. `e.Index`, `e.PreviousIndex` (`-1` on the first), `e.Step`. |
| `Finished` | When the tour ends. `e.Completed` ("Finish" pressed on the last step), `e.Skipped` (skipped or closed), `e.OwnerClosed` (the owner form closed), `e.LastIndex`. |

### Keyboard
| Key | Action |
|---|---|
| `→` / `Enter` | Next step (ends the tour on the last one). |
| `←` | Previous step. |
| `Esc` | Closes the tour. |

Keys pressed with `Ctrl` or `Alt` do not affect the tour. With `AllowTargetInteraction`, the arrow keys and `Enter` go to a text box the user is typing in.

### Tips
- `ShowOnce` writes the key to `%LOCALAPPDATA%\Onda\tours.txt` when the tour ends by the user's decision (finish, skip, close). If the owner form closes in the middle of the tour the key is not written and the tour appears again next time.
- The target control must be visible and laid out. To highlight a control on another tab, open that tab in `BeforeShow`.
- Name the key after the version of the tour (`customers-tour-v2`); users then see the tour again when a feature is added.
- The tour is a `Component`, so dispose it when the form closes; a running tour is closed.

---

## OndaNotificationBell and OndaNotificationCenter

The notification centre has two parts: `OndaNotificationCenter` holds the notification data and events, and `OndaNotificationBell` is the bell button in the top bar. The bell shows the unread count in a badge, shakes when a notification arrives and opens the notification panel when clicked. The panel has All/Unread tabs, Today/Yesterday/This week/Earlier groups, and "mark read" and "remove" buttons on each row. For short-lived on-screen messages use [`OndaToast`](feedback.md#ondatoast); this component is a lasting list.

![Notification panel](../images/notify-acik-open.png)

### Quick start
```csharp
using Onda;

readonly OndaNotificationCenter _merkez = new() { MaxItems = 60, ShowToastOnAdd = true };
readonly OndaNotificationBell _zil = new();

void BildirimleriKur()
{
    _zil.Center = _merkez;                       // connect the bell to the centre
    ustCubuk.Controls.Add(_zil);

    _merkez.Add(new OndaNotification("Yeni sipariş: SS-2026-001224",
        "Anadolu Metal Sanayi 48 kalem sipariş verdi.", OndaMessageKind.Info)
    {
        Sender = "Ayşe Kaya",
        ActionText = "Siparişi aç",
    });
    _merkez.Add(new OndaNotification("Ödeme gecikti",
        "FTR-2026-004102 faturasının vadesi 6 gün geçti.", OndaMessageKind.Error, DateTime.Now.AddHours(-3)));

    _merkez.ItemClick += (_, e) => KayitAc(e.Notification.Tag);
    _merkez.ActionClick += (_, e) => SiparisiAc(e.Notification.Tag);
}
```

### Main properties
`OndaNotificationCenter`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Items` | `OndaNotificationCollection` | empty | The notifications (the panel sorts them by time). |
| `MaxItems` | `int` | `100` | Maximum number kept in the list (1 – 10,000). Beyond it the oldest ones are dropped. |
| `ShowToastOnAdd` | `bool` | `false` | A new notification is also shown as a toast in the corner. |
| `Now` | `DateTime` | system clock | "Now" for grouping and relative times; can be fixed for demos and tests. |
| `UnreadCount` | `int` | — | Unread count. |
| `Add(n)`, `Remove(n)`, `Clear()` | method | | Adds, removes (returns `bool`), clears all. |
| `MarkRead(n, read = true)`, `MarkAllRead()` | method | | Marks as read or unread; `MarkAllRead` raises a single `Changed` event. |

`OndaNotification`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Bold title line. |
| `Text` | `string` | `""` | Detail; at most 2 lines in the panel. |
| `Kind` | `OndaMessageKind` | `Info` | Kind: sets the icon colour and the default icon. |
| `Time` | `DateTime` | creation time | Used for grouping and relative time. |
| `IsRead` | `bool` | `false` | An unread notification stands out with a bold title, a dot and the bell badge. |
| `Sender` | `string` | `""` | If set, a small avatar and the name appear in the row. |
| `Icon` | `string` | `""` | Segoe Fluent icon glyph; from the kind if empty. |
| `ActionText` | `string` | `""` | If set, an action button with this text appears below the row (for example "Approve"). |
| `Id` | `string` | new Guid | Notification id. |
| `Tag` | `object?` | `null` | An object your application associates with it. |

Constructor: `new OndaNotification(title, text = "", kind = Info, time = null)`.

`OndaNotificationBell`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Center` | `OndaNotificationCenter?` | `null` | The connected centre, which feeds the badge and panel. Several bells can share one centre. |
| `PanelSize` | `Size` | `380, 480` | Panel size (logical pixels; shrinks if it does not fit the screen). |
| `CloseOnItemClick` | `bool` | `true` | Clicking a notification closes the panel. The action button does not. |
| `IsOpen` | `bool` | — | Whether the panel is open. |
| `BadgeText` | `string` | — | Badge text: empty for 0, the number for 1–9, `9+` from 10. |
| `ShowPanel()`, `HidePanel()`, `TogglePanel()` | method | | Opens, closes, toggles the panel. Does not open without a connected centre. |

### Events
| Event | When |
|---|---|
| `OndaNotificationCenter.Added` | When a notification is added (the bell shakes on this event). |
| `OndaNotificationCenter.Changed` | When the list, or the content/read state of a notification, changes. |
| `OndaNotificationCenter.ItemClick` | When the user clicks a notification or presses `Enter`; it has already been marked as read. |
| `OndaNotificationCenter.ActionClick` | When the user presses the action button; the notification has been marked as read. |
| `OndaNotificationBell.PanelOpened`, `PanelClosed` | When the panel opens and closes. |

### Keyboard
While the bell has the focus:

| Key | Action |
|---|---|
| `Enter` / `Boşluk` / `↓` | Opens the panel and selects the first notification. |
| `Esc` | Closes the panel. |

While the panel is open:

| Key | Action |
|---|---|
| `↑` / `↓`, `PageUp` / `PageDown`, `Home` / `End` | Moves between notifications. |
| `→` / `←` | Switches between the "Unread" and "All" tabs. |
| `Enter` | Clicks the selected notification (`ItemClick`). |
| `Boşluk` | Marks the selected one as read/unread. |
| `Delete` | Removes the selected one. |
| `Esc` | Closes the panel. |

### Tips
- Keep notifications in one `OndaNotificationCenter` shared by the application; connecting the bells on different pages to the same centre is enough.
- In `ItemClick` go to the relevant screen with the record you put in `Tag`; the notification already counts as read.
- For sources that produce many notifications limit the list with `MaxItems`; `ShowToastOnAdd` can crowd the screen.
- The panel texts (`NotifTitle`, `NotifMarkAllRead`, `NotifEmptyTitle` and so on) are in `OndaStrings`. A screen reader reads the bell with its unread count.

---

## OndaTrail

Takes an interrupted user back to the last thing they changed: the right window, the right record, the right field. For the user who answers the phone, looks at another customer's card and then wonders "where was I?".

![OndaTrail](../images/trail-acik.png)

### Quick start

```csharp
// Once at startup
OndaTrail.Enable();

// Introduce the record types: name, a key that never changes, the name shown in the list, a function that opens the record
OndaTrail.Register("Ürün", (Urun u) => u.Kod, title: u => u.Ad, open: kod => UrunForm.Ac(kod));
```

`Enable` is enough on its own: it returns to fields in open windows. With `Register` the list reads "Product Box 40x30 · Price", the same row is found even if the data is reloaded, and a closed window is opened again with `open`. You can use `ShowDialog` in `open`; the field gets the focus once the window is visible.

`OndaEditForm<T>` reports which record it shows by itself. In your own form you say so:

```csharp
OndaTrail.SetRecord(this, urun);        // the form shows this product; call again when the record changes
OndaTrail.SetRecord(ayarlar, "Ayarlar"); // a name for a section without a record
OndaTrail.Ignore(txtArama);             // do not remember changes in this box
```

### What is remembered
- Changes the user makes **by hand** in Onda inputs and grid cells. Values loaded or calculated in code do not count.
- A field appears once in the list and moves to the top when changed again.
- Password fields and boxes without a label (search, filter) are not remembered.
- The history is only in memory; it is not written to disk and is gone when the program closes.

### When going back
| Situation | What happens |
|---|---|
| The window is open | It comes forward, restored if minimised. |
| `OndaShell` page | The page opens with the same parameter and its loading is awaited. |
| The field is on a closed tab or section | `OndaTabs` and `OndaAccordion` open by themselves. |
| You have your own page switching | The `RevealRequested` event is raised; show the page that contains `e.Control`. |
| The window was closed | `open` from `Register` is called. Without it the place is not listed. |
| The row is hidden by a filter | The filter is left alone; a notification with a "Clear filters" button appears. |
| The record was deleted or cannot be opened | A notification appears and the place leaves the list. |
| A modal window is in front | The places behind it look dimmed and cannot be selected. |
| Changes in an `OndaEditForm` were discarded | The place stays without its values. Places in a new record that was never saved are dropped. |

### Main properties
| Member | Default | Description |
|---|---|---|
| `Enable()`, `Disable()`, `IsEnabled` | off | Tracking and the shortcut. `Disable` also clears the history. |
| `Register<T, TKey>(ad, anahtar, title, open)` | — | Introduces a record type. |
| `SetRecord(kontrol, kayıt)`, `Ignore(kontrol)` | — | The record of a form; a control (and its contents) not to track. |
| `Shortcut` | `Ctrl+Shift+Backspace` | With a shortcut that has no modifier key (`F6`) the list does not open; each press goes back one step. |
| `GoBack()`, `ShowList()` | — | The same actions for a menu or button. |
| `ShowValues` | `true` | Old and new value in the list. |
| `Capacity` | `20` | Maximum number of places remembered. |
| `Places`, `Clear()` | — | The places one can return to; clearing the history (when the user changes). |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+Shift+Backspace` | Goes to the last change; to the one before if the caret is already there. |
| `Ctrl+Shift` held + `Backspace` / `↓` / `↑` | Opens the list and selects a row. Goes there on release. |
| The "Stay here" row | Nothing happens on release. |
| `Enter`, `Esc` | In the list opened with `ShowList`: goes, closes. |

### Tips
- `Esc` is not used while `Ctrl+Shift` is held: Windows opens Task Manager with those keys. To cancel, use the "Stay here" row or any other key.
- `Enable`, `Register` and the history belong to the UI thread. If you open windows on a second thread, call them there too.
- Cells of server-mode grids are not tracked.
- The texts are in `OndaStrings` (`TrailTitle`, `TrailStay`…). A screen reader reads the selected row.

## OndaFind

The browser's `Ctrl+F` for a desktop window. Instead of going through eight tabs of a customer card asking "where was the due date?", press `Ctrl+F`, type `due`, press `Enter`.

![OndaFind](../images/find-acik.png)

### Quick start

```csharp
// Once at startup
OndaFind.Enable();

// From a button or menu
OndaFind.Show(this);
OndaFind.Show(this, "vade");
```

Fields and cells light up as you type, and the headers of closed tabs and sections show how many results they hold. The tab does not change while typing: `Enter` opens it.

### Where it searches
- Field labels and values; check box, button, label and badge texts; `OndaSegmented` options, `OndaTagBox` tags and card titles.
- Grid headers and cells. A cell is searched in the form shown on screen (`1.250,00`).
- `OndaTabs` tabs and `OndaAccordion` sections, even when closed.
- It ignores case and Turkish letter differences: `isik` finds "IŞIK". Several words are searched together in the name and the value of a field: `due 45` finds the 45 in the Due field and the 45s in the Due column.

### Where it does not search
| Place | Why |
|---|---|
| A field with `Visible = false` | A field hidden for lack of permission must not surface through the search. |
| A password value | Only the label of the field is found. |
| Rows removed by a filter | The visible list is searched; the filter is left alone. |
| Cells of a server-mode grid | The search must not download all the data; the headers are searched. |
| Pages of `OndaShell` that are not open | The command palette (`Ctrl+K`) is there for pages. |
| `OndaCodeEditor`, `OndaRichTextEditor`, `OndaTreeView`, `OndaListView`, `OndaMentionBox` | The code editor has its own search; the others are not searched yet. |

You can leave a section out, or introduce your own page switching:

```csharp
OndaFind.Ignore(txtArama);      // do not search in this box
OndaFind.Include(pnlFinans);    // hidden but searchable: you show the page yourself
OndaFind.RevealRequested += (_, e) => SayfayiGoster(e.Control);
```

### Main properties
| Member | Default | Description |
|---|---|---|
| `Enable()`, `Disable()`, `IsEnabled` | off | The shortcut. `Show` works even when it is off. |
| `Shortcut` | `Ctrl+F` | The key that opens the search. |
| `Show(kontrol, metin)` | — | Opens in the control's window. Without text, the selected text or the last search is used. |
| `Close()` | — | Same as `Esc`. |
| `Ignore(kontrol)`, `Include(kontrol)` | — | A place not to search; a place to search even when hidden. |
| `RevealRequested` | — | The result is in a hidden section introduced with `Include`: show that section. |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+F` | Opens the search; returns to the box if open. |
| `Enter`, `↓`, `F3` | Next result; wraps around at the end. |
| `Shift+Enter`, `↑`, `Shift+F3` | Previous result. |
| `Esc` | Closes. The caret stays in the field or cell found; without a result it returns to where it was. |

### Tips
- In a grid with a filter row the first `Ctrl+F` goes to the filter and the second opens the search.
- `Enable` takes precedence over your program's own `Ctrl+F`. If that key does something else, change `Shortcut`.
- The search starts from the caret. With many results counting stops at 10,000.
- A large grid is scanned in pieces; the window does not freeze while typing.
- The texts are in `OndaStrings` (`FindPlaceholder`, `FindNone`…). For each result a screen reader reads the field name and value.

## OndaLink

Instead of saying "open order 1042, go to Finance, look at the due date", send a link. The other person's program opens the same record at the same field.

![OndaLink](../images/link-acik.png)

### Quick start

```csharp
// Once after the user signs in
OndaLink.Enable("stoktakip");

// Record types: name, a key that never changes, a function that opens the record
OndaLink.Register("Sipariş", (Siparis s) => s.No, open: no => SiparisForm.Ac(no));

// Which record your own form shows (OndaEditForm<T> reports this itself)
OndaLink.SetRecord(this, siparis);
```

The definitions are shared with `OndaTrail`; do not repeat in one what you did in the other.

### How it works
1. The user presses `Ctrl+Shift+L` in a field or grid cell. This text goes to the clipboard:
   ```
   Sipariş 1042 · Vade
   stoktakip://Siparis/1042?field=Vade
   ```
2. They send the text any way they like.
3. When the other person copies the message and returns to the program, a strip such as "Order 1042 · Due date" appears at the bottom. If the program was closed it appears at startup.
4. "Open" or `Ctrl+Shift+O` opens the record, finds the tab and highlights the field.

If the record is already open, that window comes forward. Without `open`, the record is shown in its row in an open list.

Clicking the link does not start the program; most messaging programs do not make such addresses clickable. Copying the message is enough.

### Security and privacy
- A link only shows: it does not change values or press buttons.
- It contains the record type, its key and the field name. The value of the field and the name of the record are not in it, nor is the name of a password field.
- The key comes from outside. Check permissions in `open` or in the `Opening` event.
- A field with `Visible = false` is not opened by a link.
- The clipboard is read only when the program comes forward and the content has changed; text that is not a link is dropped at once. `WatchClipboard = false` turns this off.

```csharp
OndaLink.Scope = firma.Kod;   // 1042 is a different order in another company: if it does not match, the link is not opened and the reason is given
OndaLink.Opening += (_, e) => e.Cancel = !yetki.Var(e.RecordType);
```

### Main properties
| Member | Default | Description |
|---|---|---|
| `Enable(ad)`, `Disable()`, `IsEnabled` | off | Shortcuts and clipboard watching. Call `Disable` when the user signs out. |
| `Register<T, TKey>(ad, anahtar, title, open)` | — | Introduces a record type. The key can be text, a number or a `Guid`. |
| `Scope` | `null` | The open company, branch or year. |
| `Copy()`, `Copy(kayıt, alan)` | — | Copies to the clipboard: the place of the caret or the given record. |
| `Create(kayıt, alan)` | — | Link text, for an e-mail or notification. |
| `Open(metin)`, `OpenClipboard()` | — | Opens at once. |
| `Offer(metin)` | — | Offers it in the strip without opening; for messages inside the program. |
| `Opening`, `RevealRequested` | — | Permission check; showing the field's section in your own page switching. |
| `Shortcut`, `OpenShortcut` | `Ctrl+Shift+L`, `Ctrl+Shift+O` | Copy and open keys. |
| `WatchClipboard` | `true` | Whether a link on the clipboard is offered by itself. |

### Tips
- In a program with a sign-in screen call `Enable` after signing in.
- The type in the link is the class name in code (`Siparis`). If you rename the class, old links are not recognised.
- A field is looked up first by the control's `Name`, then by its label. If the two sides use different languages, name the controls.
- While a modal window is in front the strip waits and appears once it closes.
- The strip does not take the focus and leaves after 20 seconds; the time stops while the mouse is over it or the user is in another program.
- The texts are in `OndaStrings` (`LinkOpen`, `LinkCopied`…).

---

## OndaSticky

The note "call before noon" sticks to the phone field, not to the monitor. Whoever opens the record sees it on that field.

![OndaSticky](../images/sticky-acik.png)

### Quick start

```csharp
// Once after the user signs in
OndaSticky.Enable(new OndaStickyFolder(@"\\sunucu\ortak\notlar"), () => oturum.AdSoyad);

// Record types: a name and a key that never changes
OndaSticky.Register("Cari", (Cari c) => c.Id);

// Which record your own form shows (OndaEditForm<T> reports this itself)
OndaSticky.SetRecord(this, cari);
```

The definitions are shared with `OndaTrail` and `OndaLink`; do not repeat in one what you did in the other. Grids need nothing extra: every `OndaGrid` whose rows are of a registered type shows the notes.

### How it works
- `Shift+F2` writes a note on the current field or grid cell. If there is one, it opens it.
- The corner of a field or cell with a note is folded, and a dot appears on the header of a tab that contains notes.
- The note opens next to the field on hover or when the field gets the focus. It does not take the focus and closes when typing starts.
- `Ctrl+Shift+F2` goes to the next note in the window, opening the tab if needed.
- "Done" removes the note for everyone, and "Undo" in the notification brings it back. Only the author can edit a note.
- If a duration is chosen (tomorrow, 1 week, 1 month) the note is not shown after that day.

### Where notes are kept
`OndaStickyFolder` keeps each note as a separate file in a folder. With a shared network folder all computers see the same notes. To keep them in a database write three methods:

```csharp
sealed class NotDeposu : IOndaStickyStore
{
    public IEnumerable<OndaStickyNote> Load() => db.Notlar.ToList();   // called on a background thread
    public void Save(OndaStickyNote not) => db.Yaz(not);               // overwrite if the Id is the same
    public void Remove(OndaStickyNote not) => db.Sil(not.Id);
}
```

Notes are read again at startup and when the user returns to the window (at most every 10 seconds). Call `OndaSticky.Refresh()` to show someone else's note at once.

An expired note is not deleted, only hidden; cleaning up is the job of the store.

### Security and privacy
- Everyone who can read the store can read the notes. Set the folder permissions accordingly.
- Notes are not encrypted, and a note cannot be left on a password field.
- Notes on a field with `Visible = false` or on a hidden column are not shown.
- Keep each company's notes in a separate place: when the company changes call `Enable` again with its store.

### Main properties
| Member | Default | Description |
|---|---|---|
| `Enable(yer, kullanıcı)`, `Disable()`, `IsEnabled` | off | Call `Disable` when the user signs out; the stored notes are not touched. |
| `Register<T, TKey>(ad, anahtar)` | — | Introduces a record type. The key can be text, a number or a `Guid`. |
| `SetRecord(form, kayıt)` | — | Which record the form shows; call again when the record changes. |
| `SetField(kontrol, ad)` | — | The name of the field in notes; use the same as the column's `Field` in the grid. |
| `Edit()`, `Edit(kontrol)`, `Next()` | — | The same as the shortcuts, for a menu or button. |
| `Add(kayıt, alan, metin, until)` | — | Leaves a note from code. |
| `Notes(kayıt)` | — | The notes of the record visible today. |
| `Refresh()` | — | Reads the notes again. |
| `CanRemove` | `null` | Who can remove a note; everyone if `null`. |
| `ShowOnFocus` | `true` | Whether a note opens when its field gets the focus. |
| `Shortcut`, `NextShortcut` | `Shift+F2`, `Ctrl+Shift+F2` | Keys for writing a note and going to the next one. |

### Tips
- The field is determined in this order: the `SetField` name, the data-binding member, the control's `Name`, the label. If the label in the grid and the form is the same, `SetField` is not needed.
- The note of a field you removed is not lost; it stays on the first field of the form under its old name.
- The record type in a note is the class name in code (`Cari`). If you rename the class, old notes are not recognised.
- A note cannot be left on a record not saved yet; the user is told to save first.
- A note has at most 300 characters.
- The texts are in `OndaStrings` (`StickyDone`, `StickyAdd`…).

---

## OndaStamp

The "APPROVED" stamp from paper comes to the screen: it is pressed onto the record and shows who stamped it and when. Whoever opens the record sees it.

![OndaStamp](../images/stamp-acik.png)

### Quick start

```csharp
// Once after the user signs in
OndaStamp.Enable(new OndaStampFolder(@"\\sunucu\ortak\kaseler"), () => oturum.AdSoyad);

// The stamps: name, colour and who may use them
OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success, canUse: _ => oturum.MudurMu);
OndaStamp.Define("ÖDENDİ", OndaMessageKind.Info);

// Record types: a name and a key that never changes
OndaStamp.Register("Talep", (Talep t) => t.No);

// Which record your own form shows (OndaEditForm<T> reports this itself)
OndaStamp.SetRecord(this, talep);

// The grid column that shows stamps
OndaStamp.ShowIn(grid, "Kase");
```

The `Register` and `SetRecord` definitions are shared with `OndaTrail`, `OndaLink` and `OndaSticky`; do not repeat in one what you did in another.

### How it works
- `Ctrl+Shift+D` opens the stamp menu of the record. Choose a stamp with the arrows or the `1`-`9` keys.
- The chosen stamp sticks to the mouse and is pressed where you click. With the keyboard, arrows move it, `Enter` stamps and `Esc` cancels.
- A stamp does not block the fields below it: clicks and typing go to the field. It fades when the mouse is over it or you type in a field below it.
- A stamp moves and scrolls with the form and shrinks when the form narrows. Its position is stored relative to the form.
- In a grid the newest stamp appears small, with the number of others next to it. Hover to read them all. No position is chosen when stamping the selected row.
- Only the person who stamped can remove a stamp, from the menu. Both stamping and removing can be undone with "Undo" in the notification.
- The same person cannot put the same stamp on a record twice; someone else can.

### Blocking, and changing the record

```csharp
OndaStamp.Stamping += (s, e) =>
{
    if (e.Record is Talep { Tutar: > 60000 } && e.Stamp.Name == "ONAYLANDI") e.Cancel("60.000 ₺ üstünü genel müdür onaylar.");
};
OndaStamp.Stamped += (s, e) => { if (e.Record is Talep t && e.Stamp.Name == "ONAYLANDI") db.Onayla(t.No); };
OndaStamp.Removed += (s, e) => { if (e.Record is Talep t && e.Stamp.Name == "ONAYLANDI") db.OnayiKaldir(t.No); };
```

These events are static: what you attach in a form, detach when the form closes. They are not raised when you call `Add` and `Remove` from code.

### Where stamps are kept
`OndaStampFolder` keeps each stamp as a separate file in a folder. To keep them in a database write three methods:

```csharp
sealed class KaseDeposu : IOndaStampStore
{
    public IEnumerable<OndaStampMark> Load() => db.Kaseler.ToList();   // called on a background thread
    public void Save(OndaStampMark kase) => db.Yaz(kase);              // overwrite if the Id is the same
    public void Remove(OndaStampMark kase) => db.Sil(kase.Id);
}
```

A stamp that could not be stored does not look stamped, and the user is told. Stamps are read again at startup and when the user returns to the window (at most every 10 seconds).

### A stamp is not a signature
- A stamp does not replace an electronic signature and is not legal evidence.
- Anyone who can write to the `OndaStampFolder` folder can create or delete a stamp file in someone else's name. **Keep approvals of money, contracts and the like in a database** and check permissions there too.
- `canUse` and `CanRemove` only decide what the menu on screen offers; they do not protect the store.
- A stamp does not lock the record. If it must not change after approval, disable the fields yourself.

### Main properties
| Member | Default | Description |
|---|---|---|
| `Enable(yer, kullanıcı)`, `Disable()`, `IsEnabled` | off | Call `Disable` when the user signs out; the stored stamps are not touched. |
| `Define(ad, tür, canUse)` | — | Introduces a stamp. The name has at most 24 characters; the colour comes from the kind. |
| `Register<T, TKey>(ad, anahtar)` | — | Introduces a record type. |
| `SetRecord(form, kayıt)` | — | Which record the form shows; call again when the record changes. |
| `ShowIn(grid, kolon)` | — | Shows stamps in this column. The column does not need a matching property on the record. |
| `Show()`, `Show(kontrol)` | — | The same as the shortcut, for a menu or button. |
| `Add(kayıt, ad)`, `Remove(kaşe)` | — | Stamps and removes from code; does not ask for permission. |
| `Marks(kayıt)` | — | The stamps of the record, newest first. |
| `Stamping`, `Stamped`, `Removed` | — | Before stamping, after stamping, after removing. |
| `CanRemove` | `null` | Who can remove a stamp; only its author if `null`. |
| `Refresh()` | — | Reads the stamps again. |
| `Shortcut` | `Ctrl+Shift+D` | Key for the stamp menu. |

### Tips
- If only one card on the form has a record, give that card to `SetRecord` instead of the form; the stamp then stays inside the card.
- If you rename a stamp later, old ones appear in grey under their old name.
- A record not saved yet cannot be stamped; the user is told to save first.
- For now stamps do not appear in print or in `OndaPostcard` images.
- The texts are in `OndaStrings` (`StampMenuFormat`, `StampDoneFormat`…).

---

[← Guide contents](README.md)
