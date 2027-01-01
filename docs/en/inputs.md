# Input fields

Onda's input components share the same look and behaviour: label, required mark, hint line, error message, focus ring and moving to the next field with Enter. This page covers text, number, date, time, selection and tag inputs; the switch, check box, radio, segmented control, rating and file drop area; and the UI-independent validation rules (`OndaRules`).

Contents:

- [OndaInputBase: shared behaviour](#ondainputbase-shared-behaviour)
- [OndaTextBox](#ondatextbox)
- [OndaLookup](#ondalookup)
- [OndaComboBox](#ondacombobox)
- [OndaDatePicker](#ondadatepicker)
- [OndaDateRangePicker](#ondadaterangepicker)
- [OndaTimePicker](#ondatimepicker)
- [OndaNumericUpDown](#ondanumericupdown)
- [OndaTagBox and OndaTag](#ondatagbox-and-ondatag)
- [OndaSwitch, OndaCheckBox, OndaRadio](#ondaswitch-ondacheckbox-and-ondaradio)
- [OndaSegmented](#ondasegmented)
- [OndaRating](#ondarating)
- [OndaFileDrop](#ondafiledrop)
- [OndaRules (Onda.Core)](#ondarules-ondacore)
- [OndaAddressPicker, OndaAddress and OndaTurkey](#ondaaddresspicker-ondaaddress-and-ondaturkey)
- [OndaSignaturePad](#ondasignaturepad)
- [OndaMentionBox](#ondamentionbox)
- [OndaColorPicker](#ondacolorpicker)

![Input fields and selection controls](../images/comp-acik.png)

---

## OndaInputBase: shared behaviour

`OndaTextBox`, `OndaLookup`, `OndaComboBox`, `OndaDatePicker`, `OndaDateRangePicker`, `OndaTimePicker` and `OndaNumericUpDown` derive from the same abstract base (`OndaInputBase`). The properties and behaviour below are the same in all of them. The text box also behaves according to its kind, as described under `OndaTextBox`.

### Quick start

```csharp
using Onda;

var unvan = new OndaTextBox
{
    Label = "Ünvan",
    Required = true,
    Icon = "",
    Placeholder = "Firma ünvanı",
    HelperText = "Faturada görünen ad",
    ShowClearButton = true,
};

// In the Save button: validate every field, focus the first invalid one
saveButton.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;
    // save...
};
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Label` | `string` | `""` | Label above the box. |
| `Placeholder` | `string` | `""` | Dimmed text shown while the box is empty. |
| `HelperText` | `string` | `""` | Hint below the box; if there is an error, the error is shown instead. |
| `HelpLine` | `OndaHelpLine` | `Auto` | Room for the hint/error line. `Auto`: reserved when `HelperText` is set or the field is inside an `OndaFormLayout`; otherwise the control is only as tall as the box and an error shows as an icon on the right (message on hover). `Always`: always reserved. `Never`: never reserved. |
| `Required` | `bool` | `false` | Adds a red `*` to the label. If left empty, validation reports "This field is required." |
| `Suffix` | `string` | `""` | Fixed text on the right of the box (`₺`, `kg`, `days`). |
| `Icon` | `string` | `""` | Icon glyph on the left of the box. |
| `Compact` | `bool` | `false` | Slim look without the label and hint line (for toolbars). |
| `ShowClearButton` | `bool` | `false` | Shows a clear (x) button on the right while there is text. |
| `EnterMovesNext` | `bool` | `true` | Enter moves to the next field. |
| `ReadOnly` | `bool` | `false` | Read-only; the box is drawn grey. |
| `MaxLength` | `int` | `32767` | Maximum number of characters. |
| `Text` | `string` | `""` | Text in the box. |
| `ErrorText`, `HasError` | `string`, `bool` | | Current error state (read-only). |

### Methods and events

| Member | When / what it does |
|---|---|
| `ValidateInput()` | Validates the field and shows the error. Returns `true` if valid. Also runs automatically when the field loses focus. |
| `SetError(string?)` | Shows an error message yourself (for example one from the server). `null` clears the error. |
| `Shake()` | Shakes the box horizontally for a moment. Runs by itself when a required field is empty and `ValidateInput()` is called. Does nothing if animations are off (`OndaMotion.On`). |
| `Clear()` | Clears the text and the error. |
| `FocusInput()` | Focuses the field and selects the text. |
| `ValidateValue` event | For adding your own rule after the kind-specific check has passed. Write a message to `e.Error`; if you leave it empty the field counts as valid. |
| `TextChanged` event | When the text changes. A visible error is cleared on change. |

Custom validation example:

```csharp
var kod = new OndaTextBox { Label = "Cari kodu", Required = true };
kod.ValidateValue += (_, e) =>
{
    if (!e.Value.StartsWith("120."))
        e.Error = "Cari kodu 120. ile başlamalı.";
};
```

Form-wide validation is in the `OndaValidate` class:

| Member | Description |
|---|---|
| `OndaValidate.All(Control root)` | Validates every Onda input in the container (hidden tabs included) and focuses the first invalid one. Disabled fields are skipped. |
| `OndaValidate.All(Control root, out OndaInputBase? firstInvalid)` | The same, and also returns the first invalid field (for example to open its tab). |
| `OndaValidate.Tckn / Vkn / Iban / Phone / Email` | Shortcuts to the same rules in `OndaRules`. |

### Tips

- The error message appears when the field loses focus and when `ValidateInput()` is called, not while typing. The old error is cleared as soon as the user types.
- An empty field gives no error unless `Required` is on; the kind-specific check (for example TCKN) runs only on a filled field.
- The height is calculated from `Label`, `HelperText`, `HelpLine` and `Compact`; setting `Height` is ignored, so give only the `Width` and position.
- The box follows DPI changes, and its colours update by themselves when the theme changes.

---

## OndaTextBox

An input box that filters keys, formats and validates according to its kind. `Kind` turns this one component into a text, password, number, money, Turkish ID number, tax number, IBAN, phone or e-mail field.

### Quick start

```csharp
using Onda;

var tc = new OndaTextBox
{
    Label = "T.C. kimlik no", Kind = OndaInputKind.Tckn,
    HelperText = "11 hane, algoritmayla doğrulanır",
};
var iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban };
var tutar = new OndaTextBox { Label = "Kredi limiti", Kind = OndaInputKind.Money, Required = true };
var vade = new OndaTextBox { Label = "Vade", Kind = OndaInputKind.Integer, Suffix = "gün" };
var eposta = new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email };

tutar.Number = 125000m;               // shows "125.000,00" after losing focus (Turkish culture)
decimal limit = tutar.Number ?? 0m;   // null if invalid
string ibanKayit = iban.CleanText;    // no spaces, upper case: TR33...
```

### OndaInputKind values

| Type | Key filter | On leaving the field | Validation |
|---|---|---|---|
| `Text` | None | Leading/trailing spaces are trimmed | None |
| `Password` | None | Left as is | None. The eye button on the right shows/hides the password. |
| `Integer` | Digits and a leading `-` | Trimmed | Must be readable as `long`: "Enter a whole number." |
| `Decimal` | Digits, one decimal separator, a leading `-` | Trimmed | Must be a number: "Enter a valid number." |
| `Money` | Like `Decimal`; right-aligned, `₺` if `Suffix` is empty | `N2` format (thousands separator, 2 decimals) | Like `Decimal` |
| `Tckn` | Digits, at most 11 characters | Trimmed | 11 digits, the first is not 0, check digits |
| `Vkn` | Digits, at most 10 characters | Trimmed | 10 digits, the tax office's check-digit algorithm |
| `Iban` | Letters, digits, spaces (converted to upper case), at most 42 characters | Split into groups of 4 | ISO 13616 mod-97; 26 characters for TR |
| `Phone` | Digits, space, `(`, `)`, `+`, `-`, at most 20 characters | `0 (532) 123 45 67` format (if valid) | 10 digits, area code starting with 2-5 |
| `Email` | None | Converted to lower case | `name@domain.ext` pattern |

In decimal kinds both the dot and comma keys are converted to the system's decimal separator (including the dot on the numeric keypad). An invalid key plays the system sound and is not entered. When a `Money` field gets the focus its thousands separators are removed, which makes editing easier.

### Main properties

In addition to the `OndaInputBase` properties:

| Property | Type | Default | Description |
|---|---|---|---|
| `Kind` | `OndaInputKind` | `Text` | Input kind. Depending on the kind, `Placeholder` (IBAN, phone) and `Icon` (phone, e-mail) are filled in if empty. |
| `Number` | `decimal?` | | The value in numeric kinds; `null` if invalid. When set, it is written as `N2` for `Money` and according to the culture for the others. |
| `CleanText` | `string` | | The value ready to save: IBAN without spaces, phone as 10 digits, raw characters without literals for masks, trimmed text for the rest. |
| `Multiline` | `bool` | `false` | Multi-line text (`Text` kind only). See [Multi-line text](#multi-line-text). |
| `MinLines` | `int` | `3` | Preferred number of lines in multi-line mode (initial height). |
| `ShowCounter` | `bool` | `false` | A `12/200` counter at the bottom right if `MaxLength` is set. |
| `Mask` | `string` | `""` | Input mask (`Text` kind only). See [Mask](#mask). |
| `MaskCompleted` | `bool` | | Whether the required positions are filled when a mask is active (`true` without a mask). |

### Multi-line text

With `Multiline = true` the box becomes a description/notes field: text starts at the top, long lines wrap, and a vertical scroll bar appears when needed (dark in the dark theme). The initial height follows `MinLines` (3 by default); after that you can set `Height` freely. With `ShowCounter = true` and a `MaxLength`, a counter such as `12/200` appears at the bottom right.

```csharp
var not = new OndaTextBox
{
    Label = "Açıklama", Multiline = true, MinLines = 4,
    MaxLength = 200, ShowCounter = true, Placeholder = "Kısa bir not yazın…",
};
```

`Multiline` has an effect only when `Kind = Text`; kinds such as `Tckn`, `Iban` and `Money` ignore it (`IsMultiline` tells the actual state). Enter adds a line, Ctrl+Enter clicks the form's `AcceptButton`.

### Mask

`Mask` makes the user type in a given pattern (`Kind = Text` only). Literals are added while typing, keys that do not fit are swallowed, Backspace and Delete jump over literals, and pasted text is filtered into the pattern.

| Character | Meaning |
|---|---|
| `0` | Digit (required) |
| `9` | Digit (optional) |
| `L` | Letter, Turkish letters included; converted to upper case (`i` → `İ`) |
| `A` | Letter or digit; letters are upper-cased |
| `\` | Makes the next character a literal (`\0` writes an actual 0) |
| others | Literal character (space, `-`, `/`, `(`, `)` ...) |

```csharp
var posta = new OndaTextBox { Label = "Posta kodu", Mask = "00000" };
var fatura = new OndaTextBox { Label = "Fatura no", Mask = "LLL-0000000" };
var tarih = new OndaTextBox { Label = "Tarih", Mask = "00.00.0000" };

tarih.Text = "12032024";      // "12.03.2024"
string ham = tarih.CleanText; // "12032024" (literals removed)
bool tamam = tarih.MaskCompleted; // are all required positions filled
```

When a partly filled mask loses focus or `ValidateInput()` is called, a "Complete the field." type of error is shown if required positions are missing (`OndaStrings.MaskIncomplete`). An empty field gives no error unless it is `Required`. The mask logic lives in the UI-independent `OndaMask` class (`Onda.Core`): `Apply`, `Strip`, `IsComplete`, `Replace`, `Backspace`; you can use it as is on the server or in other UIs.

### Keyboard

| Key | Action |
|---|---|
| Enter | Moves to the next field (when `EnterMovesNext` is on). Adds a line in a multi-line box. |
| Ctrl+Enter | Clicks the form's `AcceptButton` in a multi-line box. |
| Eye button (password) | Shows/hides the password. |

### Tips

- Always write `CleanText` or `Number` to the database; the `Text` on screen may be formatted.
- `Integer` and `Decimal` have no minimum/maximum. If you need limits, use [`OndaNumericUpDown`](#ondanumericupdown) or add a rule to the `ValidateValue` event.
- Error texts are in `OndaStrings`; switch the language with `OndaStrings.English()` or change individual texts.
- The validation rules are in [`OndaRules`](#ondarules-ondacore), independent of the UI, so you can run the same rule on the server.

---

## OndaLookup

A searchable, multi-column drop-down. It searches all columns as you type; select with the arrow keys and Enter. Good for long lists such as customers, products, accounts and representatives. The drop-down list uses an `OndaGrid` behind the scenes.

### Quick start

```csharp
using Onda;

var sehir = new OndaLookup
{
    Label = "Şehir",
    DataSource = new List<string> { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya" },
    Placeholder = "Yazın: iz, ant…",
};

var temsilci = new OndaLookup
{
    Label = "Satış temsilcisi", Required = true,
    DisplayMember = "Name", ValueMember = "Code",
    PopupWidth = 560,
    HelperText = "Kod, ad veya bölgeyle arayın",
};
temsilci.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
temsilci.Columns.Add(new OndaGridColumn("Name", "Ad soyad", 170));
temsilci.Columns.Add(new OndaGridColumn("Region", "Bölge", 130));
temsilci.Columns.Add(new OndaGridColumn("Target", "Aylık hedef", 160, OndaColumnKind.Money));
temsilci.DataSource = temsilciler;   // List<Temsilci>

temsilci.SelectedValueChanged += (_, _) => Console.WriteLine(temsilci.SelectedValue);
```

### Main properties

In addition to the `OndaInputBase` properties:

| Property | Type | Default | Description |
|---|---|---|---|
| `DataSource` | `object?` | `null` | `List<T>`, array, `DataTable` and so on. |
| `DisplayMember` | `string` | `""` | Property shown in the box. If empty, the object's `ToString()`. |
| `ValueMember` | `string` | `""` | Property read for `SelectedValue` (for example `Id`). |
| `Columns` | `List<OndaGridColumn>` | empty | Columns shown in the drop-down. If empty, only `DisplayMember` is shown. With more than one column a header row appears. |
| `MaxVisibleRows` | `int` | `8` | Maximum number of visible rows in the list. |
| `PopupWidth` | `int` | `0` | List width (logical pixels); 0 is automatic. |
| `SelectedItem` | `object?` | `null` | The selected object. Setting it changes the selection and raises the event. |
| `SelectedValue` | `object?` | `null` | The `ValueMember` value (the object itself if `ValueMember` is empty). Setting it selects the matching row in the source. |

The `DisplayOf(object? item)` method returns the text an object would show in the box.

### Events

| Event | When |
|---|---|
| `SelectedValueChanged` | When the selection changes (from code or by the user). |

### Keyboard

| Key | Action |
|---|---|
| Typing | Opens the list and searches all columns. |
| ↓ / Alt+↓ / F4 | Opens the list. |
| ↑ / ↓ | Selects a row. |
| PageUp / PageDown | Jumps one page. |
| Enter | Selects the highlighted row and moves to the next field. |
| Esc | Closes the list. |
| Tab | Takes the highlighted row and leaves. |

### Tips

- When leaving the field, a typed text that matches a record exactly selects it; if nothing matches, the previous selection returns. Deleting the text and leaving clears the selection.
- In a `Required` field, "no selection" counts as empty.
- Column widths are logical pixels and scale with the DPI by themselves.
- For very large lists give an in-memory collection as `DataSource`; the search runs in memory on every keystroke.

---

## OndaComboBox

A drop-down list you choose from but cannot type in. Because it derives from `OndaLookup`, `DataSource`, `SelectedItem`, `SelectedValue` and `SelectedValueChanged` are the same; `Items` is enough for short fixed lists.

### Quick start

```csharp
using Onda;

var grup = new OndaComboBox { Label = "Müşteri grubu", Required = true };
foreach (var g in new[] { "Perakende", "Toptan", "Bayi", "Kurumsal" })
    grup.Items.Add(g);
grup.SelectedItem = "Kurumsal";

grup.SelectedValueChanged += (_, _) =>
    Console.WriteLine($"Seçilen grup: {grup.SelectedItem}");
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Items` | `List<object>` | empty | List items. This list is the default `DataSource`. |

For the other members see [OndaLookup](#ondalookup) and [OndaInputBase](#ondainputbase-shared-behaviour).

### Keyboard

| Key | Action |
|---|---|
| Letter | Jumps to the first item starting with that letter. |
| ↓ / Alt+↓ / F4 | Opens the list. |
| Enter | Selects and moves to the next field. |

### Tips

- Clicking the box opens/closes the list; the cursor is a hand.
- If the list is long and you want to search by typing, use `OndaLookup`.

---

## OndaDatePicker

A date box with a calendar. It offers quick typing (`5`, `5.3`, `05032026`, `b`), changing the day with the arrow keys and a drop-down calendar. Weeks start on Monday.

### Quick start

```csharp
using Onda;

var kayit = new OndaDatePicker
{
    Label = "Kayıt tarihi",
    Required = true,
    MinDate = new DateTime(2020, 1, 1),
    MaxDate = DateTime.Today,
    HelperText = "İpucu: \"5\" yazın, bu ayın 5'i olur",
};
kayit.Value = DateTime.Today;

kayit.ValueChanged += (_, _) =>
    Console.WriteLine(kayit.Value?.ToString("dd.MM.yyyy"));
```

### Quick typing rules

The static `OndaDatePicker.Parse(string)` method lets you use the same rules in code; it returns `null` if the text cannot be read.

| Typed | Meaning |
|---|---|
| `5` | The 5th of this month (1-2 digits) |
| `0503` | 5 March, this year (4 digits: day + month) |
| `050326` | 5 March 2026 (6 digits, year 2000 + yy) |
| `05032026` | 5 March 2026 (8 digits) |
| `5.3` or `5/3` or `5-3` | 5 March, this year |
| `5.3.26` | 05.03.2026 |
| `b` (or `t`) | Today |

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `DateTime?` | `null` | The selected date (time 00:00). A value outside `MinDate`/`MaxDate` is pulled to the limit. |
| `MinDate` | `DateTime?` | `null` | Earliest date. |
| `MaxDate` | `DateTime?` | `null` | Latest date. |

### Events

| Event | When |
|---|---|
| `ValueChanged` | When `Value` changes. |

### Keyboard

| Key | Action |
|---|---|
| ↑ / ↓ | Moves the day forward / back by one while the calendar is closed. |
| Alt+↓ / F4 | Opens the calendar. |
| ← → ↑ ↓ (calendar open) | Selects a day / week. |
| PageUp / PageDown | Previous / next month. |
| Home / End | First / last day of the month. |
| Enter | Selects and moves to the next field. |
| Esc | Closes the calendar. |

### Tips

- The mouse wheel changes the month in the calendar; the "Today" row at the bottom selects today.
- Only digits and the characters `.`, `/`, `-`, `b`, `t` are accepted in the box.
- If you type a date outside the limits, an error such as "The date must be … or later" appears when the field loses focus.

---

## OndaDateRangePicker

A period picker for report screens. The box shows `01.11.2026 – 30.11.2026`. The pop-up has ready-made ranges on the left and a two-month calendar on the right.

![OndaDateRangePicker](../images/range-acik.png)

### Quick start

```csharp
using Onda;

var donem = new OndaDateRangePicker
{
    Label = "Dönem",
    MinDate = DateTime.Today.AddYears(-2),
    MaxDate = DateTime.Today.AddMonths(1),
};
donem.SetPreset(OndaDateRangePreset.ThisMonth);

donem.RangeChanged += (_, _) =>
{
    if (donem.Start is not { } bas || donem.End is not { } bit) return;
    var satirlar = satislar.Where(x => x.Tarih >= bas && x.Tarih < bit.AddDays(1));
    // refresh the list...
};

// To calculate a preset range yourself:
var (basla, bitir) = OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, DateTime.Today);
```

### Preset ranges (`OndaDateRangePreset`)

`Today`, `Yesterday`, `ThisWeek`, `LastWeek`, `ThisMonth`, `LastMonth`, `Last7Days`, `Last30Days`, `ThisQuarter`, `ThisYear`, `LastYear` and `Custom` (a range picked by hand).

- Weeks start on Monday. Month, quarter and year are taken whole (`ThisMonth` runs to the last day of the month even if today is the 15th).
- `Last7Days` gives the last 7 days including today, `Last30Days` the last 30.

### Main properties and methods

| Member | Type | Default | Description |
|---|---|---|---|
| `Start` | `DateTime?` | `null` | First day. |
| `End` | `DateTime?` | `null` | Last day (inclusive). |
| `MinDate`, `MaxDate` | `DateTime?` | `null` | Limits; the selection is clipped to this range. |
| `ShowPresets` | `bool` | `true` | Whether the list of preset ranges is shown on the left. |
| `Preset` | `OndaDateRangePreset?` | | The selected preset; `Custom` if picked by hand, `null` if there is no range (read-only). |
| `SetRange(start, end)` | method | | Sets both together. If given in reverse they are swapped; if one is empty it becomes a single day; clipped to the limits. |
| `SetPreset(preset)` | method | | Applies the preset relative to today. `Custom` does nothing. |
| `Compute(preset, today)` | static | | Calculates the start and end of the preset. Throws `ArgumentOutOfRangeException` for `Custom`. |
| `Detect(start, end, today)` | static | | Returns the preset the range equals, otherwise `null`. |
| `ParseRange(text)` | static | | Reads a range from text; `null` if it cannot. |
| `PresetText(preset)` | static | | The name of the preset as shown in the list. |
| `ApplyText`, `PresetsLabel`, `CalendarLabel`, `StartLabel`, `EndLabel`, `InvalidRangeText` | `string` | `OndaStrings` | The texts in the pop-up and the error message. |

### Events

| Event | When |
|---|---|
| `RangeChanged` | When the range changes (by selection, typing or code). |

### Keyboard

| Key | Action |
|---|---|
| Alt+↓ / F4 | Opens the pop-up. |
| Arrow keys, PageUp/PageDown, Home/End (open) | Changes the day in the calendar. |
| Enter (open) | Picks the focused day as the start, then as the end; once both are picked, Enter applies the range. |
| Ctrl+↑ / Ctrl+↓ (open) | Moves through the list of presets. |
| Esc | Cancels. |

### Tips

- You can type a range: `1.11-30.11` (this year), `1.11.2026-30.11.2026`. The separator may be `–`, ` - ` or `-`. A single date becomes a one-day range.
- The end day is inclusive. In a database query `date < End.AddDays(1)` gives the right result for columns with a time part.
- Double-clicking a preset applies it at once.
- A preset is not applied if it falls completely outside `MinDate`/`MaxDate`.

---

## OndaTimePicker

Time input. It offers quick typing (`9`, `930`, `9:5`, `21.15`), changing the part under the caret with the arrow keys and a drop-down list of times.

![OndaTimePicker, OndaNumericUpDown](../images/numtime-acik.png)

### Quick start

```csharp
using Onda;

var baslangic = new OndaTimePicker { Label = "Başlangıç saati", ListStep = 30, MinuteStep = 5 };
var bitis = new OndaTimePicker
{
    Label = "Bitiş saati",
    MinTime = new TimeSpan(6, 0, 0),
    MaxTime = new TimeSpan(23, 0, 0),
};
baslangic.Value = new TimeSpan(8, 30, 0);

baslangic.ValueChanged += (_, _) =>
{
    if (baslangic.Value is { } s && bitis.Value is { } e)
        Console.WriteLine($"Süre: {(e - s).TotalHours:0.#} saat");
};
```

### Quick typing rules

`OndaTimePicker.TryParse(string, out TimeSpan)` uses the same rules in code. Hours must be 0-23, minutes and seconds 0-59.

| Typed | Meaning |
|---|---|
| `9` | 09:00 |
| `930` | 09:30 |
| `0930` | 09:30 |
| `9:5` | 09:05 |
| `21.15` | 21:15 |
| `14:30:15` | 14:30:15 |

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `TimeSpan?` | `null` | The selected time (time of day). |
| `MinTime` | `TimeSpan` | `00:00:00` | Earliest time. |
| `MaxTime` | `TimeSpan` | `23:59:59` | Latest time. |
| `MinuteStep` | `int` | `5` | Minute step for ↑/↓ (1-60). |
| `ListStep` | `int` | `30` | Interval of the drop-down list in minutes (1-720). |
| `ShowSeconds` | `bool` | `false` | Also shows the seconds. |
| `InvalidTimeText`, `TimeRangeFormat`, `NoMatchText` | `string` | `OndaStrings` | Error and empty-list texts. |

### Events

| Event | When |
|---|---|
| `ValueChanged` | When the value changes: on leaving the field, Enter, from the list or with ↑/↓. Not raised while typing. |

### Keyboard

| Key | Action |
|---|---|
| ↑ / ↓ | Changes the part under the caret (hour ±1, minute ±`MinuteStep`, second ±1). If empty, the first press writes the current time. |
| Alt+↓ / F4 | Opens the time list. |
| Enter | Applies the typed time and moves to the next field. |
| Esc | Closes the list. |

### Tips

- In the full-day range (the default) ↑ wraps around midnight: 23:55 → 00:00. If `MinTime`/`MaxTime` are set it stops at the limit.
- In a shift that passes midnight the end can be smaller than the start; when calculating the difference add 24 hours if `span <= TimeSpan.Zero`.
- The list narrows as you type: `9:3` brings 09:30 forward.

---

## OndaNumericUpDown

Number input with ▲▼ buttons on the right that speed up while held. Good for bounded numbers such as amounts, quantities and durations.

### Quick start

```csharp
using Onda;

var mola = new OndaNumericUpDown
{
    Label = "Mola", Suffix = "dk", Minimum = 0, Maximum = 120, Increment = 15,
};
var ucret = new OndaNumericUpDown
{
    Label = "Saatlik ücret", Suffix = "₺",
    DecimalPlaces = 2, Minimum = 0, Maximum = 10000, Increment = 5,
};
mola.Value = 45;
ucret.Value = 185.5m;

ucret.ValueChanged += (_, _) =>
    Console.WriteLine($"Yeni ücret: {ucret.Value:N2}");
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `decimal?` | `0` | The value. If `AllowEmpty` is off, setting `null` gives `Minimum`. |
| `Minimum` | `decimal` | `0` | Smallest value. |
| `Maximum` | `decimal` | `1000000` | Largest value. |
| `Increment` | `decimal` | `1` | Step for the arrow keys and buttons. |
| `DecimalPlaces` | `int` | `0` | Number of decimals (0-10). |
| `ThousandsSeparator` | `bool` | `true` | Shows thousands separators when not focused (1.250,50). |
| `AllowEmpty` | `bool` | `false` | If on, the field can be left empty (`Value` is null). |

### Events

| Event | When |
|---|---|
| `ValueChanged` | When the value changes. Also raised while typing once a valid number within the range is reached; clamping to the limits happens on leaving the field. |

### Keyboard and mouse

| Key | Action |
|---|---|
| ↑ / ↓ | Increases / decreases by `Increment`. |
| PageUp / PageDown | `Increment` × 10. |
| Home / End | `Minimum` / `Maximum`. |
| Mouse wheel | Changes by `Increment` while focused. |
| ▲▼ buttons | One step per click; repeats faster and faster while held. |
| Enter | Applies the typed value and moves to the next field. |

### Tips

- The minus sign can be typed only if `Minimum` is below zero.
- Digits beyond the decimal places are not entered; the decimal separator can be typed as a dot or a comma.
- On leaving the field the value is rounded to `DecimalPlaces` and clamped between `Minimum` and `Maximum`.
- The buttons do not work while the control is read-only or disabled.

---

## OndaTagBox and OndaTag

Tag and chip input. Chips wrap onto lines, suggestions open as you type, Enter or a comma creates a new tag, and chips can be dragged to reorder. Use it for multi-value data such as customer groups, product features and e-mail recipients.

![OndaTagBox](../images/tagbox-acik.png)

### Quick start

```csharp
using Onda;

// Coloured suggestions and initial tags
var gruplar = new OndaTagBox { MaxLines = 3, AutoColor = true };
string[] ad = { "VIP", "Toptan", "Perakende", "Bayi", "Kurumsal", "İzmir", "İstanbul" };
for (int i = 0; i < ad.Length; i++)
    gruplar.Suggestions.Add(new OndaTag(ad[i], OndaTag.PaletteColor(i)));
gruplar.Items.Add("VIP", OndaTag.PaletteColor(0));
gruplar.Items.Add("İzmir", OndaTag.PaletteColor(5));

// At most 6 features, only from the list
var ozellik = new OndaTagBox { MaxTags = 6, AllowCustom = false, Placeholder = "Özellik ekle…" };
ozellik.AddSuggestions(new[] { "Paslanmaz", "Galvaniz", "304 kalite", "TSE belgeli" });
ozellik.SetTags(new[] { "Paslanmaz", "304 kalite" });

// E-mail recipients: an invalid address turns red
var alicilar = new OndaTagBox { Placeholder = "Alıcı ekle…" };
alicilar.TagValidator = OndaRules.Email;
alicilar.SetTags(new[] { "muhasebe@egeyapi.example", "satinalma@egeyapi" });
alicilar.TagsChanged += (_, _) =>
{
    bool tamam = !alicilar.HasInvalidTags;
    gonderButonu.Enabled = tamam && alicilar.Items.Count > 0;
};
```

### OndaTag

| Member | Type | Description |
|---|---|---|
| `new OndaTag(text, color = default)` | constructor | Creates a tag. Without a colour no dot is drawn. |
| `Text` | `string` | Visible text. |
| `Color` | `Color` | Dot colour and chip tint. |
| `HasColor` | `bool` | Whether a colour is set. |
| `Tag` | `object?` | For carrying your own data (for example an account code). |
| `OndaTag.Palette` | `IReadOnlyList<Color>` | Eight ready category colours (readable in light and dark themes). |
| `OndaTag.PaletteColor(int index)` | method | Returns colours from the palette in order (cycling). |

### Main properties and methods

| Member | Type | Default | Description |
|---|---|---|---|
| `Items` | `OndaTagCollection` | empty | The tag objects. `Items.Add(text, color)` or `Items.Add(tag)` adds with an animation. |
| `Tags` | `IList<string>` | | Live view of the tag texts. `Add` follows the `AddTag` rules. |
| `Suggestions` | `List<OndaTag>` | empty | Tags suggested while typing (their colours pass to the chip). |
| `Placeholder` | `string` | `Etiket ekle…` | Text shown while empty. |
| `ReadOnly` | `bool` | `false` | Chips cannot be removed or dragged and nothing can be typed. |
| `AllowCustom` | `bool` | `true` | Text not in the list can become a new tag too (a "Create “xyz”" row). If off, only suggestions can be picked. |
| `AutoColor` | `bool` | `false` | Gives new tags a fixed palette colour derived from their text. |
| `MaxTags` | `int` | `0` | Maximum number of tags (0 is unlimited). A hint is shown when full. |
| `MaxLines` | `int` | `4` | The box grows up to this many lines, then scrolls (1-20). |
| `AllowReorder` | `bool` | `true` | Allows reordering chips by dragging. |
| `MaxSuggestionRows` | `int` | `7` | Maximum number of visible rows in the suggestion list (1-20). |
| `TagValidator` | `Func<string,bool>?` | `null` | Chips for which it returns `false` are drawn with a red border. |
| `HasInvalidTags` | `bool` | | Whether any chip is rejected (read-only). |
| `InputText` | `string` | `""` | Text not yet turned into a chip. |
| `AddTag(text, color)` | `bool` | | Adds a tag. Not added if it is empty, a duplicate (the chip blinks briefly), `MaxTags` is reached or `TagAdding` cancels it. |
| `RemoveTag(text)` | `bool` | | Removes the tag whose text matches. |
| `SetTags(IEnumerable<string>)` | method | | Replaces all tags; duplicates are skipped. |
| `AddSuggestions(IEnumerable<string>)` | method | | Adds plain-text suggestions. |
| `ClearTags()` | method | | Removes all. |
| `FocusInput()` | method | | Focuses the typing area. |
| `CreateText`, `NoMatchText`, `MaxReachedText`, `RemoveText`, `ListName`, `InputName` | `string` | `OndaStrings` | UI and accessibility texts. |

### Events

| Event | When |
|---|---|
| `TagsChanged` | When a tag is added, removed or reordered. |
| `TagAdding` | Before a tag is added. `OndaTagAddingEventArgs` can be cancelled (`Cancel`); `Text` and `Color` can be changed. |

Example of fixing the text with `TagAdding`:

```csharp
alicilar.TagAdding += (_, e) =>
{
    e.Text = e.Text.ToLowerInvariant();
    if (e.Text.EndsWith("@spam.example")) e.Cancel = true;
};
```

### Keyboard

| Key | Action |
|---|---|
| Enter | Picks the row in the suggestion list; without a list, turns the typed text into a tag. |
| `,` `;` | Turns the typed text into a tag. Pasted text is also split at these separators and at line ends. |
| ↓ | Opens the suggestion list / moves down. |
| ↑, PageUp, PageDown | Moves through the suggestion list. |
| Backspace (box empty) | Selects the last chip; pressing again removes it. |
| ← / → | Moves between chips. |
| Delete | Removes the selected chip. |
| Ctrl+Shift+← / → | Moves the selected chip left / right. |
| Esc | Closes the list, cancels dragging, clears the chip selection. |

### Tips

- Text typed but not yet turned into a chip becomes a tag when the box loses focus.
- The same text (ignoring case and Turkish letter differences) cannot be added twice.
- `TagValidator` affects only the drawing; invalid chips are still added. Check `HasInvalidTags` before saving.
- The height of the box is calculated from its content; give only the width and position, and re-arrange the fields below when the height changes (`TagsChanged`).

---

## OndaSwitch, OndaCheckBox and OndaRadio

Three selection controls derived from the same base (`OndaCheckableControl`): an animated on/off switch, a check box with rounded corners and a single-choice option button.

### Quick start

```csharp
using Onda;

var aktif = new OndaSwitch { Text = "Aktif müşteri", Checked = true };
var efatura = new OndaSwitch { Text = "E-fatura mükellefi" };

var sms = new OndaCheckBox { Text = "SMS ile bilgilendirme", Checked = true };
var posta = new OndaCheckBox { Text = "E-posta ile bilgilendirme" };

// Only one of the radios with the same GroupName in the same container can be selected
var tl = new OndaRadio { Text = "TL", GroupName = "pb", Checked = true };
var usd = new OndaRadio { Text = "USD", GroupName = "pb" };
var eur = new OndaRadio { Text = "EUR", GroupName = "pb" };

aktif.CheckedChanged += (_, _) => durumEtiketi.Text = aktif.Checked ? "Aktif" : "Pasif";
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Checked` | `bool` | `false` | Whether it is checked. On/off for the switch. |
| `Text` | `string` | `""` | Text to the right of the indicator. |
| `GroupName` | `string` | `""` | `OndaRadio` only: radios with the same name in the same container clear each other. |

### Events

| Event | When |
|---|---|
| `CheckedChanged` | When `Checked` changes (click, Space or code). |

### Keyboard

| Key | Action |
|---|---|
| Space | Toggles (`OndaRadio` selects). |
| Tab | Moves to the next control. |

### Tips

- Radios are grouped only under the same `Parent`; the same `GroupName` on different cards does not interact.
- Clicking an `OndaRadio` only selects it; to clear it, select another radio in the group.
- Use the switch for settings that take effect at once (such as notifications) and the check box for options saved with the form.
- The focus ring appears only when the focus arrives by keyboard.

---

## OndaSegmented

A segmented selector with a sliding indicator. Good for view and filter choices with two to five options (All | Active | Inactive). The indicator glides between choices.

### Quick start

```csharp
using Onda;

var donem = new OndaSegmented
{
    Items = new[] { "Günlük", "Haftalık", "Aylık" },
    SelectedIndex = 1,
};
donem.SelectedIndexChanged += (_, _) =>
    Console.WriteLine($"Seçilen: {donem.SelectedText}");
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Items` | `string[]` | `{ "Bir", "İki", "Üç" }` | Segment captions. |
| `SelectedIndex` | `int` | `0` | The selected segment. An out-of-range value is pulled to the limit. |
| `SelectedText` | `string?` | | Text of the selected segment (read-only). |

### Events

| Event | When |
|---|---|
| `SelectedIndexChanged` | When the selection changes. |

### Keyboard

| Key | Action |
|---|---|
| ← / → | Previous / next segment. |

### Tips

- All segments have the same width; widen the control for long captions.
- For many options or tabs that change page content, `OndaTabs` is a better fit.

---

## OndaRating

Star rating with half stars, a preview on hover, rating by keyboard and read-only display. Used for supplier evaluation, satisfaction scores and the like.

![OndaRating](../images/prims-acik.png)

### Quick start

```csharp
using Onda;

var puan = new OndaRating
{
    Value = 4.5f,
    AllowHalf = true,
    ShowValue = true,
    AccessibleName = "Tedarikçi puanı",
};
puan.ValueChanged += (_, _) => Console.WriteLine($"Puan: {puan.Value}");

// Display only
var ozet = new OndaRating { Value = 4.5f, AllowHalf = true, ReadOnly = true, StarSize = 16, ShowValue = true };
```

### Main properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `float` | `0` | The rating (between 0 and `MaxStars`). Rounded to a whole number if half stars are off. |
| `MaxStars` | `int` | `5` | Number of stars (3-10). |
| `AllowHalf` | `bool` | `false` | Allows ratings in steps of 0.5. |
| `ReadOnly` | `bool` | `false` | Display only: no click, hover or focus. |
| `AllowClear` | `bool` | `true` | Clicking the current rating again resets it. |
| `StarSize` | `int` | `22` | Star size (logical pixels, 10-64). |
| `ShowValue` | `bool` | `false` | Shows the numeric rating ("4,5") to the right of the stars. |

### Events

| Event | When |
|---|---|
| `ValueChanged` | When the rating changes. |

### Keyboard

| Key | Action |
|---|---|
| → / ↑ | Raises the rating by one step (0.5 if half stars are on). |
| ← / ↓ | Lowers it by one step. |
| Home / End | 0 / highest rating. |
| 0-9 (main keys and numeric keypad) | Sets the rating directly. |

### Tips

- The size of the control is calculated from the number of stars, `StarSize` and `ShowValue`; you do not need to set `Size`.
- With half stars, the left half of a star gives 0.5 and the right half a full point.
- The rating text is always written with the Turkish decimal separator (`4,5`).

---

## OndaFileDrop

A drag-and-drop file area: a drop zone with a dashed border and the list of added files below it. Clicking the area or pressing Enter/Space opens the file dialog. File type, size and count rules are built in.

![OndaFileDrop](../images/docs-acik.png)

### Quick start

```csharp
using Onda;

var belgeler = new OndaFileDrop
{
    AllowedExtensions = new[] { "pdf", "jpg", "png", "xlsx" },
    MaxFileSize = 10L * 1024 * 1024,   // 10 MB per file
    MaxFiles = 5,
    Multiple = true,
    Height = 230,
};

belgeler.FileRejected += (_, e) =>
    OndaToast.Warning($"{e.Name}: {e.Message}", "Dosya eklenmedi");

kaydetButonu.Click += (_, _) =>
{
    foreach (string yol in belgeler.Files)
        BelgeDeposu.Ekle(musteriKodu, yol);
    belgeler.Clear();
};
```

### Main properties and methods

| Member | Type | Default | Description |
|---|---|---|---|
| `Files` | `IReadOnlyList<string>` | empty | Full paths of the added files. |
| `AllowedExtensions` | `string[]` | empty | Allowed extensions (`".pdf"`, `"pdf"` or `"*.pdf"`); all if empty. |
| `MaxFileSize` | `long` | 10 MB | Largest size per file (bytes); 0 is unlimited. |
| `MaxFiles` | `int` | `0` | Maximum number of files; 0 is unlimited. |
| `Multiple` | `bool` | `true` | If `false`, a new file replaces the old one. |
| `AddFiles(IEnumerable<string>)` | method | | Adds files after validating them. Folders and missing files are rejected. |
| `RemoveFile(string path)` | `bool` | | Removes a file from the list. |
| `Clear()` | method | | Removes all. |
| `BrowseFiles()` | method | | Opens the file dialog. |
| `DropText`, `PickText`, `MaxSizeText`, `DialogTitle`, `RemoveText`, `TypeRejectedText`, `TooLargeText`, `TooManyText`, `FolderRejectedText`, `NotFoundText` | `string` | `OndaStrings` | UI and error texts (`{0}` in `TooLargeText` and `TooManyText` shows the limit). |

### Events

| Event | When |
|---|---|
| `FilesChanged` | When the added files change (add, remove, clear). |
| `FileRejected` | When a file is not accepted. `OndaFileRejectedEventArgs`: `Name`, `Reason` (`Type`, `Size`, `Count`, `Folder`, `NotFound`), `Message`. |

### Keyboard

| Key | Action |
|---|---|
| Enter / Space | Opens the file dialog. |

### Tips

- If a dragged file breaks the rules the area turns red and shows why; if it is dropped, `FileRejected` is still raised.
- The same path is not added twice (silently skipped).
- The control only lists the files; your code does the uploading/copying.
- The file list scrolls within the height of the control; increase `Height` if you expect many files.

---

## OndaRules (Onda.Core)

The validation and normalisation rules specific to Turkey do not depend on the UI; they are in the static `OndaRules` class in the `Onda.Core` package. `OndaTextBox` uses these rules; the same rules work on the server, in Blazor forms and in console applications. `OndaValidate` in WinForms offers shortcuts to the same methods.

### Quick start

```csharp
using Onda;

bool tcTamam = OndaRules.Tckn("10000000146");
bool vknTamam = OndaRules.Vkn(cari.VergiNo);   // 10 digits, the tax office's check-digit algorithm
bool ibanTamam = OndaRules.Iban("TR33 0006 1005 1978 6457 8413 26");

string telefon = OndaRules.FormatPhone("5321234567");   // 0 (532) 123 45 67
string sade = OndaRules.PhoneDigits("+90 532 123 45 67"); // 5321234567
string iban = OndaRules.FormatIban("tr330006100519786457841326"); // TR33 0006 1005 1978 6457 8413 26

if (!OndaRules.Email(model.Eposta))
    hatalar.Add("Geçerli bir e-posta adresi girin.");
```

### Methods

| Method | Description |
|---|---|
| `Digits(string?)` | Keeps only the digits. |
| `Tckn(string?)` | Turkish ID number: 11 digits, the first cannot be 0, check algorithm for the 10th and 11th digits. |
| `Vkn(string?)` | Turkish tax number: 10 digits, the tax office's check algorithm. |
| `CompactIban(string?)` | Makes the IBAN upper case without spaces. |
| `Iban(string?)` | ISO 13616 mod-97 check; must have 26 characters if it starts with TR. |
| `FormatIban(string?)` | Splits the IBAN into groups of four characters. |
| `PhoneDigits(string?)` | Reduces the phone number to 10 digits (drops a leading `0` or `90`). |
| `Phone(string?)` | Turkish phone number: 10 digits, area code starting with 2-5. |
| `FormatPhone(string?)` | `0 (532) 123 45 67` format; leaves the input alone if invalid. |
| `Email(string?)` | `name@domain.ext` pattern (extension of at least 2 characters). |

### Tips

- `null` or empty text returns `false` in every check; if an empty field should count as valid, test for it first.
- Validation tests only the format and check digits; it does not prove that the person or company exists.
- The error texts are also in `OndaStrings` (`InvalidTckn`, `InvalidVkn`, `InvalidIban`, `InvalidPhone`, `InvalidEmail`); `OndaStrings.English()` switches them to English.

---

## OndaAddressPicker, OndaAddress and OndaTurkey

Turkish address input: province (searchable), district (filled from the province), neighbourhood, address line and postal code in one control. The districts of the selected province load by themselves; the postal code must match the province. `OndaAddress` is the data class that carries the address; `OndaTurkey` (Onda.Core) holds the 81 provinces, 973 districts and postal code rules independently of the UI.

![OndaAddressPicker](../images/address-acik.png)

### Quick start
```csharp
using Onda;

var sevk = new OndaAddressPicker
{
    Required = true,                           // province and district cannot be empty
    AddressLayout = OndaAddressLayout.Compact, // province|district, neighbourhood|postal code
    Width = 480,
};
sevk.Value = new OndaAddress
{
    Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay",
    AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420",
};

// optional: neighbourhood suggestions
sevk.NeighborhoodProvider = (il, ilce) => MahalleDeposu.Getir(il, ilce);

sevk.AddressChanged += (_, _) => onizleme.Text = sevk.Value.ToString();

kaydetButonu.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;       // province, district and postal code are checked
    cari.Adres = sevk.Value;
};
```

### Main properties
`OndaAddressPicker`:

| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `OndaAddress` | empty address | All fields as a single object. Setting it updates the fields together and raises `AddressChanged` once. |
| `Province` | `string` | `""` | Province name. A value not in the list clears the field; changing the province clears the district. |
| `District` | `string` | `""` | District name. Ignored if it is not a district of the selected province. |
| `Neighborhood` | `string` | `""` | Neighbourhood (free text). |
| `AddressLine` | `string` | `""` | Street, building and flat number (at most 200 characters). |
| `PostalCode` | `string` | `""` | 5-digit postal code. |
| `ProvinceCode` | `int?` | — | Plate code of the selected province; `null` if none (read-only). |
| `Required` | `bool` | `false` | Province and district become required. |
| `ReadOnly` | `bool` | `false` | The fields cannot be changed. |
| `ShowNeighborhood` | `bool` | `true` | Whether the neighbourhood field is visible. |
| `ShowPostalCode` | `bool` | `true` | Whether the postal code field is visible. |
| `AddressLayout` | `OndaAddressLayout` | `Stacked` | `Stacked`: a single column. `Compact`: province\|district, neighbourhood\|postal code, address line below. `Inline`: province and district side by side, the rest below. Two-column layouts fall back to one column in a narrow area. |
| `NeighborhoodProvider` | `Func<string, string, IEnumerable<string>>?` | `null` | Returns neighbourhood suggestions for (province, district). Called when the field gets the focus; text not in the list is accepted too. |

The layout decides the height of the control; give the width and the height adjusts itself.

`OndaAddress` (class):

| Member | Description |
|---|---|
| `Province`, `District`, `Neighborhood`, `AddressLine`, `PostalCode` | `string`, `""` by default. |
| `IsEmpty` | Whether all fields are empty. |
| `ProvinceCode` | Plate code from the province name; `null` if not found. |
| `ToString()` | One-line address: `Atatürk Bulvarı No: 12, Kızılay Mah., Çankaya / Ankara 06420`. Empty parts are skipped; no suffix is added if the neighbourhood already ends with "Mah." or "Mahallesi". |

`OndaTurkey` (static, Onda.Core):

| Member | Description |
|---|---|
| `Provinces` | 81 provinces (`OndaProvince`: `Code`, `Name`) in plate-code order. |
| `DistrictCount` | Total number of districts (973). |
| `Districts(int provinceCode)` / `Districts(string provinceName)` | Districts of the province in Turkish alphabetical order; an empty list if not found. |
| `FindProvince(string?)` | Finds a province by name. Ignores case and Turkish letter differences (`istanbul`, `ISTANBUL`); short names such as `Afyon`, `Maraş`, `Antep`, `Urfa` and `İçel` are recognised too. `null` if not found. |
| `FindDistrict(int provinceCode, string?)` | Finds the district ignoring letter differences and returns its correct spelling; otherwise `null`. |
| `IsValidPostalCode(string?, int? provinceCode = null)` | 5 digits with the first two between 01 and 81; must match the province if one is given. |
| `ProvinceFromPostalCode(string?)` | Returns the province from the first two digits. |

```csharp
var il = OndaTurkey.FindProvince("izmir");           // İzmir, Code = 35
var ilceler = OndaTurkey.Districts(il!.Code);
bool tamam = OndaTurkey.IsValidPostalCode("35220", il.Code);
```

### Events
| Event | When |
|---|---|
| `AddressChanged` | When any field changes. |

### Tips
- Type to search the province list (`izm`, `istanbul`). If a 5-digit postal code is entered while the province is empty, the province is selected by itself.
- If the postal code does not match the selected province an error is shown. A filled postal code is checked again when the province changes.
- The inner fields are Onda inputs, so `OndaValidate.All(...)` validates them all. `Required` makes only the province and district required; add your own rule for the address line and neighbourhood.
- Field labels and error texts are in `OndaStrings` (`AddressProvince`, `AddressDistrict`, `AddressPostalInvalid`, `AddressPostalMismatchFormat` and so on); `OndaStrings.English()` switches them to English.

---

## OndaSignaturePad

A signature field for delivery notes, service forms and contract approval. Mouse or pen movement is smoothed and the line width follows the speed (fast: thin, slow: thick). You get the signature as PNG, SVG or a compact text you can store in a database.

![OndaSignaturePad](../images/signature-acik.png)

### Quick start
```csharp
using Onda;

var imza = new OndaSignaturePad
{
    Required = true,
    Height = 176,
    Caption = "Mehmet Demir • 01.12.2026",
};
imza.SignatureChanged += (_, _) => onayButonu.Enabled = !imza.IsEmpty;

onayButonu.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;       // "Please sign." if empty

    string kayit = imza.ToData();              // write to the database
    imza.SavePng(@"C:\Teslimler\FTR-001-imza.png");   // transparent, cropped PNG
};

// to show a saved signature read-only
var gosterim = new OndaSignaturePad { ReadOnly = true };
gosterim.LoadData(teslim.ImzaVerisi);   // text saved earlier with ToData()
```

### Main properties
| Property / method | Type | Default | Description |
|---|---|---|---|
| `Required` | `bool` | `false` | Cannot be left empty; `ValidateInput()` and `OndaValidate.All` report an error if it is. |
| `ReadOnly` | `bool` | `false` | No drawing, buttons hidden (for showing a saved signature). `OndaValidate.All` skips a read-only field. |
| `Caption` | `string` | `""` | Caption below the line. |
| `Hint` | `string` | `""` | Hint in the middle while empty; `OndaStrings.SignatureHint` ("Sign here") if not set. |
| `PenColor` | `Color` | empty | Pen colour; the theme's text colour if empty. |
| `ExportPenColor` | `Color` | dark navy | Colour used in PNG and SVG output, independent of the theme. |
| `MinPenWidth` / `MaxPenWidth` | `float` | `1.1` / `3.4` | Thinnest and thickest pen (logical pixels). |
| `IsEmpty`, `CanUndo` | `bool` | — | Whether there are no strokes; whether there is something to undo. |
| `Strokes` | `IReadOnlyList<OndaSignatureStroke>` | — | The strokes. Each stroke carries `Points` (`OndaInkPoint`: `X`, `Y`, `T` ms) in logical coordinates. |
| `HasError`, `ErrorText` | — | — | The error being shown. |
| `Clear()` | method | | Deletes the signature; `Undo()` right after brings it back. |
| `Undo()` | `bool` | | Undoes the last stroke or the clear just made. |
| `ValidateInput()` | `bool` | | Shows an error if required and empty. |
| `SetError(string?)` | method | | Shows an error yourself; empty text removes it. |
| `ToImage(width, height, transparent = true, trim = true)` | `Bitmap` | | Renders the signature to a bitmap. `trim` crops it and centres it with a margin. The caller disposes the bitmap. |
| `SavePng(path, width = 600, height = 240)` | method | | Saves a transparent, cropped PNG. |
| `ToSvg()` | `string` | | SVG that keeps the varying line width. |
| `ToData()` / `LoadData(string?)` | `string` / method | | Compact text (starts with `OSG1.`; empty if there is no signature). Loading empty text clears the signature; corrupt data throws `FormatException`. |
| `LoadStrokes(strokes, width, height)` | method | | Loads strokes from elsewhere (such as a signature tablet). Coordinates are relative to a logical area of `width` × `height`; the signature is fitted to the control proportionally. |

Loading strokes from an external source:

```csharp
var noktalar = new[] { new OndaInkPoint(10, 40, 0), new OndaInkPoint(60, 20, 80), new OndaInkPoint(120, 50, 160) };
imza.LoadStrokes(new[] { new OndaSignatureStroke(noktalar) }, 300, 120);
```

### Events
| Event | When |
|---|---|
| `SignatureChanged` | When the signature changes (stroke finished, undone, cleared, data loaded). |
| `StrokeCompleted` | When a stroke ends (`e.Stroke`). |

### Keyboard
| Key | Action |
|---|---|
| `Ctrl+Z` | Undoes. |
| `Delete` / `Backspace` | Deletes the signature. |

### Tips
- The "Undo" and "Clear" buttons at the top right appear once there is a signature.
- If you store the `ToData()` text instead of a PNG, the signature is redrawn in proportion at every DPI and size; produce PNG and SVG only for placing in a document.
- The output colour does not depend on the theme (`ExportPenColor`); a signature drawn in the dark theme is dark navy in the document.
- For a mandatory signature set `Required = true` and call `OndaValidate.All(this)` when saving; without a signature the field turns red and gets the focus. A new stroke clears the error.

---

[← Guide contents](README.md)

---

## OndaMentionBox

A text box with mentions for the comment stream below records. Typing `@` suggests people and `#` suggests records; the chosen item becomes a chip and is removed with a single Backspace. The text is stored in a form that keeps the mentions (markup), so you can notify the person mentioned and link to the record.

![OndaMentionBox](../images/mention-acik.png)

### Quick start
```csharp
using Onda;

var yorum = new OndaMentionBox { Placeholder = "Yorum yazın, @ ile kişi etiketleyin", MaxLength = 400 };
yorum.AddSource('@', personeller.Select(p => new OndaMentionItem(p.Id, p.AdSoyad, p.Unvan)));
yorum.AddSource('#', aranan => siparisServisi.Ara(aranan, 8)          // a source queried as the user types
    .Select(s => new OndaMentionItem(s.Id, s.No, s.Musteri)));

yorum.Submit += (_, e) =>      // Ctrl+Enter or the Send button
{
    db.Yorumlar.Add(new Yorum { Metin = e.Markup, Duz = e.PlainText });
    foreach (var m in e.Mentions.Where(m => m.Trigger == '@'))
        bildirim.Gonder(m.Id, $"{oturum.Ad} sizi bir yorumda etiketledi");
    yorum.Clear();
};

// to edit a saved comment
yorum.FromMarkup(kayit.Metin);   // "@[Mehmet Aydın](u:u17) for invoice #[FTR-2026-004218](r:FTR-004218)…"
```

### Main properties
| Property / method | Description |
|---|---|
| `AddSource(trigger, items)` / `AddSource(trigger, search)` | A fixed list for a trigger character, or a function that returns suggestions for the typed text. The search ignores Turkish letter differences ("ibrahim" → İbrahim). |
| `ToMarkup()` / `FromMarkup(text)` | Storage format that keeps the mentions. |
| `PlainText`, `Mentions` | Plain text and the list of mentions (`Trigger`, `Id`, `Display`). |
| `Placeholder`, `MaxLength`, `ShowCounter` | Hint while empty, character limit and counter. |
| `ShowSendButton`, `SendText` | The Send button and its text. |
| `SuggestionRows` | Visible rows in the suggestion list (3–10). |
| `Required`, `ReadOnly` | Validated by `OndaValidate.All`. |

### Events
| Event | When |
|---|---|
| `Submit` | Ctrl+Enter or Send. `e.Markup`, `e.PlainText`, `e.Mentions`. |
| `MentionAdded` | When a mention is added. |

### Keyboard
| Key | Action |
|---|---|
| `@`, `#` | Opens the suggestions |
| ↑ ↓, Enter / Tab, Esc | Moves through, picks from and closes the suggestions |
| Enter | New line |
| Ctrl+Enter | Sends |
| Backspace | Deletes the whole chip |
| Ctrl+Z / Ctrl+Y | Undo / redo |

---

## OndaColorPicker

Colour input: the box shows a swatch and the hex code, and you can type the code directly (`#2563EB`, `2563EB`, `#26E`). The drop-down panel has a saturation/brightness square, hue and opacity bars, hex/RGB/HSL entry, a ready palette, recently used colours and an eyedropper that picks a colour from the screen. For tag colours, category colours and theme settings.

![OndaColorPicker](../images/color-acik.png)

### Quick start
```csharp
using Onda;

var renk = new OndaColorPicker
{
    Label = "Etiket rengi",
    Value = Color.FromArgb(37, 99, 235),
    HelperText = "Kutuya #hex yazabilir ya da paneli açabilirsiniz.",
};
renk.ValueChanged += (_, _) => onizleme.BackColor = renk.Value;

var zemin = new OndaColorPicker { Label = "Arka plan", AllowAlpha = true };   // opacity bar
var kurumsal = new OndaColorPicker { Label = "Kurumsal renk" };
kurumsal.CustomColors = new[] { Color.FromArgb(0, 82, 147), Color.FromArgb(230, 0, 18), Color.FromArgb(255, 184, 28) };
```

### Main properties
| Property / method | Description |
|---|---|
| `Value` | The selected colour. |
| `AllowAlpha` | Opacity bar and 8-digit hex (`#RRGGBBAA`). |
| `CustomColors` | Your own colours, shown above the ready palette in the panel. |
| `OndaColorPicker.RecentColors`, `ClearRecentColors()` | Colours picked recently anywhere in the application. |
| `ValueChanged` | When the colour changes. |

`Label`, `HelperText`, `Required` and validation behave as in [OndaInputBase](#ondainputbase-shared-behaviour), like the other inputs. Typing an invalid hex code shows an error.
