# Printing and preview

Onda has its own printing for tables and documents: you build a document with the fluent API of `OndaPrintDocument`, preview it on shaded A4 pages with `OndaPrintPreview`, and send it to a printer or PDF from there. No extra reporting tool is needed. It is meant for plain documents such as invoices, delivery notes and list printouts; it is not a report designer. All examples assume `using Onda;`.

Contents:

- [OndaPrintDocument](#ondaprintdocument)
- [OndaPrintTable and OndaPrintColumn](#ondaprinttable-and-ondaprintcolumn)
- [OndaPrintPreview](#ondaprintpreview)
- [Example: invoice](#example-invoice)
- [Paging rules](#paging-rules)
- Tips (at the end of the page)

---

## OndaPrintDocument

A printable document made of a title, header/footer and blocks (heading, paragraph, info box, table, image, signature lines). Blocks are placed in the order they are added; every `Add...` method returns the document, so calls can be chained. Measures are in millimetres and the page is A4.

![Document produced from a grid](../images/print-acik.png)

### Quick start
```csharp
using Onda;

var tablo = new OndaPrintTable()
    .AddColumn("Kod", 1)
    .AddColumn("Açıklama", 4)
    .AddColumn("Miktar", 1, HorizontalAlignment.Right, "N0")
    .AddColumn("Tutar", 1.5f, HorizontalAlignment.Right, "N2")
    .AddRow("STK-1000", "Çimento 50 kg torba", 120, 22740m)
    .AddRow("STK-1007", "İnşaat demiri Ø12 (12 m)", 18, 22320m);
tablo.TotalsRow = new object?[] { "", "Genel toplam", "", 45060m };

var belge = new OndaPrintDocument
{
    Title = "Teslim fişi",
    Subtitle = "TF-2026-000412",
    HeaderText = "Örnek Ticaret A.Ş.",
    FooterText = "Bu belge bilgilendirme amaçlıdır.",
    ShowPrintDate = true,
}
.AddKeyValues(("Müşteri", "Ege Yapı Ltd. Şti."), ("Tarih", "01.12.2026"))
.AddHeading("Kalemler")
.AddTable(tablo)
.AddSignatureLines("Teslim eden", "Teslim alan");

belge.Preview(this);   // or OndaPrintPreview.Show(this, document);
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Document title. Written large on the first page and as a small header on the following ones. The preview title and the PDF file name come from it too ("Untitled document" if empty). |
| `Subtitle` | `string` | `""` | Description line below the title. |
| `HeaderText` | `string` | `""` | Text at the top right of every page (for example the company name). |
| `FooterText` | `string` | `""` | Text at the bottom left of every page. |
| `Landscape` | `bool` | `false` | Landscape A4 (297 × 210 mm). |
| `Margins` | `Padding` | `15, 20, 15, 20` | Margins in millimetres (left, top, right, bottom). The header and footer are written in these margins. |
| `ShowPageNumbers` | `bool` | `true` | "Page 3 / 7" in the footer. |
| `ShowPrintDate` | `bool` | `false` | Print date and time in the footer. |
| `PrintedAt` | `DateTime?` | `null` | Print date; if empty, the time of paging is used. |

### Blocks and methods
| Method | Description |
|---|---|
| `AddHeading(string)` | Heading. Never left alone at the end of a page. |
| `AddParagraph(string)` | Paragraph. Split across pages if long; line breaks (`\n`) are kept. |
| `AddKeyValues(params (string Key, string Value)[])` | Info box with two columns (invoice header: Customer, Date, Due date…). |
| `AddTable(OndaPrintTable)` | Table. Split if it does not fit, repeating the header row. |
| `AddImage(Image, float widthMm)` | Image. The width is in millimetres, the ratio is kept, and it is reduced if larger than the page. You own the image: do not `Dispose` it until the preview closes. |
| `AddSignatureLines(params string[])` | A signature line for each label with the name below it ("Delivered by", "Received by"). The lines are evenly spaced, at most 75 mm. |
| `AddSpacer(float mm)` | Gap. Ignored at the top of a page. |
| `AddPageBreak()` | Forced page break. |
| `Preview(IWin32Window? owner = null)` | Opens the preview (shortcut for `OndaPrintPreview.Show`). |
| `CountPages()` | Number of pages. Pages the document again on every call; do not call it often. |
| `RenderPage(int pageIndex, int widthPx)` | Draws a page as a thumbnail (`Bitmap`) on white. The caller disposes the bitmap. |

### Document from a grid
| Method | Description |
|---|---|
| `OndaPrintDocument.FromGrid(OndaGrid grid, string title, bool? landscape = null)` | Produces a document from the current view of an OndaGrid: the visible columns in their order, the filtered, searched and sorted rows, and texts in the formats on screen. If a column has a total (`ShowTotal`) a totals row is added. The subtitle shows the record count ("120 records", or "37 / 120 records" when filtered), and the print date is on. |
| `OndaPrintDocument.FromListView(OndaListView list, bool? landscape = null)` | Produces a document from the grid of a ready-made list screen; the title is the `Title` of the list. |

Without `landscape`, the page becomes landscape by itself with 7 or more columns or when the columns are wider than 760 pixels in total. Column widths are taken as proportional weights from the pixel widths in the grid.

```csharp
// preview the filtered customer list
var belge = OndaPrintDocument.FromGrid(musteriTablosu, "Müşteri listesi");
belge.HeaderText = "Örnek Ticaret A.Ş.";
OndaPrintPreview.Show(this, belge);

// With an OndaListView
OndaPrintDocument.FromListView(musteriListesi).Preview(this);
```

---

## OndaPrintTable and OndaPrintColumn

The table added to a document: columns, rows and an optional totals row. Long cells wrap inside their own column.

### Main properties
`OndaPrintTable`:

| Member | Type | Default | Description |
|---|---|---|---|
| `Columns` | `List<OndaPrintColumn>` | empty | The columns. |
| `Rows` | `List<object?[]>` | empty | The rows; missing cells count as empty. |
| `TotalsRow` | `object?[]?` | `null` | Totals row at the bottom with a bold line. |
| `Zebra` | `bool` | `true` | Odd rows are shaded light grey. |
| `RepeatHeader` | `bool` | `true` | The header row is repeated on each page when the table is split. |
| `AddColumn(header, width = 1, align = null, format = null)` | method | | Adds a column and returns the table. |
| `AddRow(params object?[] cells)` | method | | Adds a row and returns the table. |

`OndaPrintColumn` (constructor: `new OndaPrintColumn(header, width = 1, align = null, format = null)`):

| Property | Type | Default | Description |
|---|---|---|---|
| `Header` | `string` | `""` | Header text. |
| `Width` | `float` | `1` | Proportional width: columns share the page width in these proportions. |
| `Align` | `HorizontalAlignment?` | `null` | Alignment; if empty, numbers go right and the rest left. |
| `Format` | `string?` | `null` | .NET format string (`"N2"`, `"dd.MM.yyyy"`, `"0'%'"`). Not applied to text cells. |

Without a format cells are written like this: dates `dd.MM.yyyy` (with a time `dd.MM.yyyy HH:mm`), `bool` Yes/No, decimals `#,0.##`; all with the current culture.

---

## OndaPrintPreview

The print preview window: shaded A4 pages on a grey background, page thumbnails on the left and a toolbar at the top. The paper is white whatever the theme. The window is an `OndaForm`.

![Print preview](../images/print-acik-preview.png)

### Quick start
```csharp
using Onda;

// opens as modal; neither printing nor PDF is required
OndaPrintPreview.Show(this, belge);

// or manage the window yourself
using var onizleme = new OndaPrintPreview(belge);
onizleme.ShowDialog(this);
```

### Toolbar
| Item | Action |
|---|---|
| Print | Opens the Windows print dialog for choosing the printer and page range. Warns if no printer is installed. |
| Save as PDF | Asks for a file name and writes the document as PDF. Uses the "Microsoft Print to PDF" printer of Windows and warns if it is missing (another PDF printer can be chosen with the Print button). The suggested file name is the document title. |
| Portrait / Landscape | Pages the document again in the chosen orientation. The initial one comes from `Landscape`. |
| Fit page / Fit width / 100% | Zoom mode. |
| Previous / next page, "2 / 5" | Page navigation. |
| Left strip | Page thumbnails; clicking goes to that page. |

### Keyboard
| Key | Action |
|---|---|
| `PageUp` / `PageDown` | Previous / next page. |
| `Home` / `End` | First / last page. |
| `Ctrl+P` | Prints. |
| `Ctrl` + mouse wheel | Zooms in / out. |
| `Esc` | Closes the preview. |

---

## Example: invoice

A multi-page invoice with a customer info box, line items, a totals row, a note and signature lines:

```csharp
using Onda;

OndaPrintDocument FaturaBelgesi(Fatura f)
{
    var t = new OndaPrintTable();
    t.AddColumn("#", 0.45f, HorizontalAlignment.Center);
    t.AddColumn("Kod", 1.15f);
    t.AddColumn("Açıklama", 4.2f);
    t.AddColumn("Miktar", 0.95f, HorizontalAlignment.Right, "N0");
    t.AddColumn("Birim fiyat", 1.4f, HorizontalAlignment.Right, "N2");
    t.AddColumn("KDV", 0.7f, HorizontalAlignment.Right, "0'%'");
    t.AddColumn("Tutar", 1.6f, HorizontalAlignment.Right, "N2");

    int sira = 1;
    foreach (var k in f.Kalemler)
        t.AddRow(sira++, k.StokKodu, k.Aciklama, k.Miktar, k.BirimFiyat, k.KdvOrani, k.Tutar);

    t.TotalsRow = new object?[] { "", "", "Genel toplam (KDV dahil)", "", "", "", f.GenelToplam };

    return new OndaPrintDocument
    {
        Title = "Fatura",
        Subtitle = f.No,
        HeaderText = "Örnek Ticaret A.Ş.",
        FooterText = "Bu belge örnek veridir.",
        ShowPrintDate = true,
        PrintedAt = f.DuzenlemeZamani,       // so that the output is always the same
    }
    .AddKeyValues(
        ("Müşteri", f.MusteriUnvani),
        ("Fatura tarihi", f.Tarih.ToString("dd.MM.yyyy")),
        ("Adres", f.Adres),
        ("Vade tarihi", f.Vade.ToString("dd.MM.yyyy")))
    .AddHeading("Fatura kalemleri")
    .AddTable(t)
    .AddParagraph($"Ara toplam {f.AraToplam:N2} ₺, KDV {f.Kdv:N2} ₺.")
    .AddSignatureLines("Teslim eden", "Teslim alan");
}

faturaYazdirButonu.Click += (_, _) => FaturaBelgesi(secili).Preview(this);
```

---

## Paging rules

A document is split into A4 pages by these rules:

- **Rows are not split:** a table row or a line of a paragraph never falls half on two pages; a long cell wraps inside its own row first.
- **Headers repeat:** if a table is split, the header row is repeated at the top of each new page (`RepeatHeader`).
- **Headings are not left alone:** an `AddHeading` heading and the header row of a table stay on the same page as what follows.
- **The totals row is not left alone:** `TotalsRow` moves together with the last data row.
- **Paragraphs:** a long paragraph is split; its first two and last two lines stay together.
- **Gaps:** `AddSpacer` is skipped at the top of a page; `AddPageBreak` always starts a new one.
- **Landscape:** set with `Landscape`; `FromGrid` and `FromListView` choose from the number and width of the columns. The user can change the orientation in the preview.

---

## Tips

- **The unit is millimetres:** `Margins`, `AddSpacer` and the `AddImage` width are in mm, not pixels. On portrait A4 with the default margins the content is 180 mm wide.
- **Fix the date:** with `ShowPrintDate` on and `PrintedAt` empty, the time of paging is written. If you must reproduce the same output (archive, tests), set `PrintedAt`.
- **Thumbnail:** `RenderPage(0, 420)` turns the first page into a `Bitmap` for a preview card or e-mail attachment; dispose it after use. `CountPages()` gives the number of pages.
- **Image ownership:** do not dispose an image added with `AddImage` until the preview or printing is finished.
- **A document is rebuilt each time:** create it again when the data changes. `CountPages` and `RenderPage` page the document on every call; do not call them in a loop.
- **Texts:** the preview buttons, warnings and texts such as "Page 3 / 7" are in `OndaStrings` (`PrintPreviewTitle`, `PrintSavePdf`, `PrintNoPdfPrinter` and so on).

---

[← Guide contents](README.md)
