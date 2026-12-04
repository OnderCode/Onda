# OndaFormat

Türkçe sayı, para ve tarih biçimleri: ekranda, Excel'de ve raporda aynı görünür.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Date(DateTime value) → string` | Tarihi gg.AA.yyyy biçiminde yazar. |
| `Date(DateOnly value) → string` | Tarihi gg.AA.yyyy biçiminde yazar. |
| `DateTimeText(DateTime value) → string` | Tarih ve saati gg.AA.yyyy SS:dd biçiminde yazar. |
| `DayLong(DateOnly value) → string` | Tarihi gün ve ay adıyla yazar (örn. 5 Mart Çarşamba). |
| `Initials(string name) → string` | Ad soyaddan baş harfler: "Abdurrahman Önder" → "AÖ". |
| `Money(decimal value, int decimals = 2) → string` | Tutarı Türkçe biçimde yazar, sonuna ₺ ekler: 1.250,50 ₺. |
| `MoneyShort(decimal value) → string` | Kısa tutar: 1,25 Mn ₺ · 45,3 B ₺ · 9.500 ₺ |
| `Number(decimal value, int decimals = 0) → string` | Sayıyı binlik ayırıcılı ve virgüllü yazar: 1.250,5. |
| `Percent(double ratio, int decimals = 0) → string` | Oranı yüzde olarak yazar (0,25 → %25). |
| `Time(DateTime value) → string` | Saati SS:dd biçiminde yazar. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
