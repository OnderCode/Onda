# OndaUndo

Form genelinde geri al / yinele: [`Attach`](OndaUndo.md) kökün altındaki Onda giriş kontrollerinin değişikliklerini bir [`OndaUndoStack`](OndaUndoStack.md)'e yazar; Ctrl+Z, Ctrl+Y ve Ctrl+Shift+Z formun her yerinde çalışır. `var session = OndaUndo.Attach(this); OndaUndo.BindButtons(undoButton, redoButton, session.Stack);`

**Paket:** `Onda.WinForms`  
**Kılavuz:** [gelistirici-araclari › Geri al ve yinele (OndaUndo)](../gelistirici-araclari.md#geri-al-ve-yinele-ondaundo)

## Metotlar

| Metot | Açıklama |
|---|---|
| `Attach(Control root, OndaUndoStack stack = null) → OndaUndoSession` | `root` altındaki OndaTextBox, OndaNumericUpDown, OndaDatePicker, OndaTimePicker, OndaDateRangePicker, OndaLookup/OndaComboBox, OndaCheckBox/OndaSwitch/OndaRadio, OndaSegmented, OndaTagBox ve OndaRating değişikliklerini kaydeder. Sonradan eklenen kontroller de izlenir. `stack` verilmezse yeni bir yığın kurulur. |
| `BindButtons(OndaButton undoButton, OndaButton redoButton, OndaUndoStack stack) → IDisposable` | Düğmeleri yığına bağlar: tıklayınca geri al / yinele; `CanUndo`/`CanRedo`'ya göre etkin ya da pasif olur. Bağı kaldırmak için dönen nesneyi kapatın. |
| `BindButtons(OndaToolbarButton undoButton, OndaToolbarButton redoButton, OndaUndoStack stack) → IDisposable` | Araç çubuğu düğmeleri için [`BindButtons`](OndaUndo.md); ipucu yığının "Geri al: …" metnini gösterir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
