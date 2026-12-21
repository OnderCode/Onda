# OndaGridDesigner

[`OndaGrid`](OndaGrid.md) tasarımcısı: kolonlar Özellikler penceresinden ve akıllı etiketten düzenlenir, koda yazılır; projedeki bir sınıftan tek tıkla kolon üretilir; DataSource bir BindingSource'a bağlanınca kolonlar kendiliğinden gelir; tasarım yüzeyinde grid örnek satırlarla görünür (örnek veri koda yazılmaz).

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControlDesigner](OndaControlDesigner.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DataSource` | `object` | `null` | Bağlanan veri kaynağı (tasarımcıda gölgelenir: koda kullanıcının seçtiği yazılır, yüzeyde örnek satırlar görünür). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `RefreshPreview()` | Tasarım yüzeyindeki grid'i kolonlara göre örnek satırlarla doldurur (yalnız tasarımcıda). |
| `ReplaceColumns(IList<OndaGridColumn> columns)` | Kolonları tek geri alınabilir işlemle değiştirir. |

> Bu sayfada yalnız `OndaGridDesigner` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControlDesigner](OndaControlDesigner.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
