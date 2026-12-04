# OndaContextMenu

Web uygulamalarındaki gibi sağ tık / düğme menüsü: ikon, kısayol metni, başlık, onay işareti, alt menü, tehlikeli öğe, açılış animasyonu ve tam klavye kullanımı (↑↓ → ← Enter Esc, harfle atlama).

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaContextMenu](../kabuk-ve-gezinme.md#ondacontextmenu)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Animated` | `bool` | `true` | Açılış animasyonu (fade + 4 px kayma). |
| `IsOpen` *(salt okunur)* | `bool` | `false` | Menü şu an açık mı. |
| `Items` *(salt okunur)* | `Collection<OndaContextMenuItem>` |  | Menü öğeleri. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Closed` | `EventArgs` | Menü kapanınca. |
| `ItemClicked` | `OndaContextMenuItemEventArgs` | Bir öğe çalıştırıldığında (menü kapandıktan sonra). |
| `Opened` | `EventArgs` | Menü açılınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Add(string text, string icon = "", Action onClick = null, string shortcut = "") → OndaContextMenuItem` | Menüye öğe ekler; `onClick` öğe seçilince çalışır, `shortcut` sağda gösterilen kısayol metnidir. |
| `AddHeader(string text) → OndaContextMenuItem` | Soluk küçük başlık öğesi ekler. |
| `AddKeyed(string text, string icon, Action onClick, Keys shortcut) → OndaContextMenuItem` | Kısayolu `Keys` olarak verilen öğe ekler (metin [`OndaActions.KeyText`](OndaActions.md) ile üretilir). |
| `AddSeparator() → OndaContextMenuItem` | Ayırıcı çizgi ekler. |
| `AddSubMenu(string text, string icon = "") → OndaContextMenuItem` | Alt menülü öğe ekler; alt öğeleri dönen öğenin SubItems koleksiyonuna ekleyin. |
| `Attach(Control control, Func<OndaContextMenu> factory)` *(statik)* | Kontrolde sağ tık (ve Menü tuşu / Shift+F10) ile menü açar; her seferinde yeni menü üretilir. |
| `Close()` | Menüyü (ve açık alt menüleri) kapatır. |
| `Detach(Control control)` *(statik)* | [`Attach`](OndaContextMenu.md) ile bağlanan menüyü kaldırır. |
| `Show(Point screenPoint)` | Ekran koordinatındaki noktada açar. |
| `Show(Control owner, Point clientPoint)` | Kontrolün istemci koordinatındaki noktada açar. |
| `ShowBelow(Control owner, Rectangle anchor)` | Kontrolün istemci alanındaki bir dikdörtgenin (düğme) altında açar. |

## İlgili türler

### OndaContextMenuItemEventArgs

Menü öğesi tıklama verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Item` | OndaContextMenuItem | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
