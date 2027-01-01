# Onda in the Visual Studio designer

Onda controls are first-class in the Visual Studio form designer: you drag and drop them, set them up from the smart tag, and the code is written to `.Designer.cs`.

## Smart tag

When you select an Onda control a small arrow appears at its top right corner. Clicking it gives:

- the most used properties of the control (text, kind and icon on a button; label, help text and required on an input…),
- **Koyu temada göster** (show in the dark theme): draws all Onda controls in the designer in the dark theme (not written to code),
- **Üst kapsayıcıyı doldur** (fill the parent container) / in a form layout **yukarı/aşağı taşı** (move up/down).

Icon properties open a list to choose from by name ("Save", "Delete", "Search"…). In code the same icons are used through the `OndaIcons` constants:

```csharp
btnKaydet.Icon = OndaIcons.Save;
```

## Grid: columns from a class

1. Open the smart tag of the grid on the form (it opens by itself when a grid is dropped).
2. Choose a class from the **Veri sınıfı** (data class) list (public classes compiled in the project; build the project once if the list is empty).
3. **Sınıftan kolonları üret** (generate columns from the class).

Each property gets a column: `decimal` amounts (if the name contains "Tutar", "Fiyat", "Bakiye", "Toplam"…) in money format, dates as dates, `bool` as a check box, numbers aligned right. The header comes from `[DisplayName("…")]` / `[Display(Name = "…")]`, otherwise from splitting the name ("MusteriAdi" → "Musteri Adi"). The first text column fills the remaining width.

On the design surface the grid appears with **sample rows**, which are not written to code. To turn them off use "Örnek satırlarla göster" (show sample rows) in the smart tag.

If you bind `DataSource` to a `BindingSource` in the Properties window and the grid has no columns, they are created by the same rules. To edit columns by hand use **Kolonları düzenle…** (edit columns) or `Columns` in the Properties window.

## Form layout: a bound form from a class

Every control dropped on an `OndaFormLayout` becomes a labelled field. The settings of the field appear in the Properties window of the control, in the **Onda yerleşim** (Onda layout) category:

| Property | Meaning |
|---|---|
| `LayoutLabel on formLayout` | Label of the field |
| `LayoutSpan on formLayout` | How many columns it spans (when `Columns` > 1) |
| `LayoutRequired on formLayout` | Required field (`*` in the label) |
| `LayoutHint on formLayout` | Description below the field |
| `LayoutOrder on formLayout` | Order in the form |

**Sınıftan form alanlarını üret** (generate form fields from the class) in the smart tag adds the right control for each property of the selected class:

| Property type | Control | Bound property |
|---|---|---|
| `string`, `Guid`, `enum` | `OndaTextBox` | `Text` |
| `int`, `long`… | `OndaNumericUpDown` (0 decimals) | `Value` |
| `decimal`, `double` | `OndaNumericUpDown` (2 decimals) | `Value` |
| `DateTime` | `OndaDatePicker` | `Value` |
| `TimeSpan` | `OndaTimePicker` | `Value` |
| `bool` | `OndaSwitch` | `Checked` |

If **Alanları BindingSource ile bağla** (bind fields with a BindingSource) is on, a `BindingSource` bound to that class is looked up on the form, or created, and each field is bound to it. At run time one line is enough:

```csharp
musteriKaynak.DataSource = musteri;   // the fields are filled, and what is typed is written back to the object
```

All generation is undone in a single step (Ctrl+Z).

## Alignment

While being dragged, Onda inputs, labels and buttons give text baseline snap lines: when you bring a label next to an input box, their texts sit on the same line.

## Templates

```
dotnet new install C:\Onda\paketler\Onda.Templates.1.16.0.nupkg   # from the zip downloaded from the site
dotnet new onda-form -n MusteriFormu        # card + form layout + Save/Cancel
dotnet new onda-listform -n MusteriListesi  # grid + buttons, async loading, persistent layout
dotnet new onda-app -n Uygulamam            # a full application with a side menu
```

The item templates also appear in the **Add New Item** window of Visual Studio.

## Design Studio

`samples/Onda.Studio` is a small designer that runs on the design infrastructure Visual Studio uses (DesignSurface): you add components from the left, try the smart tags, and see the Properties window on the right and, in the **Kod** (code) tab, the live code Visual Studio would write to `.Designer.cs`. "Örnek ekran" (sample screen) builds a bound form and columns from a customer class with one click.

## Limits

- In .NET 8/10 projects the Visual Studio designer runs in a separate process. The smart tags, column editor and extender properties were written to work in that process too, but trying them by hand in the Visual Studio UI is recommended; in .NET Framework 4.8 projects the designer runs inside Visual Studio. The smart tags are in Turkish only.
- Generating columns and fields uses simple types only; collections and nested classes are skipped.
