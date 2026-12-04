# OndaValues

Grid değerleri için ortak karşılaştırma ve sayı çevirme kuralları (WinForms ve Blazor aynı kuralı kullanır).

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Compare(object a, object b, CultureInfo culture) → int` | Grid sıralama kuralı: boş değerler önce; metinler kültüre göre büyük/küçük harf duyarsız; aynı türler kendi karşılaştırmasıyla; farklı sayı türleri (int ile decimal) sayı olarak; geri kalanı metin olarak. |
| `ToDecimal(object v) → decimal?` | Sayısal değeri decimal'e çevirir; çevrilemezse null. |
| `ToNumber(object v) → double?` | Sayısal değeri double'a çevirir; metin, mantıksal, tarih ve boş değer için null. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
