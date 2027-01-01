# Onda Pro components

Onda Pro consists of showcase components on top of the open core (MIT): appointment calendar, kanban board, pivot table, dashboard, project chart, charts and KPI cards, report designer, plus grouping and Excel export for the grid (OndaGrid). The Pro build has the same assembly name (`Onda.WinForms`) as the open version, so you only replace the open DLL with the Pro one and your code does not change. These components are not in the version without Pro.

For information about Onda Pro see ondercode.com.

The examples on this page compile with `using Onda;`. The texts follow the UI language and can be changed through `OndaStrings`.

## Contents

- [OndaScheduler](#ondascheduler) — appointments, shifts and bookings
- [OndaKanban](#ondakanban) — kanban board
- [OndaPivotGrid and OndaPivot](#ondapivotgrid-and-ondapivot) — pivot table
- [OndaDashboard](#ondadashboard) — board of draggable tiles
- [OndaGantt](#ondagantt) — project chart
- [OndaChart and OndaStatCard](#ondachart-and-ondastatcard) — chart and KPI card
- [OndaReportDesigner](#ondareportdesigner) — designer for invoices and list reports
- [OndaGrid: grouping and Excel](#ondagrid-grouping-and-excel)

---

## OndaScheduler

Shows timed records such as appointments, shifts and room bookings. It has Day, Week, Month and Resource (timeline) views. Dragging an empty area starts a new record, dragging a card moves it, and dragging its lower edge changes the duration.

![OndaScheduler](../images/sched-acik.png)

### Quick start

```csharp
using Onda;

var takvim = new OndaScheduler { Dock = DockStyle.Fill, View = OndaSchedulerView.Week, WorkWeek = true };

takvim.Resources.Add(new OndaResource("ayse", "Ayşe Demir", OndaScheduler.DefaultPalette[0]) { Subtitle = "Satış temsilcisi" });
takvim.Resources.Add(new OndaResource("mehmet", "Mehmet Kaya", OndaScheduler.DefaultPalette[1]) { Subtitle = "Saha teknisyeni" });

var pazartesi = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
takvim.Appointments.Add(new OndaAppointment(pazartesi.AddHours(10), pazartesi.AddHours(11), "Müşteri ziyareti", "ayse") { Subtitle = "Ege Yapı Malzemeleri" });
takvim.Appointments.Add(new OndaAppointment(pazartesi.AddDays(1).AddHours(14), pazartesi.AddDays(1).AddHours(16), "Kurulum", "mehmet") { Location = "Gebze depo" });

takvim.SlotSelected += (_, e) => Console.WriteLine($"Boş aralık: {e.Start:g} - {e.End:t}");
takvim.AppointmentChanging += (_, e) =>
{
    // Prevent moving to the weekend
    if (e.NewStart.DayOfWeek == DayOfWeek.Sunday) e.Cancel = true;
};
Controls.Add(takvim);
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Appointments` | `ObservableCollection<OndaAppointment>` | empty | The appointments. Adding, removing and clearing refresh the calendar. |
| `Resources` | `ObservableCollection<OndaResource>` | empty | The resources (staff, rooms). They become the rows of the resource view. |
| `View` | `OndaSchedulerView` | `Week` | `Day`, `Week`, `Month`, `Timeline`. |
| `Date` | `DateTime` | today | The visible date. The day, week or month that contains it is shown. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | First day of the week. |
| `WorkWeek` | `bool` | `false` | Shows only weekdays in the week view. |
| `DayStart` / `DayEnd` | `int` | `8` / `20` | First and last hour of the time grid. |
| `WorkStart` / `WorkEnd` | `int` | `9` / `18` | Working hours. The rest has a different background. |
| `SlotMinutes` | `int` | `30` | The slot that selecting, moving and resizing snap to (5–240 min). |
| `HourHeight` | `int` | `60` | Height of an hour in the Day and Week views. Changed with Ctrl+wheel. |
| `ShowHeader` | `bool` | `true` | Built-in header bar (Today, previous/next, view selector). |
| `ShowNowIndicator` | `bool` | `true` | Shows the "now" line on today. |
| `TimelineScale` | `OndaTimelineScale` | `Hours` | Horizontal scale of the resource view: `Hours` (a single day) or `Days`. |
| `TimelineDays` | `int` | `7` | How many days the `Days` scale shows (1–62). |
| `MonthMaxChips` | `int` | `3` | Maximum number of events shown per day in the month view. The rest become a "+N" link. |
| `SelectedAppointment` | `OndaAppointment?` | `null` | The selected appointment. |
| `VisibleRange` | `(DateTime Start, DateTime End)` | — | The visible range (end not included). Read-only. |
| `Culture` | `CultureInfo` | `tr-TR` | Culture for month and day names. |

The texts (`TodayText`, `DayViewText`, `WeekViewText`, `MonthViewText`, `TimelineViewText`, `AllDayText`, `MoreFormat`, `EmptyTitle`, `EmptyHint`, `UnassignedText`, `ResourceHeaderText` and so on) come from `OndaStrings` and can also be set one by one.

Methods: `GoToday()`, `Next()`, `Previous()`, `EnsureVisible(appointment)`, `ClearSlotSelection()`, `RefreshAppointments()`, `TryChangeAppointment(...)` and `TryDeleteAppointment(appointment)`. The last two raise the events and return `false` if cancelled. `OndaScheduler.DefaultPalette` gives eight category colours readable in both themes.

**OndaAppointment**

| Property | Type | Default | Description |
|---|---|---|---|
| `Start`, `End` | `DateTime` | — | Start and end (end not included). For an all-day event, midnight after its last day. |
| `Title` | `string` | `""` | Title. |
| `Subtitle` | `string?` | `null` | Second line (for example the customer name). |
| `Location` | `string?` | `null` | Location. Shown in place of the second line if there is none. |
| `Color` | `Color?` | `null` | Colour. If empty, the colour of the resource, and failing that the accent colour. |
| `ResourceId` | `object?` | `null` | Matches `OndaResource.Id`. |
| `AllDay` | `bool` | `false` | All-day event. |
| `IsReadOnly` | `bool` | `false` | The user cannot move, resize or delete it. |
| `Tag` | `object?` | `null` | Your own object. |

The calendar refreshes when the fields of an appointment change. Constructor: `new OndaAppointment(start, end, title, resourceId)`.

**OndaResource**

| Property | Type | Default | Description |
|---|---|---|---|
| `Id` | `object?` | — | Id. Matches the `ResourceId` of an appointment. |
| `Name` | `string` | `""` | Display name. |
| `Subtitle` | `string?` | `null` | Small text below the name (title, room type). |
| `Color` | `Color` | empty | Resource colour. The accent colour if empty. |
| `Image` | `Image?` | `null` | Small avatar. Initials are shown without one. |
| `Initials` | `string` | derived from the name | Initials on the avatar. |
| `Visible` | `bool` | `true` | If `false`, the resource and its appointments are hidden in every view (staff filter). |
| `Tag` | `object?` | `null` | Your own object. |

Constructor: `new OndaResource(id, name, color)`.

### Events

| Event | When |
|---|---|
| `SlotSelected` | An empty range was selected by dragging or double-clicking. Carries `Start`, `End`, `ResourceId`, `AllDay`. |
| `AppointmentChanging` | Before an appointment is moved or resized. `Cancel` prevents it; `NewStart`, `NewEnd` and `NewResourceId` can be changed. `Kind` says whether it is a move (`Move`) or a resize (`Resize`). |
| `AppointmentChanged` | The appointment was moved or resized. |
| `AppointmentActivated` | Double click or Enter. |
| `AppointmentDeleting` | Delete key. Unless `Cancel` is set the appointment is removed from the collection. |
| `SelectionChanged` | The selected appointment changed. |
| `ViewChanged` | The view changed. |
| `DateChanged` | The displayed date changed. |

### Keyboard

| Key | Action |
|---|---|
| Arrow keys (with an appointment selected) | Moves the appointment: ↑↓ one slot and ←→ one day in Day/Week, days and weeks in Month. In the resource view ↑↓ resource and ←→ time. |
| Shift + ↑↓ (Day/Week) or Shift + ←→ (Resource) | Changes the duration by moving the end. |
| ← / → (no appointment selected) | Previous / next period. |
| Space, Shift+Space | Selects the next / previous appointment. |
| Enter | Opens the selected appointment (`AppointmentActivated`). Without a selection it reports the selected empty range. |
| Delete | Deletes the selected appointment. |
| Esc | Cancels dragging; otherwise clears the selection. |
| T | Goes to today. |
| 1, 2, 3, 4 | Day, Week, Month, Resource view. |
| PageUp / PageDown | Scrolls the time grid. |

### Tips

- Apply conflict or leave rules in `AppointmentChanging`; the mouse, the keyboard and `TryChangeAppointment` all go through it. When adding a new appointment (after `SlotSelected`) make the same check yourself, because `Appointments.Add` raises no event.
- The layout refreshes by itself when a property of an `OndaAppointment` changes. If you changed something else (for example through an object in `Tag`), call `RefreshAppointments()`.
- For a staff filter turn off `Visible` on the resources; you do not need to delete appointments.
- For a multi-day resource view such as a hotel plan use `View = Timeline`, `TimelineScale = Days` and `TimelineDays = 14`.

---

## OndaKanban

A board that shows cards in columns side by side. You manage records with a status, such as requests, tasks or sales opportunities, by dragging them between columns.

![OndaKanban](../images/kanban-acik.png)

### Quick start

```csharp
using Onda;

var pano = new OndaKanban { Dock = DockStyle.Fill };
pano.Columns.Add(new OndaKanbanColumn("yeni", "Yeni", Color.FromArgb(120, 130, 148)));
pano.Columns.Add(new OndaKanbanColumn("onarim", "Onarımda", Color.FromArgb(140, 98, 198)) { WipLimit = 3 });
pano.Columns.Add(new OndaKanbanColumn("teslim", "Teslim edildi", Color.FromArgb(104, 120, 142)) { Collapsed = true });

pano.Cards.Add(new OndaKanbanCard("SRV-1021", "Dell OptiPlex 3080 açılmıyor", "yeni")
{
    Description = "Karaca Hukuk Bürosu · Güç ışığı yanıyor, görüntü yok",
    Assignee = "Murat Kaya",
    Priority = OndaKanbanPriority.Urgent,
    DueDate = DateTime.Today.AddDays(1),
    Tags = new[] { new OndaKanbanTag("Acil", Color.FromArgb(198, 80, 104)), new OndaKanbanTag("Kurumsal") },
});

pano.CardMoved += (_, e) => Console.WriteLine($"{e.Card.Id}: {e.FromColumnKey} -> {e.ToColumnKey}");
pano.CardMoveRejected += (_, e) => Console.WriteLine($"Reddedildi: {e.Reason}");
Controls.Add(pano);
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Columns` | `Collection<OndaKanbanColumn>` | empty | The columns (left to right). |
| `Cards` | `Collection<OndaKanbanCard>` | empty | All cards. `ColumnKey` decides which column a card is in. |
| `ColumnWidth` | `int` | `280` | Column width (160–800). |
| `ColumnSpacing` | `int` | `12` | Gap between columns (0–64). |
| `EnforceWipLimit` | `bool` | `true` | Cards from other columns cannot be dropped on a full WIP limit. |
| `SearchText` | `string` | `""` | Search. Ignores Turkish letter differences; every word must occur in the id, title, description, tags or assignee of the card. |
| `SearchDimsInsteadOfHides` | `bool` | `false` | If `true`, cards that do not match are dimmed instead of hidden. |
| `Filter` | `Func<OndaKanbanCard, bool>?` | `null` | Extra filter. Cards for which it returns `false` are hidden as in a search. |
| `SelectedCard` | `OndaKanbanCard?` | `null` | The selected card. |
| `VisibleCardCount` | `int` | — | Number of cards that pass the filter. Read-only. |

Column (`OndaKanbanColumn`): `Key`, `Title`, `Color`, `WipLimit` (0 = unlimited), `Collapsed`, `AllowDrop` (`true` by default; if `false` no card can be dropped from another column), `Tag`.

Card (`OndaKanbanCard`): `Id`, `Title`, `Description` (at most 2 lines), `Tags` (`OndaKanbanTag[]`; converts implicitly from text), `Assignee` (initials shown in the avatar), `AssigneeName`, `AssigneeColor`, `DueDate`, `Priority` (`Low`, `Normal`, `High`, `Urgent`; no mark for `Normal`), `ColumnKey`, `Order`, `Progress` (0–1, no bar if `null`), `CommentCount`, `AttachmentCount`, `Color` (left stripe), `Tag`.

Methods: `MoveCard(card, columnKey, index)` (`true` if moved), `GetColumnCards(key)`, `GetVisibleCards(key)`, `FindColumn(key)`, `EnsureVisible(card)` and `RefreshCards()`.

### Events

| Event | When |
|---|---|
| `AddCardRequested` | The "+" button in the column header was pressed. You add the card. |
| `ColumnMenuRequested` | The "…" menu of a column is opening. You can add items, or show your own menu with `Handled = true`. |
| `ColumnCollapsedChanged` | A column was collapsed or expanded. |
| `CardMoving` | Before a card is moved. Set `Cancel` for a business rule. Violations of the built-in rules do not come here. |
| `CardMoved` | A card was moved and the order renumbered. |
| `CardMoveRejected` | A move was rejected because of a locked column or a full WIP limit (`OndaKanbanRejectReason.ColumnLocked` / `WipLimit`). |
| `CardActivated` | A card was double-clicked or Enter was pressed. |
| `CardDeleting` | Delete was pressed. Unless `Cancel` is set the card is removed from the board. |
| `SelectedCardChanged` | The selected card changed. |

### Keyboard

| Key | Action |
|---|---|
| Arrow keys | Moves between cards and columns. |
| Ctrl + arrow keys | Moves the selected card (← → column, ↑ ↓ order). |
| Home / End | First / last card of the column. |
| Enter | `CardActivated`. |
| Delete | Deletes the card (`CardDeleting` can cancel). |
| Esc | Cancels dragging. |

### Tips

- To put a new card at the top set `Order = -1` and call `MoveCard(card, key, 0)`. The order is by `Order` and then by when it was added.
- Apply business rules such as "nothing moves back from Delivered" with `Cancel` in `CardMoving`. The WIP limit and `AllowDrop` are built-in rules, reported by `CardMoveRejected`.
- If you change card properties (such as tags) on the card, the board refreshes by itself. If your `Filter` depends on something outside, call `RefreshCards()` when that changes.
- The board draws the cards of each column virtually; hundreds of cards are no problem.

---

## OndaPivotGrid and OndaPivot

A pivot table with multi-level row and column headers, subtotals, grand totals, a heatmap and a drag-and-drop field panel. The `OndaPivot` engine does the calculation; `OndaPivotGrid` only draws and handles interaction.

![OndaPivotGrid](../images/pivot-acik.png)

### Quick start

```csharp
using Onda;

class Satis
{
    public DateTime Tarih { get; set; }
    public string Bolge { get; set; } = "";
    public string Sehir { get; set; } = "";
    public string Kategori { get; set; } = "";
    public int Adet { get; set; }
    public decimal Tutar { get; set; }
}

var bolge = new OndaPivotField<Satis>("Bolge", "Bölge", s => s.Bolge);
var sehir = new OndaPivotField<Satis>("Sehir", "Şehir", s => s.Sehir);
var ceyrek = new OndaPivotField<Satis>("Ceyrek", "Tarih (Çeyrek)", s => s.Tarih) { Group = OndaPivotGroup.Quarter };
var adet = new OndaPivotField<Satis>("Adet", "Adet", s => s.Adet);
var tutar = new OndaPivotField<Satis>("Tutar", "Tutar", s => s.Tutar) { Unit = OndaPivotUnit.Money };

var pivot = new OndaPivotGrid { Dock = DockStyle.Fill, HeatMap = true, ShowFieldPanel = true };
pivot.SetSource(satislar, new OndaPivotField[] { bolge, sehir, ceyrek, adet, tutar });

pivot.Definition.Rows.Add(bolge);
pivot.Definition.Rows.Add(sehir);
pivot.Definition.Columns.Add(ceyrek);
pivot.Definition.Values.Add(new OndaPivotValue(tutar));
pivot.Definition.Values.Add(new OndaPivotValue(adet, OndaPivotAggregate.Average) { Caption = "Ortalama adet" });
pivot.Recompute();

pivot.CellActivated += (_, e) => MessageBox.Show($"{e.Text}: {e.SourceRows.Count} satır");
```

When `Definition` changes call `Recompute()`. Read the result from `pivot.Result`. You can also use the engine without the control: `OndaPivot.Compute(source, definition)`.

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Definition` | `OndaPivotDefinition` | empty | Which field is where (see below). |
| `Fields` | `IList<OndaPivotField>` | empty | The available fields (the field list in the panel). |
| `HeatMap` | `bool` | `false` | Colours cells that are not subtotals or totals by value. |
| `ShowFieldPanel` | `bool` | `false` | Shows the field panel on the right. Drag fields to its areas to change the definition. |
| `Result` | `OndaPivotResult?` | `null` | The last calculated result. `null` if no measure is defined. |
| `CurrentLayout` | `OndaPivotLayout?` | `null` | The flat view currently drawn. |
| `Texts` | `OndaPivotGridTexts` | Turkish | Empty state, panel titles and menu texts. |

Methods: `SetSource<T>(source, fields)`, `Recompute()`, `ExpandAll()` and `CollapseAll()`.

**OndaPivotDefinition**

| Member | Description |
|---|---|
| `Rows` | Row fields. At most 3 levels (`MaxRowLevels`). |
| `Columns` | Column fields. At most 2 levels (`MaxColumnLevels`). |
| `Values` | Measures (`OndaPivotValue`). Without any the table is empty. |
| `Filters` | Filters (`OndaPivotFilter`: a field and the allowed keys). |
| `Collapsed` | Path keys of collapsed nodes. Kept when recalculating. |

**OndaPivotField**

| Property | Type | Default | Description |
|---|---|---|---|
| `Name` | `string` | — | Unique name. |
| `Caption` | `string` | `Name` | Name shown on screen. |
| `Group` | `OndaPivotGroup` | `None` | `None`, `Year`, `Quarter`, `Month`, `Day`, `Range`. Groups a date field by year, quarter, month or day, and a number field by a fixed range. |
| `RangeSize` | `decimal` | `1` | Width of the range for `Range` grouping. |
| `KeyText` | `Func<object?, string?>?` | `null` | Customises the key text. The default format is used if it returns `null`. |
| `SortBy` | `OndaPivotSortBy` | `Key` | Nodes are sorted by key (`Key`) or by the total of a measure (`Value`). |
| `SortDescending` | `bool` | `false` | Descending order. |
| `SortMeasure` | `int` | `0` | Index of the measure used when sorting by total. |
| `Unit` | `OndaPivotUnit` | `Number` | Default unit when a measure is made from this field (₺ for `Money`). |

**OndaPivotValue** (measure): `new OndaPivotValue(field, aggregation)`.

| Property | Type | Default | Description |
|---|---|---|---|
| `Aggregate` | `OndaPivotAggregate` | `Sum` | `Sum`, `Count`, `Average`, `Min`, `Max`, `DistinctCount`. |
| `ShowAs` | `OndaPivotShowAs` | `Value` | `Value`, `PercentOfRow`, `PercentOfColumn`, `PercentOfGrand` (shown as a percentage). |
| `Caption` | `string?` | `null` | Header. Generated if empty, such as "Total Amount". |
| `Unit` | `OndaPivotUnit` | from the field | Number or money. |
| `Decimals` | `int` | `-1` | Decimals. `-1` is automatic. |
| `Format` | `string?` | `null` | Custom .NET format string. If given, the unit and decimals are ignored. |

### Events

| Event | When |
|---|---|
| `CellActivated` | Double click or Enter on a cell (drill-down). Carries `Row`, `Column`, `Measure`, `Value`, `Text` and the source rows of the cell (`SourceRows`). |
| `DefinitionChanged` | The user changed the definition with the field panel, sorting or expanding/collapsing. |

### Keyboard

| Key | Action |
|---|---|
| Arrow keys, PageUp, PageDown | Moves the active cell. With Shift it extends the selection. |
| Home / End | Start / end of the row. With Ctrl, of the table. |
| Enter | Drills down (`CellActivated`). |
| Ctrl + Space | Opens / closes the field panel. |
| Ctrl + C | Copies the selection. |
| Ctrl + A | Selects all. |
| Esc | Reduces a multiple selection to one cell. |

Mouse: the arrow in a header expands and collapses the node; clicking a field header cycles the sorting: by key ascending, by key descending, by total descending, by total ascending, and again by key ascending.

### Tips

- To make several fields from one date field create new `OndaPivotField` objects with different `Name` and `Group` values (year, quarter, month).
- In the drill-down window `e.SourceRows` is calculated on first access; convert the rows to your own type with `Cast<Satis>()`.
- Field selectors (`Selector`) run at every calculation on large sources. Do not do heavy work in them; put ready values in the source.
- The heatmap does not colour subtotal and grand total cells. Its colours change with the theme.

---

## OndaDashboard

A dashboard made of tiles that are dragged by their title and resized from the corner. The content of a tile can be any control (chart, KPI card, grid).

![OndaDashboard](../images/tiles-acik.png)

### Quick start

```csharp
using Onda;

var pano = new OndaDashboard { Dock = DockStyle.Fill, Columns = 12, RowHeight = 72 };

pano.Tiles.Add(new OndaDashboardTile("satis", "Bugünkü satış")
{
    Col = 0, Row = 0, ColSpan = 4, RowSpan = 2, MinColSpan = 2, MinRowSpan = 2,
    Content = new OndaStatCard { Title = "Bugünkü satış", Prefix = "₺", Value = 184_250, Delta = 12.4 },
});
pano.Tiles.Add(new OndaDashboardTile("fatura", "Son faturalar")
{
    Col = 4, Row = 0, ColSpan = 8, RowSpan = 4, MinColSpan = 4, MinRowSpan = 3,
    Content = new OndaGrid { ShowFilterRow = false },
});

// Save the layout and load it next time
var dosya = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Uygulamam", "pano.txt");
if (File.Exists(dosya)) pano.LoadLayout(File.ReadAllText(dosya));
pano.LayoutChanged += (_, _) =>
{
    Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
    File.WriteAllText(dosya, pano.SaveLayout());
};
Controls.Add(pano);
```

`LoadLayout` does not raise `LayoutChanged`. It returns `false` if the text is invalid.

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Columns` | `int` | `12` | Number of grid columns (1–24). |
| `RowHeight` | `int` | `72` | Height of a grid row (logical pixels). |
| `TileGap` | `int` | `12` | Gap between tiles. |
| `Locked` | `bool` | `false` | Tiles cannot be moved, resized or removed. |
| `Responsive` | `bool` | `true` | In a narrow window the number of columns drops (12 → 6 → 1). The layout cannot be edited in the reduced view. |
| `MediumBreakpoint` | `int` | `880` | Below this width the columns are halved. |
| `SmallBreakpoint` | `int` | `520` | Below this width there is a single column. |
| `Tiles` | `OndaDashboardTileCollection` | empty | The tiles. Access by id: `pano.Tiles["satis"]`. |
| `HiddenTiles` | `IEnumerable<OndaDashboardTile>` | — | Removed (hidden) tiles. |
| `SelectedTile` | `OndaDashboardTile?` | `null` | The selected tile. |
| `FullscreenTile` | `OndaDashboardTile?` | — | The tile in full screen. |
| `EffectiveColumns` | `int` | — | Number of columns in use now. |

**OndaDashboardTile**

| Property | Type | Default | Description |
|---|---|---|---|
| `Id` | `string` | empty (generated when added) | Permanent id. Save/load matches tiles by it. It does not change once added to the board. |
| `Title`, `Icon` | `string` | `""` | Title and icon glyph. |
| `Col`, `Row` | `int` | `0` | Left column and top row (from 0). |
| `ColSpan`, `RowSpan` | `int` | `1` | Width (columns) and height (rows). |
| `MinColSpan`, `MinRowSpan` | `int` | `1` | Smallest values allowed when resizing. |
| `Content` | `Control?` | `null` | The control shown in the body. The board owns it and disposes it. |
| `Visible` | `bool` | `true` | `false` removes the tile; `true` brings it back. |
| `AllowRemove` | `bool` | `true` | Whether "Remove" in the menu is available. |
| `Tag` | `object?` | `null` | Your own object. |

Methods: `MoveTile`, `ResizeTile`, `ShowTile`, `HideTile`, `EnterFullscreen`, `ExitFullscreen`, `ShowMenu`, `CloseMenu`, `SaveLayout()` and `LoadLayout(string?)`.

### Events

| Event | When |
|---|---|
| `LayoutChanged` | The user (or `MoveTile`, `ResizeTile`, `ShowTile`, `HideTile`) changed the layout. Raised once when dragging ends; not by `LoadLayout`. |
| `TileRefreshRequested` | "Refresh" was chosen in the tile menu. The tile's own `RefreshRequested` event is raised too. |
| `TileRemoved` | A tile was removed (hidden). |
| `TileMenuOpening` | The tile menu is opening. You can add items to `e.Menu` or set `Cancel`. |
| `FullscreenChanged` | Full screen was entered or left. |
| `SelectedTileChanged` | The selected tile changed. |

### Keyboard

| Key | Action |
|---|---|
| Arrow keys | Selects the nearest tile. |
| Ctrl + arrow keys | Moves the selected tile. |
| Ctrl + Shift + arrow keys | Resizes the selected tile. |
| Home / End | First / last tile. |
| Enter | Full screen on / off. |
| Menu key or Shift + F10 | Tile menu. |
| Delete | Removes the tile. |
| Esc | Cancels dragging or leaves full screen. |

### Tips

- Keep tile `Id` values fixed. A saved layout is matched by them; a tile not in the saved layout is added at the bottom, and unknown ids are ignored.
- To bring back a removed tile build a menu from `HiddenTiles` and call `ShowTile`.
- Give the tile content a transparent background; the board draws the card.
- For a "Reset layout" button keep the value of `SaveLayout()` right after adding the tiles and restore it with `LoadLayout`.

---

## OndaGantt

A project chart with a task tree on the left and a time axis by day, week or month on the right. You move bars by dragging, change the duration from the edge and the progress with the handle below. Dependent tasks are pushed forward automatically.

![OndaGantt](../images/gantt-acik.png)

### Quick start

```csharp
using Onda;

var cizelge = new OndaGantt { Dock = DockStyle.Fill, TimeScale = OndaGanttScale.Week };

var baslangic = new DateTime(2026, 3, 2); // Monday
var analiz = new OndaGanttTask("Hazırlık ve analiz", baslangic, 1);

var toplanti = OndaGanttTask.Milestone("Proje başlangıç toplantısı", baslangic);
var surec = new OndaGanttTask("Mevcut süreç analizi", baslangic.AddDays(1), 7) { Assignee = "Ayşe Demir", Progress = 1 };
var gereksinim = new OndaGanttTask("Gereksinim toplantıları", baslangic.AddDays(8), 9) { Assignee = "Mehmet Kaya", Progress = 0.4 };

analiz.AddChild(toplanti);
analiz.AddChild(surec);
analiz.AddChild(gereksinim);
surec.AddPredecessor(toplanti);
gereksinim.AddPredecessor(surec);

cizelge.Tasks.Add(analiz);

cizelge.TaskChanged += (_, e) =>
    Console.WriteLine($"{e.Task.Name}: {e.Change}, ileri itilen: {e.Affected.Count}");
Controls.Add(cizelge);
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Tasks` | `ObservableCollection<OndaGanttTask>` | empty | The root tasks. Subtasks come through `Children`. |
| `TimeScale` | `OndaGanttScale` | `Day` | `Day`, `Week`, `Month`. Choosing one sets the day width to its default. |
| `DayWidth` | `float` | `36` | Width of a day in logical pixels. Changed with Ctrl+wheel. |
| `AutoSchedule` | `bool` | `true` | When a task is moved or extended, pushes its dependent tasks forward. |
| `AllowEdit` | `bool` | `true` | Bars can be edited by dragging. |
| `ShowToolbar` | `bool` | `true` | The toolbar at the top (scale selector, Today, zoom, summary). |
| `ShowDependencies` | `bool` | `true` | Draws the dependency arrows. |
| `RowHeight` | `int` | `36` | Row height (28–64). |
| `ListWidth` | `int` | `440` | Width of the task list on the left (180–1200). The splitter can be dragged too. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | First day of the week. |
| `WeekendDays` | `DayOfWeek[]` | Saturday, Sunday | Days that are shaded and not counted as working days. |
| `SelectedTask` | `OndaGanttTask?` | `null` | The selected task. |

Methods: `ExpandAll()`, `CollapseAll()`, `ScrollToTask(task)`, `ScrollToToday()` and `RefreshTasks()`.

**OndaGanttTask**

| Member | Description |
|---|---|
| `new OndaGanttTask(ad, başlangıç, gün)` | A task that lasts a given number of days from its start. Can also be created with a start and end date. |
| `OndaGanttTask.Milestone(ad, gün)` | A one-day milestone (diamond). |
| `Id`, `Name`, `Assignee`, `BarColor`, `Tag` | Id, name, assignee, bar colour (from the palette by parent task if empty), your own object. |
| `Start`, `End`, `LastDay`, `Duration` | Dates. **`End` is not included:** a task from 1 to 5 December lasts 4 days. |
| `Progress` | Completion, 0–1. |
| `IsMilestone`, `IsExpanded` | Whether it is a milestone, and whether a parent task is expanded. |
| `Parent`, `Children`, `Predecessors` | Parent task, subtasks, tasks that must finish first. |
| `IsSummary`, `Depth` | Whether it is a parent task, and its depth in the tree. |
| `AddChild`, `RemoveChild` | Adds / removes a subtask. A task with subtasks becomes a parent task. |
| `AddPredecessor`, `RemovePredecessor` | Finish → start dependency. Returns `false` for a cycle or a related task. |
| `Shift(gün)` | Shifts the task (for a parent, its leaf subtasks). |

**Parent task:** the `Start`, `End` and `Progress` of a task with subtasks are calculated from them (progress is the average weighted by duration). Setting these properties is ignored; use `Shift` to move it.

### Events

| Event | When |
|---|---|
| `TaskChanging` | Before a task is moved, resized or its progress changes. `Cancel` prevents it; `NewStart`, `NewEnd` and `NewProgress` can be changed. `Change` gives the kind of edit (`Moved`, `Resized`, `Progress`). |
| `TaskChanged` | A task was moved, or its duration or progress changed. `Affected` lists the tasks pushed forward by dependencies. |
| `TaskActivated` | Double click or Enter. |
| `SelectionChanged` | The selected task changed. |
| `TimeScaleChanged` | The scale changed. |

### Keyboard

| Key | Action |
|---|---|
| ↑ ↓, Home, End, PageUp, PageDown | Selects a task row. |
| ← | Collapses a parent task; if collapsed or a subtask, goes to the parent. |
| → | Expands a parent task; if expanded, goes to the first subtask. |
| Ctrl + ← / → | Moves the task one day back / forward. |
| Ctrl + Shift + ← / → | Changes the duration by moving the end by one day. |
| Space | Expands / collapses a parent task. |
| Enter | `TaskActivated`. |
| T | Goes to today. |
| + / − | Zooms in / out. |
| Esc | Cancels dragging. |

### Tips

- For projects with many tasks start with `TimeScale = Week`; 25–30 tasks are visible at a glance.
- Check the result of `AddPredecessor` when building dependencies. One that would create a cycle is rejected silently (`false`).
- For bulk changes (such as an import) prepare the tasks first and then add them to `Tasks`. Every property change refreshes the chart.
- Do not set the dates of a parent task directly; it is ignored. Use the subtasks or `Shift`.

---

## OndaChart and OndaStatCard

`OndaChart` is a line, area and column chart with a growing animation at the start and a value balloon on hover. `OndaStatCard` is a KPI card with a counting value, a percentage change and a small chart.

![OndaChart and OndaStatCard](../images/dash-acik.png)

### Quick start

```csharp
using Onda;

var kart = new OndaStatCard
{
    Title = "Bugünkü satış", Prefix = "₺", Value = 184_250, Delta = 12.4,
    Sparkline = new double[] { 12, 15, 13, 18, 17, 21, 19, 24, 23, 28 },
};

var iade = new OndaStatCard
{
    Title = "İade oranı", Prefix = "%", Value = 2.1m, Decimals = 1,
    Delta = -0.6, InverseDelta = true, IconColor = Color.FromArgb(245, 158, 11),
};

var grafik = new OndaChart { Title = "Aylık satış", Subtitle = "2025 ile 2026 karşılaştırması (₺)", ChartType = OndaChartType.Area };
grafik.Labels = new[] { "Oca", "Şub", "Mar", "Nis", "May", "Haz" };
grafik.Series.Add(new OndaSeries("2025", new double[] { 1.2e6, 1.4e6, 1.3e6, 1.8e6, 2.0e6, 2.2e6 }, Color.FromArgb(148, 163, 184)));
grafik.Series.Add(new OndaSeries("2026", new double[] { 1.5e6, 1.7e6, 1.9e6, 2.4e6, 2.6e6, 3.1e6 }));
```

### Main properties

**OndaChart**

| Property | Type | Default | Description |
|---|---|---|---|
| `ChartType` | `OndaChartType` | `Area` | `Line`, `Area`, `Bar`. |
| `Title`, `Subtitle` | `string` | `""` | Title and subtitle. |
| `Labels` | `string[]` | empty | Labels of the X axis. |
| `Series` | `List<OndaSeries>` | empty | The series: `new OndaSeries(name, values, color)`. Without a colour one is chosen from the palette. |
| `ShowLegend` | `bool` | `true` | Legend. |
| `ShowCard` | `bool` | `true` | Card background and border. |
| `ValueFormat` | `Func<double, string>` | `OndaChart.Compact` | Value format of the axis and balloon. The default is in the "1,2 Mn" / "350 B" style. |

Method: `Replay()` plays the growing animation again.

**OndaStatCard**

| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Title. |
| `Icon`, `IconColor` | `string`, `Color` | `""`, accent colour | Icon glyph and its colour. |
| `Value` | `decimal` | `0` | The value. Counts up at the start. |
| `Prefix`, `Suffix` | `string` | `""` | Before and after the value (for example "₺", "%"). |
| `Decimals` | `int` | `0` | Decimals. |
| `Delta` | `double?` | `null` | Percentage change (for example `12.4`, `-3.1`). Not shown if `null`. |
| `DeltaText` | `string` | `"geçen aya göre"` | Description next to the change badge. |
| `InverseDelta` | `bool` | `false` | `true` if an increase is bad (returns, errors); the colours are reversed. |
| `Sparkline` | `double[]?` | `null` | Values of the small trend chart. |

Method: `Replay()` plays the counting animation again.

### Tips

- Format large numbers with `ValueFormat` instead of dividing them. For counts `v => v.ToString("N0")` is enough.
- For a currency use `Prefix = "₺"` on `OndaStatCard` and `ValueFormat` on the chart.
- Both controls draw their own card background. To put a chart inside another card set `OndaChart.ShowCard = false`.
- To collect several cards and charts on one screen place them in [OndaDashboard](#ondadashboard) tiles.

---

## OndaReportDesigner
A designer for invoices, delivery notes, quotes and list reports. Tools and data fields are on the left, the page with millimetre rulers in the middle and the properties on the right. Fields are dragged onto the page, items snap to each other, and every action can be undone. You can also open it to your end users, who then edit their own invoice template.

### Quick start
```csharp
using Onda;

// Design: start from the ready-made invoice template and let it be edited in the window
var rapor = OndaReport.InvoiceTemplate();
if (OndaReportDesigner.ShowDialog(this, rapor, fatura.Kalemler, fatura))
    rapor.Save("fatura.ondarpt");          // a JSON file

// Printing: without the designer
OndaReport.Load("fatura.ondarpt").Preview(this, fatura.Kalemler, fatura);
```

The first argument is the rows (`IEnumerable` or `DataTable`) and the second the header object: fields not found in a row (invoice number, customer) are looked up there.

### Bands
A page is printed from top to bottom in this order: report header, page header, group header, row, group footer, report footer, page footer. Group bands appear if `GroupField` is set.

### Expressions
| Expression | Result |
|---|---|
| `[Musteri]`, `[Fiyat:N2]` | The value of the field; what follows the colon is the format. |
| `{Sum:Tutar}`, `{Avg:…}`, `{Min:…}`, `{Max:…}`, `{Count}` | The total in the scope of the band: of the group in a group footer, of the whole report in the report footer. |
| `{RunSum:Tutar}` | Running total up to that row (carried forward). |
| `{Words:Sum:Tutar}` | The amount written out in Turkish words. |
| `{Row}`, `{Page}`, `{Pages}`, `{Date}`, `{Time}` | Row and page number, print date and time. |

### Main members
| Member | Description |
|---|---|
| `Report` | The report being edited. |
| `DataSource`, `HeaderData` | Sample data that fills the field list and is used in the preview. |
| `IsDirty`, `Save()`, `SaveAs()`, `OpenFile()` | File operations; the extension is `.ondarpt`. |
| `SaveRequested` | For saving it yourself (for example to a database); set `e.Handled = true`. |
| `OndaReport.CreateDocument(veri, başlık)` | An `OndaPrintDocument` ready to print. |
| `OndaReport.ToJson()`, `FromJson(metin)` | For storing the report as text. |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+S`, `Ctrl+Shift+S`, `Ctrl+O` | Save, save as, open. |
| `Ctrl+P` | Preview. |
| `Ctrl+Z`, `Ctrl+Y` | Undo, redo. |
| `Ctrl+C`, `Ctrl+X`, `Ctrl+V`, `Ctrl+D`, `Ctrl+A` | Copy, cut, paste, duplicate, select all. |
| `Ctrl++`, `Ctrl+-`, `Ctrl+0` | Zoom in, zoom out, actual size. |

Limits: grouping has a single level; there are no barcode, chart or subreport items.

---

## OndaGrid: grouping and Excel

The Pro build adds grouping by a column and exporting the visible data to an xlsx file to the grid (OndaGrid). These members do not exist in the open version.

![OndaGrid grouping](../images/prod-acik.png)

### Quick start

```csharp
using Onda;

var tablo = new OndaGrid { Dock = DockStyle.Fill };
var kategori = new OndaGridColumn("Category", "Kategori", 120, OndaColumnKind.Badge) { ReadOnly = true };
tablo.Columns.Add(new OndaGridColumn("Name", "Ürün", 220));
tablo.Columns.Add(kategori);
tablo.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number) { ShowTotal = true });
tablo.Columns.Add(new OndaGridColumn("StockValue", "Stok değeri", 160, OndaColumnKind.Money) { ShowTotal = true });
tablo.DataSource = urunler;

tablo.GroupBy(kategori);                 // GroupBy(null) removes the grouping
tablo.CollapseAll();
tablo.ExpandAll();

tablo.ExportExcel(@"C:\Raporlar\urunler.xlsx", "Ürünler");
// or with the save dialog:
string? yol = tablo.ExportExcelWithDialog("Urunler");
```

### Main properties

| Member | Description |
|---|---|
| `GroupBy(OndaGridColumn? kolon)` | Groups by a column (`null` removes it). Groups are sorted by the column value; empty values are collected under `OndaStrings.Current.EmptyGroup` ("(Empty)"). Clicking a group header collapses or expands it. |
| `GroupColumn` | The current grouping column (`null` if none). |
| `ExpandAll()` / `CollapseAll()` | Expands / collapses all groups. |
| `ExportExcel(yol, sayfaAdı)` | Writes the visible rows and columns (with filter and sorting) to an xlsx file. Without a sheet name `OndaStrings.Current.SheetName` is used. |
| `ExportExcelWithDialog(dosyaAdı)` | Opens the save dialog, writes the file and opens it. Returns the saved path, or `null` if cancelled. The default file name is `fileName_yyyyMMdd_HHmm.xlsx`. |

The group header row shows the group name, the number of records and the group totals of columns with `ShowTotal = true`.

### Tips

- Group totals need `ShowTotal = true` on the columns. The same setting also turns on the grand total below the grid.
- Grouping works on the current filter and sorting of the grid. `ExportExcel` writes the same view, so if the user has applied a filter the exported file is the filtered data.
- `ExportExcelWithDialog` opens the file in the default application. On a server or without a desktop use `ExportExcel`.
- In code you group with the column object; keep the column in a variable when adding it with `Columns.Add`.

---

[← Guide contents](README.md)
