# OndaContextMenuItem

Bağlam menüsü öğesi: normal, ayırıcı, başlık, onaylı, alt menülü ya da tehlikeli.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CheckOnClick` | `bool` | `false` | Tıklanınca [`Checked`](OndaContextMenuItem.md) değerini tersler. |
| `Checked` | `bool` | `false` | Solda onay işareti gösterir. |
| `Danger` | `bool` | `false` | Tehlikeli işlem (Sil gibi): Danger renginde çizilir. |
| `Enabled` | `bool` | `true` | Öğe seçilebilir mi; false ise soluk çizilir. |
| `Icon` | `string` | `""` | Segoe Fluent/MDL2 ikon glifi. |
| `IsHeader` *(salt okunur)* | `bool` | `false` | Öğe başlık mı. |
| `IsSeparator` *(salt okunur)* | `bool` | `false` | Öğe ayırıcı çizgi mi. |
| `Shortcut` | `string` | `""` | Sağda gösterilen kısayol metni (örn. "Ctrl+C"). |
| `SubItems` *(salt okunur)* | `Collection<OndaContextMenuItem>` |  | Alt menü öğeleri; doluysa öğe ▸ ile alt menü açar. |
| `Tag` | `object` |  | Öğeye iliştirilen serbest veri. |
| `Text` | `string` | `""` | Öğenin yazısı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Click` | `EventArgs` | Öğe çalıştırılınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaContextMenuItem(string text, string icon = "", Action onClick = null, string shortcut = "")` | — |
| `Header(string text) → OndaContextMenuItem` *(statik)* | Soluk küçük başlık öğesi. |
| `Separator() → OndaContextMenuItem` *(statik)* | Ayırıcı çizgi öğesi. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
