# OndaFormatRule

Koşullu biçim kuralı. Örnek: `OndaFormatRule.LessThan(stokKolonu, 1, OndaFormatTone.Danger)`, `OndaFormatRule.Row(x => ((Urun)x).Pasif, OndaFormatTone.Muted)`.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ApplyToRow` | `bool` | `false` | Koşul tutunca bütün satır biçimlenir (yalnız [`Column`](OndaFormatRule.md) değil). |
| `BackColor` | `Color?` |  | Açık zemin rengi (tonu ezer). |
| `Bold` | `bool` | `false` | Yazı kalın. |
| `Column` | [OndaGridColumn](OndaGridColumn.md) |  | Koşulun değerini okuyacağı ve (satıra uygulanmıyorsa) biçimlenecek kolon. |
| `ForeColor` | `Color?` |  | Açık yazı rengi (tonu ezer). |
| `Tone` | `OndaFormatTone` | `None` | Temadan gelen renk tonu. |
| `When` | `Func<object, bool>` |  | Kolonun ham değeri üzerinde koşul. |
| `WhenRow` | `Func<object, bool>` |  | Satır nesnesi üzerinde koşul (When ile birlikte verilirse ikisi de tutmalı). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `EqualTo(OndaGridColumn column, object value, OndaFormatTone tone, bool applyToRow = false) → OndaFormatRule` *(statik)* | Değer verilen değere eşitse (metinde büyük/küçük harf duyarsız). |
| `GreaterThan(OndaGridColumn column, double limit, OndaFormatTone tone, bool applyToRow = false) → OndaFormatRule` *(statik)* | Sayısal değer `limit`'ten büyükse. |
| `LessThan(OndaGridColumn column, double limit, OndaFormatTone tone, bool applyToRow = false) → OndaFormatRule` *(statik)* | Sayısal değer `limit`'ten küçükse. |
| `Row(Func<object, bool> when, OndaFormatTone tone) → OndaFormatRule` *(statik)* | Satır nesnesi koşulu tutunca bütün satırı biçimler. |
| `Where(OndaGridColumn column, Func<object, bool> when, OndaFormatTone tone, bool applyToRow = false) → OndaFormatRule` *(statik)* | Kolon değeri koşulu tutunca o hücreyi (ya da satırı) biçimler. |

## İlgili türler

### OndaFormatTone

Koşullu biçim tonu: renk temadan alınır, açık ve koyu temada okunur kalır.

| Değer | Açıklama |
|---|---|
| `None` | Ton yok (yalnız açık renkler/kalınlık). |
| `Primary` | Tema ana rengi. |
| `Success` | Başarı (yeşil). |
| `Warning` | Uyarı (sarı/turuncu). |
| `Danger` | Tehlike (kırmızı). |
| `Info` | Bilgi (mavi). |
| `Muted` | Soluk yazı, zemin yok (pasif kayıtlar için). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
