# OndaFilter

Grid filtre satırı ifadelerinin çözümleyicisi.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `TryParseNumber(string text, CultureInfo culture, out OndaNumberFilter filter) → bool` | ">1000", "<> 0", "=12,5" gibi ifadeleri çözer. Sayı, verilen kültürün biçimiyle okunur (tr-TR'de 1.250,50). İfade sayısal değilse false döner; o zaman metin araması yapılır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
