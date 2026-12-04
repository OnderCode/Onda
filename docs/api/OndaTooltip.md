# OndaTooltip

Modern ipucu: koyu yuvarlak balon, küçük ok, ~500 ms bekleme sonrası fade; isteğe bağlı başlık, açıklama ve kısayol. Aynı anda tek ipucu görünür; standart ToolTip kullanılmaz.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaTooltip](../kabuk-ve-gezinme.md#ondatooltip)

## Metotlar

| Metot | Açıklama |
|---|---|
| `Hide()` | İpucunu gizler ve bekleyen isteği iptal eder. |
| `Remove(Control control)` | [`Set`](OndaTooltip.md) ile verilen ipucunu kaldırır. |
| `Set(Control control, string text, string title = null, string shortcut = null)` | Kontrolün üzerine gelinince ipucu gösterir. Boş metin ipucunu kaldırır. |
| `Show(Control owner, Rectangle area, string text, string title = null, int delayMs = 500, string shortcut = null, OndaTooltipPlacement placement = OndaTooltipPlacement.Auto)` | Kontrol içindeki bir alan için ipucu ister (sahibi kendi MouseMove'unda çağırır). Aynı alan için tekrar çağrı bekleme süresini sıfırlamaz. |

## İlgili türler

### OndaTooltipPlacement

İpucunun öğeye göre yeri.

| Değer | Açıklama |
|---|---|
| `Auto` | Balon öğenin altında ya da üstünde, sığdığı yerde açılır. |
| `Right` | Balon öğenin sağında açılır; sığmazsa otomatik yerleşime döner. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
