# Ready-made list and record form

For a record list (customers, products, accounts) the repeated work is always the same: a search box, New / Edit / Delete buttons, a grid and an edit window. `OndaListView` and `OndaEditForm<T>` provide this skeleton ready-made; you only write the columns, the fields and the save code. `OndaValidate` performs validation across a whole form.

Contents:

- [OndaListView](#ondalistview)
- [OndaEditForm](#ondaeditform)
- [OndaFormLayout](#ondaformlayout)
- [OndaValidate](#ondavalidate)

## OndaListView

A ready-made list screen with a title, a search box, New / Edit / Delete buttons (and Excel in Pro) and an [OndaGrid](grid.md) below them. A double click and `Enter` raise the edit event; a confirmation is asked before deleting. Columns are defined through the `Grid` property.

![OndaListView and OndaEditForm](../images/crud-acik.png)

### Quick start

```csharp
using Onda;

var list = new OndaListView { Dock = DockStyle.Fill, Title = "Products", ExcelFileName = "Products" };
var g = list.Grid;
g.Columns.Add(new OndaGridColumn("Code", "Code", 90));
g.Columns.Add(new OndaGridColumn("Name", "Product name", 300) { Fill = true });
g.Columns.Add(new OndaGridColumn("Category", "Category", 130, OndaColumnKind.Badge));
g.Columns.Add(new OndaGridColumn("Price", "Unit price", 140, OndaColumnKind.Money));
g.Columns.Add(new OndaGridColumn("Stock", "Stock", 90, OndaColumnKind.Number));

list.DataSource = products;                              // List<Product>
list.NewRequested += (_, _) => CreateProduct();
list.EditRequested += (_, e) => EditProduct((Product)e.Item);
list.DeleteRequested += (_, e) => products.Remove((Product)e.Item);   // raised after confirmation
Controls.Add(list);
```

The `DeleteRequested` event removes the record from the source; the list then calls `RefreshData()` by itself and moves the selection to a nearby row. Refreshing the list after New and Edit is your job: `list.Grid.RefreshData(); list.SelectedItem = record;`

### Key properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Grid` | `OndaGrid` | - | The grid underneath; define the columns here. |
| `DataSource` | `object?` | `null` | Shortcut for the grid's data source. |
| `SelectedItem` | `object?` | `null` | The selected record. |
| `Title` | `string` | `""` | Title; if empty, the title row is not shown. |
| `SearchPlaceholder` | `string` | `OndaStrings.SearchPlaceholder` | Search box hint. |
| `ConfirmDelete` | `bool` | `true` | Asks for confirmation before deleting. |
| `DeleteMessage` | `string` | `OndaStrings.DeleteConfirm` | Delete confirmation text. |
| `DeleteTitle` | `string` | `OndaStrings.DeleteConfirmTitle` | Delete confirmation title. |
| `ExcelFileName` | `string` | `OndaStrings.ListFileName` ("Liste", Turkish for "List") | Default name of the Excel file (Pro only). |
| `NewButton`, `EditButton`, `DeleteButton`, `SearchBox` | - | - | Access to the inner controls for adjusting text and behavior. |

Methods: `PerformNew()`, `PerformEdit()`, `PerformDelete()`. They raise the event from code as if the button had been pressed; `PerformEdit` and `PerformDelete` do nothing if there is no selection.

### Events

| Event | When |
|---|---|
| `NewRequested` | When the "New" button is clicked or `Ctrl+N` is pressed. |
| `EditRequested` | On double click, `Enter` or "Edit"; `OndaRowEventArgs` provides `Item` and `Index`. |
| `DeleteRequested` | On "Delete" or `Delete`, after the user confirms. Removing the record from the source is up to the event handler. |

### Keyboard

| Key | Action |
|---|---|
| `Ctrl+N` | New record. |
| `Enter` / double click | Edit the selected record. |
| `Delete` | Delete the selected record (when the grid's `AllowEdit` is off). |
| `Ctrl+E` | Export to Excel (Pro only). |

### Excel (with Onda Pro)

In the Onda Pro build a fourth "Excel" button appears. It saves the visible rows of the grid (with filter and search applied) as `.xlsx` and shows a success notification. In the open-core build the button is hidden and does not take part in the layout.

### Tips

- If you set `ConfirmDelete = false`, deleting runs without confirmation; keep the confirmation on for operations that cannot be undone.
- When `Title` is left empty, the search box is placed on the same row as the buttons; on narrow forms this layout saves space.
- Other grid features (`AllowRowReorder`, `FrozenColumnCount`, `RowTint`) are available through `list.Grid`; see the [Grid](grid.md) page for details.
- The built-in button texts and the confirmation text are translated together through `OndaStrings`.

## OndaEditForm

`OndaEditForm<T>` is a ready-made window for editing a single record (derived from `OndaForm`): fields are bound to object properties with `Bind`, changes are tracked, values are validated on Save and then written to the object. On Discard the object is not touched. Because nothing is written to the edited object until Save, an existing record that the user cancels leaves no partial changes in the list.

### Quick start

```csharp
using Onda;

bool EditProduct(Product p, bool isNew) =>
    OndaEditForm<Product>.Edit(FindForm(), p, isNew ? "New product" : $"Product card  •  {p.Code}", f =>
    {
        var category = new OndaComboBox { Label = "Category", Required = true };
        foreach (var c in categories) category.Items.Add(c);

        f.AddRow(f.Bind(new OndaTextBox { Label = "Product name", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
        f.AddRow(
            f.Bind(new OndaTextBox { Label = "Product code", ReadOnly = true }, x => x.Code, (x, v) => x.Code = v ?? ""),
            f.Bind(category, x => x.Category, (x, v) => x.Category = v ?? ""));
        f.AddRow(
            f.Bind(new OndaTextBox { Label = "Unit price", Kind = OndaInputKind.Money, Required = true }, x => (decimal?)x.Price, (x, v) => x.Price = v ?? 0),
            f.Bind(new OndaTextBox { Label = "Stock", Kind = OndaInputKind.Integer, Suffix = "pcs" }, x => (decimal?)x.Stock, (x, v) => x.Stock = (int)(v ?? 0)));
        f.AddRow(f.Bind(new OndaSwitch { Text = "On sale" }, x => x.Active, (x, v) => x.Active = v));
    }, isNew);
```

`Edit(owner, item, title, build, isNew)` builds the window and shows it modally; it returns `true` if Save was pressed. `Bind` and `AddRow` are called inside `build`. If you want more control, you can create it with `new OndaEditForm<T>(item, isNew)` and call `ShowDialog`.

### Binding fields (Bind)

`Bind` returns the control, so it can be used directly inside `AddRow(...)`. There is an overload for each control type:

| Control | Read / write type | Note |
|---|---|---|
| `OndaTextBox` | `Func<T, string?>` / `Action<T, string?>` | The value written is `CleanText` (stripped of mask and separators). |
| `OndaTextBox` (numeric) | `Func<T, decimal?>` / `Action<T, decimal?>` | For the `Money`, `Decimal` and `Integer` kinds; empty or invalid text becomes `null`. |
| `OndaDatePicker` | `DateTime?` | |
| `OndaCheckBox`, `OndaSwitch`, `OndaRadio` | `bool` | |
| `OndaComboBox`, `OndaLookup` | The selected object (`SelectedItem`) | The value type must be a class. |

At bind time the value is read from the object and stored as the "initial value". If the property is an `int` and the field is numeric, write the conversion `(decimal?)x.Stock` when reading and `(int)(v ?? 0)` when writing (as in the example above).

### Row layout

`AddRow(params Control[])` places controls in one row with equal widths. The window height is adjusted to the rows automatically (`AutoHeight`, on by default, never exceeding the screen height). A control passed to `AddRow` does not have to be bound: an unbound control can also be added for display only.

### Dirty tracking and the unsaved-changes warning

- `IsDirty`: `true` if a field differs from its initial value at bind time.
- A "•" is appended to the title while there are changes.
- If the user presses Discard, the close button or `Esc` while there are changes, a confirmation is asked using `UnsavedMessage` (default "Kaydedilmemiş değişiklikler var. Çıkılsın mı?", Turkish for "There are unsaved changes. Exit?"). If the user answers yes, the window closes and nothing is written to the object.
- `Reload()` reloads the fields from the object's current values and resets the dirty state.

### Validation and saving

Save (`Ctrl+S`) follows this sequence:

1. All fields are validated with `OndaValidate.All(this)`; if any field is invalid, an error notification is shown, the first invalid field is focused and the window stays open.
2. The `Saving` event is raised. You can stop the save with `e.Cancel = true` (for example if writing to the server fails).
3. Field values are written to the object and the window closes with `DialogResult.OK`.

```csharp
using var f = new OndaEditForm<Customer>(customer, isNew: true) { Title = "New customer" };
f.AddRow(f.Bind(new OndaTextBox { Label = "Company name", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
f.AddRow(f.Bind(new OndaTextBox { Label = "VKN", Kind = OndaInputKind.Vkn }, x => x.TaxNo, (x, v) => x.TaxNo = v ?? ""));
f.Saving += (_, e) =>
{
    if (repository.Exists(customer.TaxNo)) { OndaToast.Warning("This VKN is already registered."); e.Cancel = true; }
};
if (f.ShowDialog(this) == DialogResult.OK)
    repository.Save(customer);
```

### Key properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Item` | `T` | - | The object being edited; fields are not written to it until Save. |
| `IsNew` | `bool` | from the constructor | New-record flag (for title/texts; it does not change the logic). |
| `Title` | `string` | `""` | Window title; a "•" is appended while there are changes. |
| `IsDirty` | `bool` | - | Whether a field differs from its initial value. |
| `AutoHeight` | `bool` | `true` | Fits the height to the rows. |
| `UnsavedMessage` | `string` | `OndaStrings.UnsavedChanges` | Exit confirmation text. |
| `SaveButton` | `OndaButton` | - | The Save button (for adjusting text/shortcut). |
| `DiscardButton` | `OndaButton` | - | The Discard button. |

### Events

| Event | When |
|---|---|
| `Saving` | After validation passes and before the values are written to the object; can be stopped with `CancelEventArgs.Cancel`. |

### Keyboard

| Key | Action |
|---|---|
| `Ctrl+S` | Save. |
| `Esc` | Close (asks for confirmation if there are changes). |
| `Enter` | Moves to the next field (`OndaInputBase.EnterMovesNext`, on by default). |

### Tips

- The edit window locks its size (`Resizable = false`); on cards with many fields, split them into two columns with `AddRow`.
- When the window opens, focus goes to the first input field that is not `ReadOnly`; read-only fields such as codes are skipped for that reason.
- Because the form writes to the object on Save instead of modifying it directly, it is safe to pass the same object that is in a `List<T>`. Remember to refresh the list afterwards with `RefreshData()`.
- The `Edit` method disposes the window with `using`; if you create it by hand, write `using var f = new ...`.

## OndaFormLayout

`OndaFormLayout` builds a tidy form screen from label + field pairs without aligning them by hand. Fields are laid out in `Columns` columns, left to right and top to bottom; if the width is not enough for `MinColumnWidth` (default 260), the number of columns is reduced automatically. Labels are to the left of the field by default, and all labels in the same column have the width of the longest label (capped by `MaxLabelWidth`; a label that does not fit is shortened with an ellipsis, and the full text appears on hover). If the content overflows, the panel scrolls vertically.

```csharp
var form = new OndaFormLayout { Columns = 2, Dock = DockStyle.Fill };

form.AddGroup("Identity");
form.AddField("First name", new OndaTextBox(), required: true);
form.AddField("Last name", new OndaTextBox(), required: true);
form.AddField("National ID (TCKN)", new OndaTextBox { Kind = OndaInputKind.Tckn }, required: true, hint: "11 digits");
form.AddField("Date of birth", new OndaDatePicker());

form.AddGroup("Contact").Collapsible = true;
form.AddField("Phone", new OndaTextBox { Kind = OndaInputKind.Phone });
form.AddField("Email", new OndaTextBox { Kind = OndaInputKind.Email });
form.AddField("Address", new OndaTextBox(), span: 2);          // spans two columns

form.EndGroup();
form.AddSeparator();
form.AddButtons(new OndaButton { Text = "Save" }, new OndaButton { Text = "Discard", Kind = OndaButtonKind.Secondary });

if (!form.ValidateAll()) return;                               // fills in the errors, focuses the first invalid field
```

Methods for adding items:

| Method | Description |
|---|---|
| `AddField(label, editor, span, required, hint)` | A labeled field. It spans `span` columns; `required` draws a red `*` on the label and also makes the editor required if it is an input control; `hint` puts small faded text below the field. Returns an `OndaFormItem`. |
| `AddGroup(title)` | A full-width group with a title (thin line + title). Following fields go into this group; `EndGroup()` or a new group ends it. If `Collapsible` is on, clicking the title collapses the group's fields (`Collapsed`). |
| `AddSeparator()`, `AddSpacer()` | A full-width thin line / an empty gap. |
| `AddRow(...)` | Places controls in a full-width row, sharing the width equally. |
| `AddButtons(...)` | Places controls (such as Save/Discard) right-aligned at their own widths. |

On an `OndaFormItem` you can change `Visible` (false: the field takes no space and the layout reflows), `Error` (written under the field in the error color; assigning an empty value clears it), `Hint`, `Span`, `Required` and `Label`. The tallest field determines the row height; a tall field (for example a multi-line note box) enlarges the row, and the fields next to it are aligned to the top.

`LabelPosition = OndaLabelPosition.Top` moves the labels above the fields. Clicking a label focuses the field; the tab order is set automatically in the order of insertion. `ContentPadding` is the inner margin.

Notes:

- The own `Label` value of input controls given as editors, such as `OndaTextBox`, `OndaDatePicker` and `OndaLookup`, is cleared (the layout draws the label). The hint and error message appear in the control's own bottom line; for other controls (for example `OndaSwitch`) the layout writes them under the field itself.
- `ValidateAll()` validates `OndaInputBase` descendants and `OndaMentionBox` editors, fills in the `Error` value of invalid ones, and for the first invalid field in a collapsed group, expands the group and focuses the field. It returns `true` if everything is valid.

## OndaValidate

`OndaValidate` is a static class that offers both validations specific to Turkey (TCKN, VKN, IBAN, phone, email) and form-wide validation. The rules themselves live in the UI-independent `OndaRules` class (in `Onda.Core`); `OndaValidate` delegates to them under the same names.

For readers outside Turkey: TCKN is the Turkish national identity number (11 digits, with two check digits) and VKN is the Turkish tax identification number (10 digits, with a check digit). IBAN and email are international formats; phone validation follows Turkish numbering.

### Form-wide validation

`OndaValidate.All(root)` validates all Onda input fields (`OndaInputBase` descendants) inside the container. Disabled fields are skipped; fields on hidden tabs are also checked. Invalid fields show their error text, an empty required field shakes, and the first invalid field is focused. It returns `true` if everything is valid.

```csharp
saveButton.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;      // focuses the first invalid field
    Save();
};

// If you want to use the first invalid field yourself
if (!OndaValidate.All(panel, out OndaInputBase? first))
    OndaToast.Warning($"Missing field: {first?.Label}");
```

Each field is validated against the following: if `Required = true` it cannot be empty; the `OndaTextBox.Kind` value (`Tckn`, `Vkn`, `Iban`, `Phone`, `Email`, `Integer`, `Decimal`, `Money`) performs the kind-specific check; for an extra rule, assign `e.Error` in the field's `ValidateValue` event (an empty value is considered valid).

```csharp
var iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban, Required = true };

var code = new OndaTextBox { Label = "Account code", Required = true };
code.ValidateValue += (_, e) =>
{
    if (!e.Value.StartsWith("C-")) e.Error = "The code must start with C-.";
};

code.SetError("This code is already in use.");   // to show an error by hand (for example a server response)
```

### Standalone validation methods

If you want to validate a string outside a field:

| Method | Description |
|---|---|
| `Tckn(s)` | Turkish national ID number: 11 digits, with the algorithm for the 10th and 11th digits. |
| `Vkn(s)` | Turkish tax identification number: 10 digits, with the tax authority's check-digit algorithm. |
| `Iban(s)` | ISO 13616 mod-97 check (26 characters for TR). |
| `Phone(s)` | Phone number; `PhoneDigits(s)` drops a leading 0 / 90 and reduces it to 10 digits. |
| `Email(s)` | Email format. |
| `FormatIban(s)`, `FormatPhone(s)`, `CompactIban(s)`, `Digits(s)` | Formatting helpers. |
| `Descendants<T>(root)` | Enumerates all child controls of type `T` in a container. |

```csharp
if (!OndaValidate.Tckn(txtTckn.Text)) OndaToast.Warning("Invalid national ID number.");
string compact = OndaValidate.CompactIban("TR33 0006 1005 1978 6457 8413 26");
```

### Tips

- `OndaValidate.All` only knows `OndaInputBase` descendants (OndaTextBox, OndaComboBox...); standard WinForms controls are not scanned.
- You do not need to call it separately in a record form: `OndaEditForm<T>` already calls `OndaValidate.All(this)` on Save.
- Error messages live in `OndaStrings.Current`; when the language changes, the validation messages change too.

[← Guide home](README.md)
