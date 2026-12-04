# OndaListView

Hazır liste ekranı: başlık, arama kutusu, Yeni / Düzenle / Sil / Excel düğmeleri ve altında [`OndaGrid`](OndaGrid.md). Çift tık ve Enter düzenleme olayını çağırır; silmeden önce onay sorulur.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPanel](OndaPanel.md) → `Panel`  
**Kılavuz:** [liste-ve-form › OndaListView](../liste-ve-form.md#ondalistview)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ConfirmDelete` | `bool` | `true` | Silmeden önce onay sorulsun (varsayılan açık). |
| `DataSource` | `object` |  | Grid veri kaynağı kısayolu. |
| `DeleteButton` *(salt okunur)* | [OndaButton](OndaButton.md) |  | "Sil" düğmesi. |
| `DeleteMessage` | `string` | `"Seçili kayıt silinsin mi?
Bu işlem geri …"` | Silme onayı metni. |
| `DeleteTitle` | `string` | `"Silme onayı"` | Silme onayı başlığı. |
| `EditButton` *(salt okunur)* | [OndaButton](OndaButton.md) |  | "Düzenle" düğmesi. |
| `ExcelFileName` | `string` | `"Liste"` | Excel dosyasının varsayılan adı (yalnız Pro). |
| `Grid` *(salt okunur)* | [OndaGrid](OndaGrid.md) |  | Alttaki grid; sütunları buradan tanımlayın. |
| `NewButton` *(salt okunur)* | [OndaButton](OndaButton.md) |  | "Yeni" düğmesi (görünürlük, metin gibi ayarlar için). |
| `SearchBox` *(salt okunur)* | [OndaTextBox](OndaTextBox.md) |  | Üstteki arama kutusu. |
| `SearchPlaceholder` | `string` | `"Ara…"` | Arama kutusunun ipucu metni. |
| `SelectedItem` | `object` |  | Seçili kayıt. |
| `Title` | `string` | `""` | Üstteki başlık; boşsa başlık satırı gösterilmez. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `DeleteRequested` | `OndaRowEventArgs` | Silme onaylandıktan sonra; kaydı listeden/kaynaktan kaldırmak olayı dinleyenin işidir. |
| `EditRequested` | `OndaRowEventArgs` | Çift tık, Enter veya "Düzenle" ile; seçili kayıt gelir. |
| `NewRequested` | `EventArgs` | "Yeni" düğmesine basıldığında. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `PerformDelete()` | Seçili kaydı (onay sonrası) silme olayını çağırır; seçim yoksa bir şey yapmaz. |
| `PerformEdit()` | Seçili kayıt için düzenleme olayını çağırır; seçim yoksa bir şey yapmaz. |
| `PerformNew()` | "Yeni" düğmesine basılmış gibi olayı çağırır. |

## İlgili türler

### OndaRowEventArgs

| Özellik | Tür | Açıklama |
|---|---|---|
| `Index` | int | — |
| `Item` | object | — |

> Bu sayfada yalnız `OndaListView` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPanel](OndaPanel.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
