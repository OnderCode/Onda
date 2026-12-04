# OndaThemeColor

Renk yardımcıları (arayüzden bağımsız): "#RRGGBB" okuma/yazma ve WCAG kontrastı. Renkler 0xRRGGBB tamsayısıdır.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Contrast(int a, int b) → double` | WCAG kontrast oranı (1 ile 21 arası). |
| `IsReadable(int foreground, int background) → bool` | Normal metin için WCAG AA eşiği (4.5:1) sağlanıyor mu. |
| `Luminance(int rgb) → double` | WCAG göreli parlaklığı (0 siyah, 1 beyaz). |
| `ToHex(int rgb) → string` | "#RRGGBB" (büyük harf). |
| `TryParse(string text, out int rgb) → bool` | "#RRGGBB", "RRGGBB", "#RGB" ve "#RRGGBBAA" (saydamlık atılır) biçimlerini okur; boşlukları yok sayar. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
