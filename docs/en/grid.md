# Grid (OndaGrid)

`OndaGrid` is the main component of business screens: a table control that scrolls thousands of rows smoothly and offers a filter row, multi-word accent-insensitive search (including Turkish letters), sorting, in-place editing, totals, master-detail and drag-and-drop ordering. Columns are defined with `OndaGridColumn`.

Contents:

- [Data binding](#data-binding)
- [Columns and column kinds](#columns-and-column-kinds)
- [Formatting: Format, Formatter, BadgeColor, ProgressColor](#formatting)
- [Width and Fill](#width-and-fill)
- [Filter row and expressions](#filter-row-and-expressions)
- [Search and highlighting](#search-and-highlighting)
- [Sorting](#sorting)
- [In-place editing](#in-place-editing)
- [Totals](#totals)
- [Frozen columns and column dragging](#frozen-columns-and-column-dragging)
- [Table history (OndaRewind)](#table-history-ondarewind)
- [Quick peek (OndaPeek)](#quick-peek-ondapeek)
- [Sharing as an image (OndaPostcard)](#sharing-as-an-image-ondapostcard)
- [Master-detail](#master-detail)
- [Row dragging](#row-dragging)
- [Loading skeleton and empty text](#loading-skeleton-and-empty-text)
- [Multiple selection](#multiple-selection)
- [Conditional formatting](#conditional-formatting)
- [Column menu, column chooser and saving the layout](#column-menu-column-chooser-and-saving-the-layout)
- [Selection and events](#selection-and-events)
- [Keyboard](#keyboard)
- [With Onda Pro: grouping and Excel](#with-onda-pro-grouping-and-excel)

## OndaGrid

Use it to display and edit lists of records such as customers, products and invoices. You can use it on its own, or get it inside [OndaListView](list-and-form.md) for a ready-made CRUD screen.

![OndaGrid](../images/cust-acik.png)

### Quick start

```csharp
using Onda;

var grid = new OndaGrid { Dock = DockStyle.Fill };
grid.Columns.Add(new OndaGridColumn("Code", "Code", 100));
grid.Columns.Add(new OndaGridColumn("Name", "Company name", 300) { Fill = true });
grid.Columns.Add(new OndaGridColumn("City", "City", 120));
grid.Columns.Add(new OndaGridColumn("Group", "Group", 110, OndaColumnKind.Badge));
grid.Columns.Add(new OndaGridColumn("Balance", "Balance", 150, OndaColumnKind.Money) { ShowTotal = true });
grid.Columns.Add(new OndaGridColumn("Created", "Created", 120, OndaColumnKind.Date));

grid.DataSource = customers;                 // List<Customer>
grid.RowActivated += (_, e) => Edit((Customer)e.Item);
searchBox.TextChanged += (_, _) => grid.SearchText = searchBox.Text;
Controls.Add(grid);
```

In the `OndaGridColumn(field, caption, width, kind)` constructor, `field` is the name of the bound property (or `DataTable` column).

## Data binding

`DataSource` accepts these sources:

| Source | Note |
|---|---|
| `List<T>`, `IEnumerable<T>` | Properties are read from type `T`. |
| `BindingList<T>` | Read as an `IListSource` / list. |
| `DataTable`, `DataSet` | `DefaultView` for a `DataTable`; the first table for a `DataSet`. |
| `DataView` and sources that implement `ITypedList` | Columns are discovered through `ITypedList`. |
| A list of simple types (`List<string>`, `List<int>`) | If `Field` is left empty, the row value itself is displayed. |

```csharp
grid.DataSource = products;                      // List<Product>
grid.DataSource = new BindingList<Product>(products);
grid.DataSource = dataTable;                     // DataTable
grid.Columns.Add(new OndaGridColumn("", "Value", 200));
grid.DataSource = new List<string> { "A", "B" }; // empty Field: the row value itself
```

After adding or removing records, call `RefreshData()`. If the list object stays the same but its contents changed, this refreshes the grid; selection and filters are preserved. If `DataSource` is assigned again, open master-detail rows are closed.

`AutoGenerateColumns` (default `true`): if you have not added any columns, columns are generated from properties of simple types (number, text, date, `bool`, enum, `Guid`, `TimeSpan`). The generated kinds are `Check` for `bool`, `Date` for `DateTime`, `Number` for numeric types and `Text` for the rest. For special kinds such as money columns, define the columns yourself.

When columns are bound, the `Field` name is matched against properties case-insensitively. A cell whose field cannot be found is shown empty.

## Columns and column kinds

`OndaColumnKind` values:

| Kind | Display | Alignment |
|---|---|---|
| `Text` | Plain text | Left |
| `Number` | Number with thousands separators. `#,0.##` for decimal types, `N0` for integers | Right |
| `Money` | `N2` + space + `CurrencySymbol` (default `₺`, the Turkish lira sign) | Right |
| `Date` | `dd.MM.yyyy`; `dd.MM.yyyy HH:mm` if there is a time part | Left |
| `Check` | Check box | Center |
| `Badge` | Colored badge based on the value | Left |
| `Progress` | Progress bar and percentage | Left |

You can change the alignment with `Align`.

### Key properties (OndaGridColumn)

| Property | Type | Default | Description |
|---|---|---|---|
| `Field` | `string` | `""` | Name of the bound property. If empty, the row itself. |
| `Caption` | `string` | `""` | Header text. |
| `Width` | `int` | `120` | Logical width (scaled for DPI). The minimum width if `Fill` is set. |
| `MinWidth` | `int` | `48` | Lower limit when narrowing with the mouse. |
| `Fill` | `bool` | `false` | Fills the remaining width. |
| `Kind` | `OndaColumnKind` | `Text` | Column kind. |
| `Format` | `string?` | `null` | .NET format string (`N2`, `dd.MM.yyyy`, `P0`). |
| `Formatter` | `Func<object?, string>?` | `null` | Fully customizes the cell text. |
| `Align` | `HorizontalAlignment?` | `null` | Defaults to the alignment of the kind. |
| `Visible` | `bool` | `true` | Hides the column. |
| `Band` | `string` | `""` | Shared header above adjacent columns with the same band. |
| `MergeCells` | `bool` | `false` | Shows vertically adjacent cells with the same text as one cell. |
| `ShowTotal` | `bool` | `false` | Shows the total in the footer. |
| `Sortable` | `bool` | `true` | Sorting by clicking the header. |
| `Filterable` | `bool` | `true` | A box in the filter row. |
| `ReadOnly` | `bool` | `false` | The column stays locked when `AllowEdit` is on. |
| `FilterText` | `string` | `""` | Text in the filter row; can also be assigned from code. |
| `BadgeColor` | `Func<object?, Color>?` | `null` | Color by value in a `Badge` column. |
| `ProgressMax` | `double` | `100` | Maximum value in a `Progress` column. |
| `ProgressColor` | `Func<double, Color>?` | `null` | Color by ratio (0..1) in a `Progress` column. |

## Formatting

Text is produced in this order: `Formatter` if present; an empty string if the value is empty; `Format` if present; otherwise the default of the kind. Numbers and dates are formatted with `CultureInfo.CurrentCulture`.

```csharp
grid.Columns.Add(new OndaGridColumn("Total", "Amount", 140, OndaColumnKind.Money));
grid.Columns.Add(new OndaGridColumn("Rate", "Discount", 100, OndaColumnKind.Number) { Format = "P0" });
grid.Columns.Add(new OndaGridColumn("Date", "Due date", 120, OndaColumnKind.Date) { Format = "dd MMM yyyy" });
grid.Columns.Add(new OndaGridColumn("Weight", "Weight", 110) { Formatter = v => v is decimal d ? $"{d:0.0} kg" : "" });

// Badge and progress colors
grid.Columns.Add(new OndaGridColumn("Status", "Status", 110, OndaColumnKind.Badge)
{
    BadgeColor = v => (v as string) switch
    {
        "At risk" => OndaTheme.Colors.Danger,
        "Inactive" => OndaTheme.Colors.Warning,
        _ => OndaTheme.Colors.Success,
    },
});
grid.Columns.Add(new OndaGridColumn("Risk", "Risk", 150, OndaColumnKind.Progress)
{
    ProgressMax = 1,
    ProgressColor = r => r >= 0.85 ? OndaTheme.Colors.Danger : r >= 0.6 ? OndaTheme.Colors.Warning : OndaTheme.Colors.Success,
});
```

Note: `ProgressColor` receives the value as a 0..1 ratio relative to `ProgressMax`, not the raw value. Numeric filtering and sorting work on `Progress` columns.

Use `RowTint` for the row background: `grid.RowTint = it => ((Customer)it).Status == "At risk" ? ColorX.Alpha(OndaTheme.Colors.Danger, 14) : null;`

## Width and Fill

`Width` is in logical pixels and is scaled for Per-Monitor DPI. A column with `Fill = true` takes the space left over after the other columns; several `Fill` columns share the space equally. In that case `Width` is the column's minimum width: when the window gets narrower the column does not shrink below it, and a horizontal scroll bar appears.

```csharp
grid.Columns.Add(new OndaGridColumn("Code", "Code", 100));
grid.Columns.Add(new OndaGridColumn("Name", "Company name", 220) { Fill = true });   // at least 220, takes the extra space
grid.Columns.Add(new OndaGridColumn("Note", "Note", 160) { Fill = true });           // shares the space with Company name
grid.Columns.Add(new OndaGridColumn("Balance", "Balance", 140, OndaColumnKind.Money));
```

Users can change a width by dragging the header edge; double-clicking the edge fits the column to its content (`AutoFit(col)` can also be called from code).

## Filter row and expressions

The filter row below the header (`ShowFilterRow`, on by default) offers a box for each column. Just click a box and type; `Ctrl+F` jumps to the first filterable column, `Tab` / `Shift+Tab` moves between columns, and `Esc` clears the box.

- In text columns, the typed text is matched as "contains" against the cell text, ignoring Turkish letter variants (`ı/İ/i/I`, `ş/s`, `ğ/g` and so on), so a plain-ASCII query also finds accented Turkish text.
- In numeric columns (`Number`, `Money`, `Progress`), comparison expressions work: `>1000`, `>=500`, `<50`, `<=10`, `=0`, `<>0`. The number is read using the current culture's format (`1.250,50` in tr-TR). If the expression does not match this pattern, a text search is performed.
- Filters on different columns are combined (all must match).

```csharp
// Setting a filter from code
grid.Columns.First(c => c.Field == "Balance").FilterText = ">1000";
grid.ApplyView();

grid.ClearFilters();   // clears all filters and the search
```

`ShowFilterRow = false` hides the filter row (for example in drag-and-drop lists). Setting `Filterable = false` on a column removes its box.

## Search and highlighting

`SearchText` searches all visible columns. Every word separated by spaces must appear in some column of the row; the words can be in different columns ("kaya istanbul" finds the company Kaya Ltd. in the city of Istanbul). The search folds Turkish characters to their plain forms: `istanbul`, `İSTANBUL` and `Istanbul` give the same result. Matching text is highlighted in the cell.

```csharp
searchBox.TextChanged += (_, _) => grid.SearchText = searchBox.Text;
```

`OndaGrid.Fold(string)` is public so you can apply the same folding in your own code.

## Sorting

Clicking a header cycles through ascending, descending and unsorted. Sorting is stable (the order of equal values is preserved) and uses the real value in numeric and date columns.

```csharp
grid.Sort(grid.Columns[5], descending: true);   // Balance, descending
grid.Sort(null);                                 // remove sorting
```

Set `Sortable = false` on a column to disable sorting.

## In-place editing

When `AllowEdit = true`, the grid edits cells directly. Editing starts with `F2`, `Enter`, a double click, or simply by typing; `Check` columns toggle with a single click (or with `Space`). A column is not editable if `ReadOnly = true` or if the bound property has no `set` accessor.

![Editing and grouping](../images/prod-acik.png)

```csharp
var grid = new OndaGrid { AllowEdit = true, FrozenColumnCount = 1 };
grid.Columns.Add(new OndaGridColumn("Code", "Code", 90) { ReadOnly = true });
grid.Columns.Add(new OndaGridColumn("Name", "Product name", 290));
grid.Columns.Add(new OndaGridColumn("Price", "Unit price", 140, OndaColumnKind.Money));
grid.Columns.Add(new OndaGridColumn("Stock", "Stock", 90, OndaColumnKind.Number) { ShowTotal = true });
grid.Columns.Add(new OndaGridColumn("Active", "On sale", 80, OndaColumnKind.Check));

grid.CellValidating += (_, e) =>
{
    if (e.Column.Field == "Price" && e.NewValue is decimal d && d <= 0)
    {
        e.Cancel = true;
        e.Error = "Price must be greater than zero.";
    }
};
grid.CellValueChanged += (_, _) => saveButton.Enabled = grid.HasChanges;
grid.DataSource = products;

saveButton.Click += (_, _) =>
{
    Save(products);          // your own save code
    grid.AcceptChanges();    // clears the change markers
};
```

### Validation

The typed text is first converted to the column's type (number, date, `bool`, enum). If the conversion fails, the cell stays in an error state and editing does not close until the user fixes it. The converted value is passed to the `CellValidating` event; reject it with `e.Cancel = true` and `e.Error`, and the error text is shown as a warning. `e.NewValue` can be set: you can change the value and accept it (for example, to round it). If the property throws while the value is being written (a setter exception), an error notification is shown to the user and the value is not written.

### Change tracking

The corner of a changed cell is marked and the footer shows "N changes". From code:

- `HasChanges`, `ChangeCount`: whether there are unsaved cell changes, and how many.
- `AcceptChanges()`: clears the markers. Call it after saving.
- `CellValueChanged`: after the value is written. `OldValue` and `NewValue` are provided.

The grid writes changes directly to the object and only marks them; there is no "discard" (undo) button. To discard, reload the source data from the database and assign `DataSource`, or call `RefreshData()`. Markers for rows removed from the source are cleared automatically.

`BeginEdit()`, `CommitEdit()` and `CancelEdit()` control editing from code. If sorting or filtering changes during editing, the edit is cancelled; if the row selection changes, the current edit is committed.

## Totals

The total of columns with `ShowTotal = true` is shown in the footer; it is calculated over the rows that pass the filter and search. The footer also shows the row count (`ShowFooter`, on by default) and the number of pending changes. In code you get the total with `grid.Sum(column)`.

```csharp
grid.Columns.Add(new OndaGridColumn("Amount", "Amount", 150, OndaColumnKind.Money) { ShowTotal = true });
double total = grid.Sum(grid.Columns[^1]);
```

Note: the `grid.Columns[^1]` index-from-end syntax needs .NET 8 or later; on .NET Framework 4.8 write `Columns[Columns.Count - 1]`.

## Frozen columns and column dragging

`FrozenColumnCount = N` keeps the first N visible columns on the left in place during horizontal scrolling (for identifying columns such as code and name). If the frozen columns would take up more than half of the grid in total, the excess columns are not frozen.

`AllowColumnReorder` (default `true`) lets users change the column order by dragging a header; the `ColumnsReordered` event is raised when they finish. If you want to persist the order, you can store the order of `grid.Columns` (by `Field` name) in this event.

```csharp
grid.FrozenColumnCount = 2;
grid.ColumnsReordered += (_, _) => SaveLayout(grid.Columns.Select(c => c.Field));
```

## Column bands and merged cells

`Band` puts a shared header above adjacent columns. `MergeCells` draws vertically adjacent cells with the same text as a single cell.

```csharp
grid.Columns.Add(new OndaGridColumn("Region", "Region", 130) { MergeCells = true });
grid.Columns.Add(new OndaGridColumn("JanCount", "Count", 90, OndaColumnKind.Number) { Band = "January" });
grid.Columns.Add(new OndaGridColumn("JanAmount", "Amount", 130, OndaColumnKind.Money) { Band = "January" });
```

- A column without a band uses the full header height. Clicking a band does not sort.
- A band is drawn in two parts if another column is dragged into it or the frozen-column edge crosses it.
- Merging is visual only: selection, editing and data stay per row. A merged cell never crosses the boundary of a merged column to its left.
- Sort the data by the merged column; only adjacent rows are merged.
- Cells are not merged in server mode, in `Check`/`Progress` columns, or in a first column that carries the master-detail arrow or drag handle.
- Printing and Excel export do not include bands or merged cells.

## Table history (OndaRewind)

`OndaRewind` is a time bar placed under the grid. Drag it back and the grid shows the list as it was at that moment: old values appear, rows deleted later come back, rows added later disappear. Sorting, filters, search and totals are computed for that moment too.

![OndaRewind](../images/rewind-koyu.png)

```csharp
var history = new OndaChangeLog<Product>(p => p.Id) { User = "Ayşe" };
history.Load(db.ProductChanges.Select(c =>
    new OndaChange(c.Time, c.ProductId, c.Field, c.OldValue, c.NewValue, c.User)));

var rewind = new OndaRewind { Grid = grid, Log = history, Dock = DockStyle.Bottom };
```

- `OndaChangeLog<T>` stores only the changes, not copies of the list. The key returned by the function must have the same type as `OndaChange.Key`.
- Use `OndaChange.Added(...)` and `OndaChange.Removed(...)` for added and deleted records, or `RecordUpdate`, `RecordAdded` and `RecordRemoved` as they happen. `RecordEdits = true` records cell edits made in the grid; saving them to a database is up to the application.
- Values stored as text are converted to the column type (`"5.25"` → `decimal`, invariant format).
- The grid is read-only while rewound. The right-click menu offers **Restore this value**, the previous and next change of the cell, and back to now. `Restoring` can cancel the restore, or write the value itself with `Handled = true`. A whole deleted record cannot be restored.
- Computed properties show today's value unless their changes are logged as well.
- Not available in server mode (`SetDataProvider`).
- Keyboard: `Alt+PgUp` / `Alt+PgDn` in the grid step through changes and `Esc` returns to now. On the bar, `←` `→` move one change, `Ctrl+←` `Ctrl+→` one day, and the wheel or `+` `-` zooms the time range.

## Quick peek (OndaPeek)

`OndaPeek` lets you look at a record without opening its form. Hold Space and a card for the selected row appears; release it and the card closes.

![OndaPeek](../images/peek-koyu.png)

```csharp
var peek = new OndaPeek(grid);   // enough on its own: the card is built from the columns, hidden ones included

peek.Card<Order>(o => o.CustomerName)          // or describe your own card
    .Subtitle(o => o.Number)
    .Badge(o => o.IsLate ? "Late" : null, OndaFormatTone.Danger)
    .Line("Balance", o => o.Balance, "#,0.00")
    .LineAsync("Last order", (o, ct) => LastOrderAsync(o.CustomerId, ct));

peek.OpenRequested += (s, e) => OpenOrder((Order)e.Item);
```

- **Keys:** hold `Space` to peek, tap it to keep the card open. `↑` `↓` `PgUp` `PgDn` browse while the card is open, `Enter` raises `OpenRequested` (or does its usual job in the grid if nobody listens), `Esc` closes. In an editable check cell, where Space ticks the box, use `Shift+Space`.
- **Late values:** a `LineAsync` row shows a placeholder until its value arrives. Nothing is requested while you browse quickly, and the request is cancelled when you move to another record. If it fails, the row says "Unavailable".
- The automatic card shows up to 12 rows and the number of remaining columns.
- While the grid is rewound (`OndaRewind`), the automatic card shows the values of that moment. Your own card reads today's record and says so.
- The card closes when the grid or window loses focus. `Show()`, `Close()`, `IsOpen`, `Enabled` and `CardWidth` control it from code.

## Sharing as an image (OndaPostcard)

`OndaPostcard` turns the selected records into an image that reads well on a phone. `Ctrl+Shift+C` opens a preview and `Enter` copies the image, ready to paste into a message. `Ctrl+C` still copies text for Excel.

![OndaPostcard](../images/postcard-koyu.png)

```csharp
grid.MultiSelect = true;
var card = new OndaPostcard(grid) { Title = () => customer.Name, Footer = "Sample Trading" };
card.NeverShow(nameof(Invoice.Cost), nameof(Invoice.Profit));  // never gets into the image
card.WarnWhenMixed(nameof(Invoice.Customer));                  // asks if two customers' records are selected together
card.Copying += (s, e) => e.Cancel = !user.CanShare;           // permission check, audit log

card.Show();                             // open it from a button
using Bitmap? image = card.Render();     // no preview, e.g. for an e-mail attachment
```

- **Keys in the preview:** `Enter` copies, `Ctrl+S` saves a PNG, `F2` edits the title in place, arrows and `Space` on the column buttons remove a column or put it back, `Esc` closes. Clicking a column header in the image removes it too.
- **Layout:** a table when the columns fit, stacked records when they don't, and a name and value list for a single record.
- **Look:** always light, even in the dark theme, and independent of the screen's scaling. Conditional formatting colours are not carried over.
- **Totals** cover the whole selection, also when there are more than `MaxRows` (40) records and the rest are shown as "+12 more records". Long images may be shrunk on a phone.
- **`NeverShow`** takes field names or captions. The user can't turn these columns on. Columns hidden in the grid never appear either.
- **`WarnWhenMixed`** takes a column or a property of the row object, and throws if neither exists.
- While the grid is rewound (`OndaRewind`), the image shows that moment instead of today's date.
- `Copying` also runs before saving to a file (`ToFile`); `Render()` doesn't raise it.

## Master-detail

`DetailSource` returns the detail list for a row object. Once it is assigned, each row gets a ▸/▾ arrow on its left, and an inner `OndaGrid` is drawn below the expanded row. The detail source can be anything `DataSource` accepts. `DetailGridSetup` configures each inner grid (columns, totals); if you add no columns, they are generated automatically. Filtering and sorting keep the open details open.

![Master-detail](../images/invoices-acik.png)

```csharp
grid.Columns.Add(new OndaGridColumn("No", "Invoice no", 150));
grid.Columns.Add(new OndaGridColumn("Customer", "Customer", 280));
grid.Columns.Add(new OndaGridColumn("Amount", "Amount", 150, OndaColumnKind.Money) { ShowTotal = true });

grid.DetailSource = o => linesByInvoice[(Invoice)o];
grid.DetailGridSetup = d =>
{
    d.Columns.Add(new OndaGridColumn("Product", "Product", 300));
    d.Columns.Add(new OndaGridColumn("Quantity", "Quantity", 90, OndaColumnKind.Number));
    d.Columns.Add(new OndaGridColumn("Total", "Amount", 140, OndaColumnKind.Money) { ShowTotal = true });
};
grid.DataSource = invoices;

grid.DetailExpanded += (_, e) => log.Add($"{((Invoice)e.Item).No} expanded");
```

| Member | Description |
|---|---|
| `DetailSource` | `Func<object, object?>`. `null`: master-detail is off. Open details are closed when it changes. |
| `DetailGridSetup` | `Action<OndaGrid>`. Sets up the inner grid; `DataSource` is assigned after this. |
| `HasDetails` | Whether master-detail is on. |
| `IsExpanded(item)` | Whether the row's detail is open. |
| `ExpandRow(item)` / `CollapseRow(item)` / `ToggleRow(item)` | Opens, closes or toggles the detail. |
| `CollapseAllDetails()` | Closes all open details. |
| `DetailExpanded`, `DetailCollapsed` | When a detail opens / closes (`OndaRowEventArgs`). |

The inner grid opens at a height of at most 8 rows; beyond that it scrolls inside the inner grid. The detail area cannot be selected and keyboard navigation skips it.

## Row dragging

With `AllowRowReorder = true`, rows can be reordered with the mouse (using the handle on the left of the row, or anywhere on the row) or with `Alt+↑/↓`. Dragging is disabled while sorting, filtering or search (and grouping in Pro) is active; if the user tries, `RowReorderBlockedText` is shown. You can read why it is blocked through `RowReorderBlockedReason` and `RowReorderBlocked`.

![Row dragging](../images/rowdrag-acik.png)

```csharp
var grid = new OndaGrid { AllowRowReorder = true, ShowFilterRow = false };
grid.Columns.Add(new OndaGridColumn("No", "No", 70));
grid.Columns.Add(new OndaGridColumn("Title", "Task", 320));
grid.Columns.Add(new OndaGridColumn("DueDate", "Due date", 120, OndaColumnKind.Date));
grid.DataSource = tasks;      // List<TaskItem>

grid.RowsReordering += (_, e) => e.Cancel = ((TaskItem)e.Item).Locked;   // block the move
grid.RowsReordered += (_, e) =>
    status.Text = $"Moved from position {e.OldIndex + 1} to position {e.NewIndex + 1}.";
```

| Member | Description |
|---|---|
| `AllowRowReorder` | Default `false`. |
| `RowsReordering` | Before the move; `e.Cancel = true` stops it. |
| `RowsReordered` | After the move; provides `Item`, `OldIndex`, `NewIndex`. |
| `MoveRow(oldIndex, newIndex)` | Moves from code; returns `false` if blocked or cancelled. Open master-detail rows are closed first. |
| `RowReorderBlockedText` | The "blocked" message; if empty, the default Turkish text is used. |

With `List<T>` and `BindingList<T>` sources the item is actually moved. A `DataTable` source is left untouched and only the grid view changes: apply the persistent order yourself in `RowsReordered`. Dragging is cancelled with `Esc`, and the grid scrolls on its own when you get close to its edge.

## Loading skeleton and empty text

While data is coming from a remote source, set `IsLoading = true`: instead of data rows, gray skeleton bars are drawn with a shimmer that sweeps from left to right. The header and filter row stay normal, and the footer shows `LoadingText` (default "Yükleniyor…", Turkish for "Loading…"). Set `IsLoading = false` when the data arrives. The shimmer animation honors the `OndaTheme.Animations` setting.

```csharp
grid.IsLoading = true;
var rows = await repository.LoadCustomersAsync();
grid.DataSource = rows;
grid.IsLoading = false;
```

The text shown when the list is empty is set with `EmptyText`; if left empty, `OndaStrings.Current.NoRecords` ("Kayıt bulunamadı", Turkish for "No records found") is used. You can replace all built-in texts (`NoRecords`, `Loading`, `ChangesFormat`, `Yes`, `No` and so on) at once through `OndaStrings`.

```csharp
grid.EmptyText = "No customers have been added yet.";
OndaStrings.Current = OndaStrings.English();   // UI texts in English
```

## Multiple selection

With `MultiSelect = true`, several rows can be selected: **Ctrl+click** adds/removes a row, **Shift+click** and **Shift+↑/↓** select a range, **Ctrl+A** selects all visible rows, and **Ctrl+Space** adds/removes the focused row. A plain click and plain navigation reduce the selection to a single row.

```csharp
grid.MultiSelect = true;
deleteButton.Click += (_, _) =>
{
    foreach (Product p in grid.SelectedItems) list.Remove(p);   // in on-screen order
    grid.RefreshData();
};
```

`SelectedItem` is the focused row; `SelectedItems`, `SelectedCount`, `IsSelected(x)`, `SetSelected(x, true)`, `SelectAll()` and `ClearSelection()` work with the whole selection. Ctrl+C copies all selected rows as tab-separated text; rows hidden by a filter drop out of the selection; the footer shows "N selected". Multiple selection is off in server mode.

## Conditional formatting

`FormatRules` colors the cell, or the whole row, that matches a condition. The tones (`OndaFormatTone`) come from the theme and stay readable in both light and dark themes.

```csharp
grid.FormatRules.Add(OndaFormatRule.Row(x => ((Product)x).Stock == 0, OndaFormatTone.Danger));     // red row
grid.FormatRules.Add(OndaFormatRule.LessThan(stockColumn, 10, OndaFormatTone.Warning));            // cell only
grid.FormatRules.Add(OndaFormatRule.Row(x => !((Product)x).Active, OndaFormatTone.Muted));         // faded text
grid.FormatRules.Add(new OndaFormatRule { Column = amount, When = v => (decimal)v! > 100_000m, Bold = true });
```

Rules are applied in order and a later rule overrides an earlier one; `ForeColor`/`BackColor` override the tone. If you need fine control per cell, the `CellFormatting` event receives the format that came from the rules and can modify it (it fires often, so do not do heavy work inside it).

## Column menu, column chooser and saving the layout

**Right-clicking** a header opens a menu: sort ascending/descending, fit width, hide this column, freeze up to here, columns…, clear filters, reset to default layout (`AllowColumnMenu = false` turns it off). `ShowColumnChooser()` opens the chooser where checked columns are visible (use it to bind to a button); the last visible column cannot be hidden.

To store the user's layout:

```csharp
grid.DataSource = products;
if (File.Exists(path)) grid.LoadLayout(File.ReadAllText(path));
grid.LayoutChanged += (_, _) => File.WriteAllText(path, grid.SaveLayout());
```

The layout includes column order, widths, hidden columns, sorting and the frozen column count. Columns are identified by field name; a column that is not in the saved layout is appended at the end, an unrecognized one is ignored, and nothing changes if the text is invalid. `ResetLayout()` returns to the layout the data was first bound with (`MarkDefaultLayout()` makes the current layout the default).

## Key properties (OndaGrid)

| Property | Type | Default | Description |
|---|---|---|---|
| `Columns` | `List<OndaGridColumn>` | empty | The columns. |
| `DataSource` | `object?` | `null` | The data source. |
| `AutoGenerateColumns` | `bool` | `true` | Generates columns from properties if none were added. |
| `ShowFilterRow` | `bool` | `true` | The filter row. |
| `ShowFooter` | `bool` | `true` | The footer (count, totals). |
| `ShowHeader` | `bool` | `true` | The header row. |
| `ShowBorder` | `bool` | `true` | The outer border. |
| `Striped` | `bool` | `true` | Zebra rows. |
| `RowHeight` | `int` | `38` | Logical row height (minimum 20). |
| `HeaderHeight` | `int` | `42` | Header height. |
| `FrozenColumnCount` | `int` | `0` | Number of frozen columns. |
| `AllowColumnReorder` | `bool` | `true` | Column order by dragging headers. |
| `AllowEdit` | `bool` | `false` | In-place editing. |
| `AllowRowReorder` | `bool` | `false` | Row dragging. |
| `IsLoading` | `bool` | `false` | Loading skeleton. |
| `EmptyText` | `string` | `""` | Text for an empty list. |
| `CurrencySymbol` | `string` | `"₺"` | Symbol of `Money` columns. |
| `HoverSelect` | `bool` | `false` | Selects the row under the mouse (for drop-down lists). |
| `AutoSelectFirst` | `bool` | `false` | Selects the first row after filtering if nothing is selected. |
| `RowTint` | `Func<object, Color?>?` | `null` | Row background tint. |
| `SearchText` | `string` | `""` | Multi-word search. |
| `DetailSource` / `DetailGridSetup` | `Func` / `Action` | `null` | Master-detail. |

Read-only state properties: `VisibleRows` (rows that passed the filter), `RowCount` (number of visible records), `TotalCount`, `AllRows`, `HasChanges`, `ChangeCount`.

Methods: `RefreshData()`, `ApplyView()`, `Sort(col, descending)`, `ClearFilters()`, `Sum(col)`, `GetValue(col, item)`, `GetText(col, item)`, `AcceptChanges()`, `EnsureVisible(index)`, `ScrollRows(n)`, `MoveSelection(delta)`, `AutoFit(col)`, `BeginEdit()`, `CommitEdit()`, `CancelEdit()`, `PreferredHeightFor(maxRows)`.

## Selection and events

`SelectedItem` returns the selected record (or `null` if there is none), and `SelectedIndex` returns the on-screen row position (including group headers and detail placeholders). Both can be assigned.

```csharp
if (grid.SelectedItem is Customer c) Open(c);
grid.SelectedItem = newCustomer;   // select the record and bring it into view
```

### Events

| Event | When |
|---|---|
| `RowActivated` | When a row is double-clicked or `Enter` is pressed (while editing is off). `OndaRowEventArgs`: `Item`, `Index`. |
| `SelectionChanged` | When the selected row changes. |
| `ViewChanged` | When the visible rows change after filtering, search, sorting (and grouping in Pro). Suitable for updating a subtitle or counter. |
| `CellValidating` | Before an edited value is written; `Cancel`, `Error`, `NewValue`. |
| `CellValueChanged` | After the value is written; `Item`, `Column`, `OldValue`, `NewValue`. |
| `ColumnsReordered` | When a column header is dragged to a new position. |
| `DetailExpanded` / `DetailCollapsed` | When a master-detail row is expanded / collapsed. |
| `RowsReordering` / `RowsReordered` | Before a row is moved (cancellable) / after it is moved. |

## Keyboard

| Key | Action |
|---|---|
| `↑` `↓` `PgUp` `PgDn` | Moves the selection. |
| `Ctrl+Home` / `Ctrl+End` | First / last row. |
| `←` `→` | Scrolls horizontally; changes the cell when `AllowEdit` is on. |
| `Enter` | `RowActivated`; edits the cell when `AllowEdit` is on. |
| `F2` | Edits the cell (`AllowEdit`). |
| `Space` | Toggles a `Check` cell (`AllowEdit`). With `OndaPeek` attached, shows the record card in other cells; `Shift+Space` does so in a check cell. |
| `Tab` / `Shift+Tab` | Next / previous cell while editing; next / previous box in the filter row. |
| `Esc` | Cancels editing, the filter box or dragging. |
| `Ctrl+F` | Jumps to the filter row. |
| `Ctrl+C` | Copies the selected row to the clipboard as tab-separated text. |
| `Ctrl+Shift+C` | With `OndaPostcard` attached, opens the preview for sharing the selected records as an image. |
| `Ctrl+→` / `Ctrl+←` | Expands / collapses the row in master-detail. |
| `+` / `-` | Expands / collapses in master-detail (when `AllowEdit` is off). |
| `Alt+↑` / `Alt+↓` | Moves the row by one position (`AllowRowReorder`). |
| `Space` / `←` `→` (on a group header) | Expands/collapses the group in Pro grouping. |

## With Onda Pro: grouping and Excel

The features below are available only in Onda Pro (`OndaGrid` is the same class; the Pro build adds these members). They do not exist in the open-core build.

### Grouping

`GroupBy(column)` groups the grid by a column; the group header shows the record count and the group totals of the total columns. Clicking the header collapses/expands the group. `GroupBy(null)` removes the grouping.

| Member | Description |
|---|---|
| `GroupBy(OndaGridColumn? col)` | Groups by the column; `null` removes it. |
| `GroupColumn` | The current grouping column (`null` if none). |
| `ExpandAll()` / `CollapseAll()` | Expands / collapses all groups. |

```csharp
var category = grid.Columns.First(c => c.Field == "Category");
grid.GroupBy(category);
expandButton.Click += (_, _) => grid.ExpandAll();
collapseButton.Click += (_, _) => grid.CollapseAll();
```

While grouping is on, `SelectedItem` is `null` on a group header and row dragging is disabled.

### Export to Excel

The visible rows and columns (with filtering and sorting applied) are written as `.xlsx`.

```csharp
grid.ExportExcel(@"C:\Reports\customers.xlsx", "Customers");

string? path = grid.ExportExcelWithDialog("Customers");   // opens a save dialog, writes the file and opens it
if (path != null) OndaToast.Success($"{grid.RowCount:N0} records exported to Excel.");
```

`ExportExcelWithDialog` returns the saved path, or `null` if the user cancels. In the Pro build, [OndaListView](list-and-form.md) shows the Excel button automatically.

### Tips

- Filtering, search and sorting do not change the source list; they only affect the view. Remember to call `RefreshData()` after adding or removing records in the source.
- On large lists, a single `Formatter` per column is enough; do not do heavy work inside a `Formatter`, because it is called on every paint.
- `Width` is in logical pixels; do not do pixel math in code, the grid applies the DPI scale itself. The dark/light theme follows `OndaTheme.Mode` automatically.
- Editing requires the bound property to have a `set` accessor. With `DataTable` sources, a column is editable unless it is read-only.

[← Guide home](README.md)
