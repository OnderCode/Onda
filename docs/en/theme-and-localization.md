# Theme, localization, high DPI and accessibility

This page collects the topics common to all components: light/dark theme and accent colour (`OndaTheme`), the language of all texts on screen (`OndaStrings`), high DPI and multiple monitors, accessibility, notes on .NET Framework 4.8 and deriving your own control from `OndaControl`. All examples assume `using Onda;`.

- [OndaTheme](#ondatheme)
- [OndaStrings](#ondastrings)
- [High DPI](#high-dpi)
- [Accessibility](#accessibility)
- [Notes on .NET Framework 4.8](#notes-on-net-framework-48)
- [Writing your own control](#writing-your-own-control)

---

## OndaTheme

Onda's theme engine. All components take their colours, corner radius and fonts from here. When you change the theme, every open window and control switches at once; there is no need to restart or recreate controls.

![Light theme](../images/look-acik.png)

### Quick start
```csharp
// At startup, before the first window
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));   // dark theme, purple accent
OndaTheme.Radius = 12;                                               // rounder corners

// Later: change only the mode, the accent colour stays
OndaTheme.Apply(OndaThemeMode.Light);

// Switch between light and dark
OndaTheme.Toggle();

// Current state
bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
Color accent = OndaTheme.Accent;
```

### Main properties and methods
| Member | Type | Default | Description |
|---|---|---|---|
| `Apply(mode, accent = null)` | method | | Applies the mode and (if given) the accent colour, rebuilds the palette and raises `Changed`. Without `accent` the current accent colour stays. |
| `Toggle()` | method | | Light ↔ dark (the accent colour stays). |
| `Mode` | `OndaThemeMode` | `Light` | `Light` or `Dark`. Read-only; changed with `Apply`. |
| `Accent` | `Color` | `37, 99, 235` (blue) | Accent colour. Read-only; changed with `Apply`. |
| `Colors` | `OndaPalette` | light palette | The current colour palette (below). Read-only. |
| `Radius` | `int` | `8` | Corner radius in logical pixels (clipped to 0–20). Changing it raises `Changed`. |
| `Animations` | `bool` | `true` | Turns transitions on/off; see [Motion](feedback.md#motion-and-animations). Does not raise `Changed`. |
| `Font`, `FontSemibold`, `FontSmall`, `FontSemiboldSmall`, `FontSemiboldLarge`, `FontTitle`, `FontHeader`, `FontValue`, `FontMono` | `Font` | Segoe UI / Consolas | Shared fonts (body 9.75 pt). |
| `IconFamily`, `IconFont`, `IconFontSmall`, `IconFontLarge` | | | "Segoe Fluent Icons" on Windows 11, "Segoe MDL2 Assets" on Windows 10; whichever is installed is chosen. |

### Events
| Event | When |
|---|---|
| `OndaTheme.Changed` | When the theme, accent colour or corner radius changes through `Apply`, `Toggle` or `Radius`. `sender` is `null`. |

### Colour palette (OndaTheme.Colors)
`OndaPalette` has 13 colours. When drawing your own components read the colours from here each time.

| Colour | Light theme | Dark theme | Use |
|---|---|---|---|
| `Background` | `#F3F5F9` | `#0F1115` | Page background |
| `Surface` | `#FFFFFF` | `#181B21` | Card, panel, input surface |
| `SurfaceAlt` | `#F0F2F6` | `#21252D` | Secondary surface, track |
| `Border` | `#DCE1E8` | `#2D323C` | Border, separator |
| `BorderStrong` | `#B4BCC8` | `#4A5160` | Stronger border |
| `Text` | `#111827` | `#E8EAED` | Main text |
| `TextMuted` | `#6B7280` | `#9AA1AC` | Secondary text |
| `Primary` | accent colour | accent colour, 10% lighter | Primary action, selected item |
| `OnPrimary` | white | white | Text on `Primary` |
| `Success` | `#16A34A` | `#22C55E` | Success, active |
| `Warning` | `#D97706` | `#F59E0B` | Warning, waiting |
| `Danger` | `#DC2626` | `#EF4444` | Error, deletion |
| `Info` | `#2563EB` | `#3B82F6` | Information |

For colour helpers there is the `ColorX` class: `Blend(a, b, t)`, `Shade(c, t)` (positive lightens, negative darkens), `Alpha(c, alpha)`, `HueShift(c, degrees)`, `FromHsl(...)` and `Readable(c)`, which lightens a colour a little in the dark theme.

![Dark theme](../images/look-koyu.png)

### Saving and restoring the theme
```csharp
// When closing
Settings.Default.Dark = OndaTheme.Mode == OndaThemeMode.Dark;
Settings.Default.Accent = OndaTheme.Accent;
Settings.Default.Save();

// When opening (before the first window)
OndaTheme.Apply(Settings.Default.Dark ? OndaThemeMode.Dark : OndaThemeMode.Light, Settings.Default.Accent);
```

### Updating your own screen when the theme changes
Onda controls and `OndaForm` follow the theme by themselves. To adapt standard WinForms controls (or your own drawing), attach to the `Changed` event and detach when you are done:

```csharp
public partial class ReportForm : OndaForm
{
    public ReportForm()
    {
        InitializeComponent();
        OndaTheme.Changed += OnThemeChanged;
        OnThemeChanged(null, EventArgs.Empty);
    }

    void OnThemeChanged(object? sender, EventArgs e)
    {
        legacyLabel.ForeColor = OndaTheme.Colors.TextMuted;
        legacyPanel.BackColor = OndaTheme.Colors.Surface;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        OndaTheme.Changed -= OnThemeChanged;   // static event: if you do not detach, the form stays in memory
        base.OnFormClosed(e);
    }
}
```

### Tips
- `OndaTheme.Colors` becomes a new object at each `Apply`. Do not keep a colour in a field; read `OndaTheme.Colors.X` (or `C.X` inside an `OndaControl`) while drawing.
- If you call `Apply` before showing the first window there is no theme flicker at startup.
- In the dark theme `Primary` is the accent colour lightened by 10%; try your accent colour in both themes.
- The corner radius is set in one place with `Radius`: 3 looks good for sharp, 8 for normal and 14 for round.

---

## OndaStrings

All texts the components show (button names, message titles, validation messages, month and day names, grid footers…) are in one class. The default language is chosen on first access from `CultureInfo.CurrentUICulture`: Turkish if the two-letter code is `tr`, English otherwise. The WinForms and Blazor components use the same texts.

### Quick start
```csharp
// Ready-made English
OndaStrings.Current = OndaStrings.English();

// Keep the Turkish texts, change a few
OndaStrings.Current = OndaStrings.Turkish().With(s =>
{
    s.Save = "Kaydet ve kapat";
    s.Delete = "Kaldır";
    s.DeleteConfirm = "Seçili kayıt kalıcı olarak silinsin mi?";
});

// Choose Turkish explicitly (regardless of culture)
OndaStrings.UseTurkish();

// Back to the start (null = chosen again from the UI culture)
OndaStrings.Current = null!;
```

### Members
| Member | Description |
|---|---|
| `OndaStrings.Current` | The set of texts used by the components. Chosen from the UI culture on first access (`tr` → Turkish, otherwise English). Setting `null` chooses again from the culture. |
| `CultureName`, `GetCulture()` | The culture used to write month and day names and numbers (`tr-TR` or `en-US`). If you translate the texts to another language, set this to that language too; when the culture of the program has the same language (e.g. `en-GB`), that one is used. |
| `OndaStrings.UseTurkish()` | Makes `Current` Turkish (regardless of culture). |
| `OndaStrings.Turkish()` | A new copy of the Turkish texts. |
| `OndaStrings.English()` | A new copy of the English texts. |
| `With(Action<OndaStrings> change)` | Copies, changes and returns the copy; the original does not change. |
| `OndaStrings.Format(format, args)` | Fills a format text with the current culture. |

The texts are plain properties (`Save`, `Cancel`, `Loading`, `Undo`, `TimelineToday`, `PivotGrandTotal`…) and can be set.

### Kinds of text
- **Plain text:** `Save = "Save"`.
- **Format text:** contains `{0}`, `{1}` placeholders and its name usually ends with `Format` (`RecordsFormat = "{0:N0} records"`, `TimelineMinutesAgoFormat = "{0} min ago"`). Keep the order and number of the placeholders.
- **Arrays:** `DayNamesShort` (7 short day names starting with Monday), `DayNames` (7 day names starting with Sunday), `MonthNames` and `MonthNamesShort` (12 month names). Their lengths must not change.

### Defining your own language
For a language that is not included, the easiest way is to start from a copy of `English()` or `Turkish()` and write the texts you translated; the rest stay in that language.

```csharp
OndaStrings.Current = OndaStrings.English().With(s =>
{
    // Buttons and titles
    s.Save = "Speichern"; s.Cancel = "Abbrechen"; s.Delete = "Löschen"; s.Close = "Schließen";
    s.Yes = "Ja"; s.No = "Nein"; s.Ok = "OK";
    s.Info = "Information"; s.Warning = "Warnung"; s.Error = "Fehler"; s.Question = "Frage";
    s.Loading = "Wird geladen";
    s.Undo = "Rückgängig";

    // Format texts: keep the placeholders
    s.RecordsFormat = "{0:N0} Datensätze";
    s.FilteredRecordsFormat = "{0:N0} / {1:N0} Datensätze";
    s.ToastOverflowFormat = "+{0} Benachrichtigungen";

    // Calendar names
    s.DayNamesShort = new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" };
    s.DayNames = new[] { "Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag" };
    s.MonthNames = new[] { "Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember" };
});
```

### Changing a single component
Some components have their own property for a text; if set it overrides the general text, otherwise `OndaStrings.Current` is used:

```csharp
OndaToast.UndoText = "Geri al";
timeline.TodayText = "Bugün";
timeline.EmptyTitle = "Bu fatura için hareket yok";
grid.LoadingText = "Müşteriler getiriliyor…";
skeleton.LoadingText = "Yükleniyor";
avatarGroup.MoreText = "{0} kişi daha";
```

### Tips
- Set `OndaStrings.Current` at the very start, before any window opens. Some texts (for example a button caption that comes with `OndaAction`) are read when the property is set; if you change the language later you may need to recreate the open screens.
- `OndaStrings` changes the language, not the culture. Set `CultureInfo.CurrentCulture` separately for number, date and currency formats.
- Date patterns (`TimelineDateFormat`, `TimelineFullDateFormat`) adapt to the language through the order of the placeholders; the English version uses "{1} {0}", for example ("November 12").
- If you see a missing text, search for its property name in `OndaStrings`; it usually starts with the name of the component (`Kanban…`, `Pivot…`, `Timeline…`).

---

## Right to left (RTL)

In languages such as Arabic, Hebrew and Persian the interface runs from right to left. Onda uses the standard WinForms `RightToLeft` property for this (`WS_EX_LAYOUTRTL` is not used): drawing and mouse hits are mirrored.

### Quick start
```csharp
// The whole form: child controls inherit the value from the parent
form.RightToLeft = RightToLeft.Yes;

// A single control
textBox.RightToLeft = RightToLeft.Yes;

// For notifications (which have no form of their own)
OndaToast.RightToLeft = RightToLeft.Yes;
```

### What is mirrored
- **Fully mirrored (layout, alignment, icon, drop-down arrow, hit testing):** OndaTextBox and the input family (OndaLookup/OndaComboBox, OndaDatePicker and its calendar, OndaNumericUpDown), OndaCheckBox, OndaRadio, OndaSwitch, OndaButton, the OndaCard title, OndaSideMenu, OndaTabs, the OndaForm title bar (the window buttons move to the left), OndaGrid (first column on the right, including scrolling and filter boxes), OndaToast, OndaMessageBox, OndaToolbar.
- **Reading direction only:** in all other Onda controls text is drawn in right-to-left reading order but the layout is not mirrored. In OndaFormLayout labels stay on the left.
- Pop-up windows (list, calendar) take the direction of their owner; a drop-down list aligns to the right edge.

### In your own control
A control derived from `OndaControl` has the helpers `IsRtl`, `Mirror(Rectangle)` and `MirrorX(int)`; `Gfx.Text` applies the ambient direction itself, and `Gfx.TextRtl`, `Gfx.FlipAlign`, `Gfx.Rtl` and `Gfx.Mirror` are for manual use. To mirror your own drawing set the `SupportsRtl` member to `true` and calculate rectangles with `RtlRect(...)`.

### Tips
- In layouts with positions set by hand (`SetBounds`) WinForms does not mirror anything; calculate the position as `parentWidth - x - width` or use `OndaFormLayout`.
- The "Right to left" page of the demo application shows a direction switch with a sample form in Arabic.

### Theme changes and threads
`OndaTheme.Changed` can be raised from any thread. Onda controls handle it on their own threads (`BeginInvoke`), so there is no drift or deadlock. If your control subscribes to this event, unsubscribe in `Dispose` and check `InvokeRequired` in the handler.

### Error reporting
Expected, harmless errors are passed over silently; real ones (for example in printing) are reported with the `OndaDiagnostics.Error` event and written as a `Trace` warning: `OndaDiagnostics.Error += (_, e) => log.Warn(e.Source, e.Exception);`

## High DPI

Onda controls scale themselves to the DPI of each monitor (Per-Monitor V2). When you drag a window from a 100% monitor to a 150% one, text, icons, lines and spacing are recalculated and nothing blurs.

### Making the application DPI aware
In .NET 8 and later one line in the project file is enough (`ApplicationConfiguration.Initialize()` in the templates applies it):

```xml
<PropertyGroup>
  <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
</PropertyGroup>
```

```csharp
[STAThread]
static void Main()
{
    ApplicationConfiguration.Initialize();     // The DPI mode comes from the project setting
    Application.Run(new MainForm());
}
```

To set it in code, before any window is created:

```csharp
Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
```

.NET Framework 4.8 needs an `app.manifest` file (Windows 10 1703 and later):

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}" />   <!-- Windows 10 / 11 -->
    </application>
  </compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
```

### Logical sizes
Size-related properties of Onda are written in **logical pixels** relative to 96 DPI, and the control scales them to its own DPI. For example `OndaAvatar.AvatarSize = 40` means a "40 pixel" avatar on every screen; at 150% it is drawn with 60 device pixels. The same goes for the corner radius (`OndaTheme.Radius`), ring thickness (`OndaProgress.Thickness`), title bar height (`OndaForm.CaptionHeight`) and similar properties. The `ButtonSize` heights (30, 36, 44) are logical too.

Standard WinForms properties such as `Size`, `Location` and `Bounds` take device pixels as always; to scale them rely on `AutoScaleMode = AutoScaleMode.Dpi` of your form and the standard WinForms scaling.

### Quick start: scaling in your own drawing
In a control derived from `OndaControl` use the `Dpi(...)` method:

```csharp
int pad = Dpi(12);                 // 12 at 96 DPI, 18 at 144 DPI
float radius = Dpi(8f);            // float overload for fractional values
float scale = DpiScale;            // 1.0 = 96 DPI, 1.5 = 144 DPI
```

### Main members (OndaControl)
| Member | Type | Description |
|---|---|---|
| `Dpi(int px)` | `int` | Scales a logical pixel to the DPI of this control (rounds to the nearest). |
| `Dpi(float px)` | `float` | For fractional values (line width, corner radius). |
| `DpiScale` | `float` | Current scale (`DeviceDpi / 96`). |
| `OnDpiScaleChanged()` | method | Called when the control moves to a monitor with a different DPI; reset DPI-dependent caches here. |

### Tips
- Do not write fixed pixels in drawing code; wrap every measure in `Dpi(...)`. If you cache measures, invalidate them in `OnDpiScaleChanged`.
- For sharp icons at high DPI use font glyphs (`OndaTheme.IconFont`) instead of bitmaps; glyphs stay vector at every size.
- `Dpi(int)` rounds; use `Dpi(float)` if you need a fractional line width.
- When the window moves to a monitor with a different DPI, `OndaForm` recalculates its title bar and layout.

---

## Accessibility

Onda controls tell the screen reader (Narrator, NVDA, JAWS) their role, name, value and state, and can be used with the keyboard. Most of the time you only need to give a meaningful name and description.

### Roles and names
| Control | Role | Name / value |
|---|---|---|
| `OndaButton` | Button | Text (or action text); the badge text is the value; "busy" state while `Busy` |
| `OndaProgress` | Progress bar | `Caption`; the value as a percentage; "busy" when indeterminate |
| `OndaSkeleton` | Animation | `LoadingText` |
| `OndaAvatar` | Graphic | "Full Name, Online" |
| `OndaAvatarGroup` | Group | All names and "+N" |
| `OndaBadge` | Static text | Visible text or number |
| `OndaEmptyState` | Static text | "Title. Description" |
| `OndaTimeline` | List, with list items | "Title, relative time, person"; the description separately |
| `OndaToast` | Alert | Title and message; an alert event is sent to the screen reader when shown |
| `OndaMessageBox` | Window (form) | Name = title, description = text |
| `OndaGrid` | Table | "busy" state while `IsLoading` |

Default names for a menu, tab strip, toolbar, tree or grid without a name of its own are in `OndaStrings` (`A11yMenu`, `A11yTabs`, `A11yToolbar`, `A11yTree`, `A11yTable`); action names (Click, Select, Open, Expand…) are in `ActionClick`, `ActionSelect`, `ActionOpen` and so on. The wizard announces "Step 2 / 4: Address" when the step changes (`StepAnnouncementFormat`).

### Giving your own name and description
The standard `AccessibleName` and `AccessibleDescription` properties always take precedence:

```csharp
var search = new OndaTextBox { Placeholder = "Ara…", AccessibleName = "Müşteri ara" };
var stars  = new OndaRating { Value = 4.5f, AccessibleName = "Anadolu Metal Sanayi puanı" };
var delete = new OndaButton { Action = OndaAction.Delete, AccessibleDescription = "Seçili müşteriyi siler" };
```

### Keyboard
| Key | Action |
|---|---|
| Tab / Shift+Tab | Moving between controls |
| Space | Clicking/checking controls such as buttons and check boxes |
| Enter / Esc | `AcceptButton` / `CancelButton`; default button / cancel in a message box |
| Arrow keys, Home, End, PageUp, PageDown | Moving inside controls such as lists, trees, tabs and timelines |

The keyboard focus is shown with a focus ring only while moving with the keyboard.

### Tips
- Always give an `AccessibleName` to icon-only buttons (close, settings); a reader cannot make sense of an icon glyph.
- Do not convey meaning by colour alone: always write text in badges and notifications.
- Animations follow the interface-effects setting of Windows; if it is off, motion is off too.
- In your own control set `AccessibleRole` and `AccessibleName`, and tell the reader about value changes with `A11yNotify(AccessibleEvents.ValueChange)`.

---

## Notes on .NET Framework 4.8

`Onda.WinForms` is built for three targets: `net48`, `net8.0-windows` and `net10.0-windows`. The same package works on all of them with the same API and behaviour.

### Quick start
```csharp
// .NET Framework 4.8, SDK-style project (Program.cs)
using System;
using System.Windows.Forms;
using Onda;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        OndaTheme.Apply(OndaThemeMode.Light);
        Application.Run(new MainForm());
    }
}
```

### Things to watch
| Topic | Note |
|---|---|
| Implicit `using`s | A `net48` project has no `ImplicitUsings`; write the `using` lines for `System`, `System.Drawing`, `System.Windows.Forms` and `Onda` yourself. |
| High DPI | An `app.manifest` is needed (example above). Before Windows 10 1703 there is no Per-Monitor V2; controls scale to the system DPI. |
| `ApplicationConfiguration` | Only for .NET 6+; on .NET Framework use `Application.EnableVisualStyles()` and the manifest. |
| Palette record | `OndaPalette` is a `record`. Reading it is no problem; copying with a `with` expression or setting `init` properties needs C# 9 and an `IsExternalInit` definition. |
| Nullable | The library is annotated for nullable; if `Nullable` is off in your `net48` project the annotations are ignored. |
| Icon font | "Segoe MDL2 Assets" on Windows 10 and "Segoe Fluent Icons" on Windows 11, chosen automatically. Rounded window corners appear only on Windows 11. |
| Accessibility | Supported in the same way; the `net48` build gives the screen reader information through the same interface. |

### Tips
- If you target several frameworks (`net48;net8.0-windows`), `OndaTheme`, `OndaStrings` and your component code stay the same; only the startup code differs (`ApplicationConfiguration` / manifest).
- On `net48` you can raise the language version with `LangVersion`, but runtime types (such as `IsExternalInit`, `Index/Range`) do not exist in .NET Framework; do not rely on them, or add polyfills.
- The demo application is built for `net10.0-windows`; the same code works on `net48` with changes only in the project file and manifest.

---

## Writing your own control

To write a control that behaves like Onda (theme, DPI, hover/animation, double-buffered drawing) derive from `OndaControl`. The base class brings the drawing settings, transparent background, hover transition, theme tracking and animation loop.

### Quick start
The control below is a bar that shows how full a store is: it uses the theme colours, scales every measure with `Dpi` and moves smoothly when the value changes.

```csharp
using Onda;

public sealed class StockLevel : OndaControl
{
    int _value;            // target (0–100)
    float _shown;          // what is drawn (animated)

    public StockLevel()
    {
        Size = new Size(Dpi(180), Dpi(24));
        AccessibleRole = AccessibleRole.ProgressBar;
        AccessibleName = "Stok seviyesi";
    }

    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Max(0, Math.Min(100, value));
            if (OndaTheme.Animations && SystemInformation.UIEffectsEnabled) Animate();   // OnAnimate is called for every frame
            else { _shown = _value; Invalidate(); }
            A11yNotify(AccessibleEvents.ValueChange);
        }
    }

    protected override bool OnAnimate()
    {
        float step = 3f;
        _shown = _shown < _value ? Math.Min(_value, _shown + step) : Math.Max(_value, _shown - step);
        return _shown != _value;       // true: called again for the next frame
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var track = new RectangleF(0, (Height - Dpi(8)) / 2f, Width, Dpi(8));
        float r = track.Height / 2f;
        Gfx.FillRound(g, C.SurfaceAlt, track, r);                     // C = OndaTheme.Colors

        if (_shown > 0)
        {
            var fill = new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * _shown / 100f), track.Height);
            var color = _shown < 20 ? C.Danger : _shown < 50 ? C.Warning : C.Success;
            Gfx.FillRound(g, ColorX.Blend(color, C.Text, 0.15f * HoverT), fill, r);   // HoverT: smooth hover 0..1
        }
    }

    protected override void OnThemeChanged()
    {
        // Reset any colour cache here; repainting is automatic.
    }

    protected override void OnDpiScaleChanged()
    {
        // Invalidate caches that depend on measures (fonts, layout) here.
    }
}
```

### Members offered by OndaControl
| Member | Description |
|---|---|
| `C` | `OndaTheme.Colors` (`protected static`). Read colours from here at every paint. |
| `Dpi(int)`, `Dpi(float)`, `DpiScale` | Scales a logical pixel; see [High DPI](#high-dpi). |
| `Animate()` | Starts the animation. A shared 60 fps timer calls `OnAnimate` for the control and repaints after each frame. |
| `OnAnimate()` | `virtual bool`. Return `true` if the animation continues, `false` when it is done; on `false` the control leaves the loop. |
| `OnThemeChanged()` | Called when the theme (or accent/radius) changes; the control repaints by itself afterwards. |
| `OnDpiScaleChanged()` | Called when the monitor DPI changes. |
| `HoverT` | Smooth hover value between 0 and 1, for colour transitions. |
| `IsHover`, `IsPressed` | Mouse over / pressed. |
| `SetHover(bool)` | Controls with inner children report the hover state here. |
| `ShowFocusRing` | `true` when focused by keyboard; draw the focus ring in this state. |
| `A11yNotify(olay, çocuk = -1)` | Notifies the screen reader of an event. |

The drawing helpers are public: `Gfx.FillRound`, `Gfx.DrawRound`, `Gfx.Round`, `Gfx.Text`, `Gfx.Measure`, `g.Smooth()` and the `ColorX` colour functions.

### Tips
- Do not store colours in fields; read them directly, as in `C.Primary`. If you do store them, update them in `OnThemeChanged`.
- Always return `false` from `OnAnimate` when the work is done; a control that keeps returning `true` keeps the timer running.
- Onda's internal `Tween` and `OndaMotion` helpers are not public; write your own transition with a simple step (as above) or by measuring time. Make motion follow `OndaTheme.Animations` and `SystemInformation.UIEffectsEnabled`.
- Do not keep animating while the control is hidden (`Visible = false`); check `Visible` and `IsHandleCreated` in `OnAnimate`.
- To show it in the designer add `[ToolboxItem(true)]`; use `[Category("Onda")]` and `[DefaultValue(...)]` on properties.

[← Guide contents](README.md)
