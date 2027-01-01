# Developer tools

Features that came with Onda 1.6 and strengthen the foundation of your application rather than being a screen component: a **server-mode grid** that shows millions of rows without loading them into memory, a **source generator** that produces forms and columns from a class, **undo / redo** that works anywhere on a form, JSON **theme files** and a **code editor** drawn from scratch. All examples assume `using Onda;`.

- [Server-mode grid (SetDataProvider)](#server-mode-grid-setdataprovider)
- [Source generator ([OndaForm])](#source-generator-ondaform)
- [Undo and redo (OndaUndo)](#undo-and-redo-ondaundo)
- [Theme files (OndaThemeTokens)](#theme-files-ondathemetokens)
- [OndaCodeEditor](#ondacodeeditor)

---

## Server-mode grid (SetDataProvider)

`OndaGrid` normally keeps all rows in memory, which is comfortable up to a few hundred thousand. For larger tables (order history, transactions, logs) **server mode** asks for rows page by page: as you scroll, the visible page arrives in the background, and rows that have not arrived are drawn as skeletons. The filter row, header sorting and search box become a query (`OndaDataQuery`) that goes to the data source.

![Server mode](../images/server-acik.png)

### Quick start: EF Core
```csharp
using Onda;

grid.Columns.Add(new OndaGridColumn(nameof(Siparis.No), "No", 110));
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Musteri), "Müşteri", 220) { Fill = true });
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Tarih), "Tarih", 110, OndaColumnKind.Date));
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Tutar), "Tutar", 130, OndaColumnKind.Money) { ShowTotal = true });

var db = new SatisContext();
grid.SetDataProvider(new OndaQueryableDataProvider<Siparis>(db.Siparisler.AsNoTracking()), pageSize: 100);
```

`OndaQueryableDataProvider<T>` turns the query into a LINQ expression tree (`Where`, `OrderBy`, `Skip`, `Take`, and `Sum` for totals). Values are sent as parameters; EF Core produces the SQL and it runs in the database. The total row count is asked once per filter and cached.

For a list in memory use `OndaListDataProvider<T>`; for your own service (REST, stored procedure, file) implement `IOndaDataProvider<T>`:

```csharp
sealed class SiparisServisi : IOndaDataProvider<Siparis>
{
    public async Task<OndaDataPage<Siparis>> FetchAsync(OndaDataQuery query, CancellationToken ct)
    {
        // query.Skip, query.Take, query.Sorts, query.Filters, query.Search, query.TotalColumns
        var cevap = await api.SiparisleriGetirAsync(query.Skip, query.Take, query.Sorts, query.Filters, query.Search, ct);
        return new OndaDataPage<Siparis>(cevap.Satirlar, cevap.ToplamSatir, cevap.Toplamlar);
    }
}
```

### How it works
- **Page cache (`OndaPageCache<T>`):** pages that arrive are kept, the next page in the scroll direction is requested ahead, and requests for pages no longer visible are cancelled (`CancellationToken`). When the filter changes, results of the old query are ignored; a wrong page never reaches the screen.
- **Skeleton rows:** rows that have not arrived are drawn as shimmering placeholders; the grid never freezes.
- **Error row:** if the data source throws, an error row with a "Try again" button appears at the bottom of the grid. From code: `grid.RetryDataLoad()`.
- **Filter expressions:** what is typed in the filter row (`OndaFilterTerm`) becomes a query according to the column type. Text: `ege` (contains), `ist*` (starts with), `=Ankara` (equals). Number: `>1000`, `<>0`, `100..500`. Date: `03.2026`, `>=01.01.2026`, `01.01.2026..31.03.2026`. Logical: yes/no.
- **Turkish search:** in memory sources "ibrahim" finds "İbrahim". In a database the comparison is made by the database collation; `TextMode = OndaTextMode.Database` chooses this explicitly.

### Main members
| Member | Description |
|---|---|
| `grid.SetDataProvider(provider, pageSize)` | Turns server mode on. `pageSize` is the number of rows per request (100 by default). |
| `grid.ClearDataProvider()` | Returns to normal (in-memory) mode. |
| `grid.IsServerMode` | Whether it is in server mode. |
| `grid.ServerQuery` | The current query (sorting, filters, search). You can use the same query for an export or report. |
| `grid.ServerStats` | Loaded pages, pending requests, cache hits, cancellations and the duration of the last request. |
| `grid.RetryDataLoad()` | Retries a failed request. |
| `OndaQueryableDataProvider<T>.KeyColumn` | Primary key column for stable sorting (rows with the same date do not move between pages). |
| `OndaQueryableDataProvider<T>.Invalidate()` | Resets the cached row count and totals when the data changes. |

### Events
| Event | When |
|---|---|
| `DataLoading` | Just before a page is requested. |
| `DataLoaded` | A page has arrived. `e.ElapsedMs`, `e.Rows`, `e.TotalCount`. |
| `DataError` | The data source failed. `e.Error` is the exception. |

### Tips
- The `Field` of a column must match the property name in the data class; sorting and filtering use it in the expression tree. Nested paths such as `Musteri.Unvan` work too.
- Values in the totals row (`ShowTotal = true`) are calculated in the database over all filtered data, not only the visible page.
- The "Server mode (1M rows)" page of the demo shows this with 1,000,000 rows, an artificial delay and an error test. The measurements are in `tests/Onda.Benchmarks` (BenchmarkDotNet).

---

## Source generator ([OndaForm])

Put an attribute on a data class, and its record form and grid columns are generated **at compile time**. There is no reflection at run time, so it works with trimming and AOT. The generator comes inside the `Onda.WinForms` package; you do not need to install anything else.

![Source generator](../images/generator-acik.png)

### Quick start
```csharp
using Onda;

[OndaForm(Title = "Personel", Columns = 2)]
public sealed class Personel
{
    [OndaField("Ad soyad", Required = true, Group = "Kimlik")]
    [OndaColumn(Width = 150, Fill = true)]
    public string AdSoyad { get; set; } = "";

    [OndaField("T.C. kimlik no", Kind = OndaFieldKind.Tckn, Group = "Kimlik")]
    [OndaColumn(Hidden = true)]
    public string Tckn { get; set; } = "";

    [OndaField(Kind = OndaFieldKind.Choice, Group = "Görev",
        Choices = new[] { "Muhasebe", "Satış", "Bilgi İşlem" })]
    public string Departman { get; set; } = "";

    [OndaField("Brüt maaş", Group = "Ücret", Help = "Aylık, vergiler dahil")]
    [OndaColumn(Width = 120, Total = true)]
    public decimal BrutMaas { get; set; }

    public PersonelDurum Durum { get; set; }   // an enum becomes a drop-down list
}
```

The compiler produces a static class named `PersonelOndaForm`:

```csharp
PersonelOndaForm.Configure(grid);            // grid columns
PersonelOndaForm.Configure(listView);        // OndaListView columns

var yeni = new Personel();
if (PersonelOndaForm.Edit(this, yeni, isNew: true, title: "Yeni personel"))
    liste.Add(yeni);                         // Save was pressed and validation passed
```

### Smart defaults
Properties without an attribute are included in the form too; the field is chosen from the type and the name:

| Property | Generated field |
|---|---|
| `string` | Text box. E-mail if the name is `Eposta`/`Email`, phone for `Telefon`/`Cep`/`Gsm`, IBAN for `Iban`, TCKN for `Tckn`/`KimlikNo`, VKN for `Vkn`/`VergiNo`. |
| `int`, `long` | Integer |
| `decimal`, `double` | Decimal; money if the name is like `Tutar`, `Bakiye`, `Fiyat`, `Maas`, `Ucret`, `Borc` |
| `DateTime` | Date picker |
| `bool` | Switch (`OndaSwitch`) |
| `enum` | Drop-down list (give display names with `Choices`) |
| `string` (long text) | A multi-line field if the name is like `Aciklama`, `Not`, `Adres`, `Yorum`; a password for `Sifre`/`Parola`. |
| Label | Without `[OndaField("…")]` the property name is split into words: `DogumTarihi` → "Dogum tarihi". Write the label yourself for anything else: `[OndaField("Date of birth")]`. |

### Attributes
| Attribute | Main properties |
|---|---|
| `[OndaForm]` | `Title` (form title), `Columns` (number of form columns, 1–4) |
| `[OndaField]` | `Label`, `Kind` (`Text`, `Multiline`, `Password`, `Email`, `Phone`, `Iban`, `Tckn`, `Vkn`, `Integer`, `Decimal`, `Money`, `Date`, `Bool`, `Choice`), `Required`, `ReadOnly`, `Group` (section heading), `Span` (whole row), `Choices`, `Suffix` ("days", "pcs"), `Help`, `Order` |
| `[OndaColumn]` | `Header`, `Width`, `Fill`, `Total`, `Hidden`, `Format`, `Kind` (`Text`, `Number`, `Money`, `Date`, `Check`, `Badge`, `Progress`), `Order` |
| `[OndaIgnore]` | Leaves the property out of the form and grid. |

### Diagnostics
Visual Studio warns about wrong use during the build:

| Code | Meaning |
|---|---|
| ONDA001 | Unsupported property type (the field is skipped) |
| ONDA002 | A `Choice` field has no options |
| ONDA003 | The same `Order` is used twice |
| ONDA004 | The property has no `set` (shown read-only) |
| ONDA005 | `Kind` does not match the property type (for example `Email` on an `int`) |
| ONDA006 | `Columns` is outside 1–4 |
| ONDA007 | The class cannot be used (abstract, generic or a private nested class) |
| ONDA008 | `Choices` was ignored (not a choice field) |
| ONDA009 | The number of `Choices` does not match the enum members |
| ONDA010 | The project does not reference `Onda.WinForms` |
| ONDA011 | There is no editable property |

### Tips
- To see the generated code look under Solution Explorer → Dependencies → Analyzers → `Onda.Generators` in Visual Studio, or read the string `PersonelOndaForm.GeneratedSource`.
- The generated code is compatible with C# 7.3, so it works in .NET Framework 4.8 projects too.
- For now `Multiline` fields are generated as single-line text boxes.

---

## Undo and redo (OndaUndo)

With one line, Ctrl+Z / Ctrl+Y (and Ctrl+Shift+Z) work anywhere on the form. Onda inputs (text, number, date, choice, switch, tags, colour…) are tracked automatically; the restored value gets the focus and a brief highlight. Letters typed one after another are merged into a single step.

![Undo and redo](../images/undo-acik.png)

### Quick start
```csharp
using Onda;

public partial class MusteriForm : OndaForm
{
    readonly OndaUndoSession _undo;

    public MusteriForm()
    {
        InitializeComponent();
        _undo = OndaUndo.Attach(this);                       // all Onda inputs on the form
        OndaUndo.BindButtons(geriAl, yinele, _undo.Stack);   // buttons enabled/disabled, with a tooltip ("Undo: Company")
    }

    void Kaydet()
    {
        // ... save
        _undo.Stack.MarkSaved();      // IsDirty = false
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_undo.Stack.IsDirty && !OndaMessageBox.Ask(this, "Kaydedilmemiş değişiklikler var. Çıkılsın mı?"))
            e.Cancel = true;
        base.OnFormClosing(e);
    }
}
```

`OndaEditForm<T>` (and the `Edit` method of the source generator) connects undo / redo by itself. `OndaGrid` writes cell edits and row moves to the same stack. For ready-made toolbar actions there are `OndaAction.Undo` / `OndaAction.Redo`.

### Recording your own operation
Add changes made from code (deleting a row, a bulk update) to the stack with `IOndaUndoable`:

```csharp
sealed class SatirSil : IOndaUndoable
{
    readonly IList<Kalem> _liste; readonly Kalem _kalem; readonly int _sira;
    public SatirSil(IList<Kalem> liste, Kalem kalem) { _liste = liste; _kalem = kalem; _sira = liste.IndexOf(kalem); }
    public string Name => "Kalem sil";
    public void Redo() => _liste.Remove(_kalem);
    public void Undo() => _liste.Insert(_sira, _kalem);
}

_undo.Stack.Do(new SatirSil(kalemler, secili));   // applies and records

using (_undo.Stack.BeginGroup("İskonto uygula"))  // everything inside is undone in one step
{
    foreach (var k in kalemler) _undo.Stack.Do(new IskontoUygula(k, 0.10m));
}
```

### Main members
| Member | Description |
|---|---|
| `OndaUndo.Attach(root, stack?)` | Tracks the Onda inputs under `root` and returns an `OndaUndoSession`. For controls added later call `session.Rescan()`. |
| `session.Suppress()` | Changes inside the `using` block are not recorded (for example while loading a record). |
| `stack.Do(cmd)` / `Record(cmd)` | `Do` applies and records; `Record` records an operation already applied. |
| `stack.Undo()` / `Redo()` | One step back / forward. |
| `stack.CanUndo`, `CanRedo`, `UndoText`, `RedoText` | For the states and tooltips of buttons. |
| `stack.IsDirty`, `MarkSaved()` | Tracking unsaved changes. |
| `stack.History` | List of steps (name, time, whether undone). |
| `stack.Limit`, `MergeWindow` | Maximum number of steps (100 by default) and the time within which typed letters are merged (0.8 s by default). |
| `stack.Changed` | When the stack changes. |

---

## Theme files (OndaThemeTokens)

All values of a theme (light and dark palettes, accent colour, corner radius, font, density) are collected in one object, `OndaThemeTokens`, and saved as JSON. You can design your corporate theme once and distribute it to all your applications as a file.

![Theme editor](../images/themeedit-acik.png)

### Quick start
```csharp
using Onda;

// when the application starts
OndaTheme.LoadFile(Path.Combine(AppContext.BaseDirectory, "kurumsal.onda-theme.json"));   // false if the file is missing

// writing the current theme to a file
OndaTheme.SaveFile(@"C:\Temalar\kurumsal.onda-theme.json");

// from code
OndaThemeTokens t = OndaTheme.Export();
t.Radius = 10;
t.Density = OndaDensity.Compact;
t.Light.Primary = Color.FromArgb(14, 116, 144).ToArgb();   // palette colours are ARGB integers
OndaTheme.Apply(t);

string json = t.ToJson();
if (OndaThemeTokens.TryFromJson(json, out var okunan)) OndaTheme.Apply(okunan);
```

### Density
`OndaDensity.Compact`, `Normal` and `Comfortable` scale row heights and inner spacing together. `Compact` suits screens with much data (accounting, warehouse), `Comfortable` touch and presentation screens.

### Contrast check
The theme editor and `OndaThemeTokens` calculate the WCAG contrast ratio: pairs below 4.5:1 for white text on the accent colour, text on the background and dimmed text are shown as warnings. In the dark theme the accent colour is lightened only as far as white text keeps 4.5:1.

### Theme editor
The "Theme editor" page of the demo is a theme design tool: ready-made themes, colour pickers, corner and density settings, a live preview (grid, form, buttons, notifications), contrast warnings, copying the JSON to the clipboard and saving it to a file. The file works directly with `OndaTheme.LoadFile`.

---

## OndaCodeEditor

A code editor drawn from scratch for SQL queries, JSON settings, report templates and rule expressions. It needs no external component (Scintilla, Monaco, WebView) and follows the theme.

![OndaCodeEditor](../images/code-acik.png)

### Quick start
```csharp
using Onda;

var sql = new OndaCodeEditor
{
    Language = OndaCodeLanguage.Sql,
    Text = "SELECT Unvan, Bakiye\nFROM Cari\nWHERE Bakiye > 0\nORDER BY Bakiye DESC;",
    Dock = DockStyle.Fill,
};

// completion: table and column names
sql.CompletionProvider = ctx =>
    tablolar.Select(t => new OndaCompletionItem(t.Ad, OndaCompletionKind.Table, $"{t.KolonSayisi} kolon"))
        .Concat(new[] { new OndaCompletionItem("SUM", OndaCompletionKind.Function) { InsertText = "SUM(" } });

// error marks (line, column, length, message)
sql.SetMarkers(new[] { new OndaCodeMarker(3, 7, 6, "Bilinmeyen kolon: Bakiye", OndaMarkerSeverity.Error) });
```

### Features
- **Colouring:** `Sql`, `Json`, `CSharp`, `Xml`, `PlainText`.
- **Editing:** line numbers, auto-indent, bracket/quote pairing (`AutoClosePairs`), tab width (`TabSize`, `InsertSpaces`), commenting lines with Ctrl+/, moving lines with Alt+↑/↓, duplicating lines with Ctrl+D, undo/redo.
- **Find and replace:** Ctrl+F / Ctrl+H, matching that ignores Turkish letter differences ("ı"/"I", "i"/"İ"), match count. Ctrl+G goes to a line.
- **Completion:** Ctrl+Space or while typing (`AutoComplete`); `OndaCompletionContext` gives the word at the caret, the line and the language.
- **Marks:** wavy underline for errors, warnings and information, with a tooltip on hover.
- **IME** (Japanese, Chinese input) and screen reader support.

### Main members
| Member | Description |
|---|---|
| `Language` | Colouring language. |
| `Text`, `SelectionStart`, `SelectionLength`, `Select(start, length)` | Text and selection. |
| `ReadOnly`, `ShowLineNumbers` | Look. |
| `Find`, `FindCount`, `Replace`, `ReplaceAll`, `GoToLine` | Searching and moving from code. |
| `ShowFind(replace)`, `ShowGoTo()`, `ShowCompletion()` | Opens the ready-made panels. |
| `CaretMoved` | When the caret moves (for "Line 12, Column 4" in a status bar). |

### Tips
- There is no word wrap; long lines scroll horizontally.
- In large files (tens of thousands of lines) only the visible lines are coloured.

[← Guide contents](README.md)
