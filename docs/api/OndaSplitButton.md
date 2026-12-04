# OndaSplitButton

Bölünmüş düğme: solda ana eylem, sağdaki ok ile açılan menü ("Kaydet ▾ → Kaydet ve kapat / Kaydet ve yeni"). Görünüm, boyut, ikon, kısayol gösterimi ve yükleniyor durumu [`OndaButton`](OndaButton.md) ile aynıdır; menü [`OndaContextMenu`](OndaContextMenu.md) ile açılır. Alt+↓ ya da F4 menüyü klavyeyle açar. [`RememberLast`](OndaSplitButton.md) açıksa son seçilen öğe ana eylem olur.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaButton](OndaButton.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaSplitButton](../geri-bildirim.md#ondasplitbutton)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `IsMenuOpen` *(salt okunur)* | `bool` | `false` | Menü açık mı. |
| `Items` *(salt okunur)* | `Collection<OndaContextMenuItem>` |  | Ok ile açılan menünün öğeleri. |
| `LastItem` *(salt okunur)* | [OndaContextMenuItem](OndaContextMenuItem.md) |  | [`RememberLast`](OndaSplitButton.md) ile ana eylem yapılmış öğe (yoksa null). |
| `MoreText` | `string` | `"Diğer seçenekler"` | Ok düğmesinin ipucu ve ekran okuyucu adı (boşsa dil metni). |
| `RememberLast` | `bool` | `false` | Son seçilen menü öğesi ana eylem olur: düğmenin metni ve ikonu o öğeye döner, ana bölüme basmak onu çalıştırır. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ButtonClick` | `EventArgs` | Ana düğmeye (okun solundaki bölüme) basılınca. `Click` ile birlikte tetiklenir. |
| `ItemClick` | `OndaContextMenuItemEventArgs` | Menüden bir öğe seçilince (öğenin kendi [`OndaContextMenuItem.Click`](OndaContextMenuItem.md) olayından sonra). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddItem(string text, string icon = "", Action onClick = null, string shortcut = "") → OndaContextMenuItem` | Menüye metin, ikon ve eylemle öğe ekler. |
| `AddSeparator()` | Menüye ayırıcı çizgi ekler. |
| `ResetLast()` | Hatırlanan öğeyi unutur; düğme özgün metnine ve ikonuna döner. |
| `ShowMenu()` | Menüyü düğmenin altında açar. |

## İlgili türler

### OndaContextMenuItemEventArgs

Menü öğesi tıklama verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Item` | OndaContextMenuItem | — |

> Bu sayfada yalnız `OndaSplitButton` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaButton](OndaButton.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
