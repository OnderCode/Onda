# Import, settings and rich text

This page covers three things: taking records from a CSV / Excel file, storing user preferences, and the rich text editor.

## CSV and Excel import

The shortest way is the ready-made window. The user picks or drops a file, matches the columns and sees the faulty rows:

```csharp
class Urun
{
    [Required] public string Kod { get; set; } = "";
    [Display(Name = "Ürün Adı")] public string UrunAdi { get; set; } = "";
    public decimal BirimFiyat { get; set; }
    public DateTime? SonSatinAlma { get; set; }
}

IReadOnlyList<Urun>? liste = OndaImportDialog.Show<Urun>(this);
if (liste != null) grid.DataSource = liste.ToList();   // null if cancelled
```

The window:

- The file area accepts `.csv`, `.txt`, `.tsv` and `.xlsx`. The separator (`; , tab |`) and encoding (UTF-8, UTF-8/UTF-16 with BOM, Windows-1254) are detected by themselves.
- If an Excel file has several sheets, a sheet selector appears.
- The first 50 rows are previewed; faulty rows are red and unmatched columns dimmed.
- In the list on the right a target property is chosen for each file column. Headers are matched automatically to the property name or its `[Display(Name)]` / `[DisplayName]` value (ignoring Turkish letters, spaces and punctuation: "Ürün Adı" → `UrunAdi`).
- "Import (n rows)" imports only the rows without errors.

Required fields and validation rules are added with the third parameter:

```csharp
var liste = OndaImportDialog.Show<Musteri>(this, m => m
    .Require("Unvan")
    .Validate("Tckn", OndaRules.Tckn, "TC kimlik no geçersiz")
    .Validate("Eposta", OndaRules.Email));
```

Properties marked `[Required]` are already required.

### Value conversion

| Target type | Accepted |
|---|---|
| `decimal`, `double`, `int`… | `1.234,56`, `1,234.56`, `1234.5`, `12,5 ₺`, `(5)`, `5-`; a decimal value is an error for an integer target |
| `DateTime` | `15.03.2023`, `15/03/2023`, `2023-03-15`, formats with a time, Excel date cells |
| `bool` | evet/hayır, doğru/yanlış, true/false, yes/no, 1/0 |
| `enum` | name (ignoring case and Turkish letters) or number |
| `Guid`, `TimeSpan`, `string`, Nullables | as it is |

Ambiguous values such as `1.234` are read the Turkish way by default (the dot groups thousands, so 1234). To read them the English way set `mapper.Culture = new CultureInfo("en-US")`.

### Without the window

You can use the same engine in your own screen:

```csharp
OndaTable tablo = OndaCsv.ReadFile("urunler.csv");                  // or OndaXlsxReader.Read("urunler.xlsx")
var eslestirici = new OndaImportMapper<Urun>();
OndaImportResult<Urun> sonuc = eslestirici.Map(tablo);              // matching: AutoMap(tablo.Headers)

foreach (var hata in sonuc.Errors)                                   // Row (header = 1), Column, Message
    Console.WriteLine(hata);                                         // for example: row 4, Fiyat: the value 'abc' could not be read as a number
var kayitlar = sonuc.Items;                                          // rows without errors
```

`OndaXlsxReader` uses only `System.IO.Compression` and `System.Xml` (no external package). For several sheets open the file with `Open` and use `SheetNames` and `ReadSheet(name)`. Merged cells are not expanded; for formulas the last calculated value is read. `OndaCsv.Write` / `WriteFile` writes a table back (default separator `;`, UTF-8 with BOM so that Excel opens Turkish letters correctly).

## Storing settings

`OndaSettingsStore` manages the file `%LOCALAPPDATA%\<Application>\onda-settings.json` by application name:

```csharp
var ayar = OndaSettingsStore.Default;           // name of the running application; can be changed with OndaSettingsStore.ForApp("Name")
ayar.SetInt("sayfaBoyutu", 50);
int n = ayar.GetInt("sayfaBoyutu", 25);          // 25 if missing
ayar.SetObject("filtre", new Dictionary<string, object?> { ["durum"] = "Açık", ["gun"] = 30 });
```

Writing is atomic (temporary file + replace), a damaged file is reset silently (the old content stays as `.bak`), and write errors do not bring the application down.

### Window, grid, splitter and tab

```csharp
public MainForm()
{
    InitializeComponent();
    OndaPersist.Attach(this, "main");            // position, size, maximised state
    OndaPersist.Attach(grid, "main.grid");       // column order, width, visibility, sorting
    OndaPersist.Attach(split, "main.split");     // splitter position
    OndaPersist.Attach(tabs, "main.tabs");       // selected tab
}
```

- Call `Attach` after `InitializeComponent`. The record is written when the window closes and when moving/resizing ends.
- If the stored position is no longer on any screen (a monitor was removed, the resolution dropped), the window is centred on the primary screen and its size reduced to fit (`OndaPersist.FitToScreens`).
- A grid layout is applied once the columns exist; it also works if data is bound later. "Reset to default" returns to the first layout in code.
- To use your own store pass an `OndaSettingsStore` as the third parameter of each `Attach`.

## Rich text editor

```csharp
var editor = new OndaRichTextEditor { Dock = DockStyle.Fill };
editor.ContentChanged += (_, _) => kaydetDugmesi.Enabled = true;
editor.Rtf = kayitliRtf;           // or editor.Text = "plain text"
string rtf  = editor.Rtf;          // storage with formatting
string html = editor.Html;         // read-only, simple HTML
```

Toolbar: bold, italic, underline, strikethrough, font size (±1 point), text colour (`OndaColorPicker`), bullets, left/centre/right alignment, undo, redo. Shortcuts: Ctrl+B, Ctrl+I, Ctrl+U. From code: `ToggleStyle`, `ChangeFontSize`, `SetTextColor`, `ToggleBullet`, `SetAlignment`, `Undo`, `Redo`. There are `ReadOnly` and `ToolbarVisible` properties.

**Limits of the HTML output.** `Html` (and the static `OndaRichTextEditor.RtfToHtml`) exports only: paragraphs, line breaks, bold, italic, underline, strikethrough, text colour, a font size that differs from the document default, alignment and bulleted lists. Font family, tables, images, numbered lists, indents and link targets are not exported (the link text stays). Text in the theme's text colour counts as having no colour.

**Theme note.** `RichTextBox` applies the text colour to the whole text, so when the theme changes, text coloured by hand also returns to the theme's text colour.
