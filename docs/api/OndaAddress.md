# OndaAddress

Türkiye adresi: il, ilçe, mahalle, cadde/sokak/numara ve posta kodu.

**Paket:** `Onda.Core`  
**Kılavuz:** [girisler › OndaAddressPicker, OndaAddress ve OndaTurkey](../girisler.md#ondaaddresspicker-ondaaddress-ve-ondaturkey)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AddressLine` | `string` | `""` | Cadde, sokak, bina ve daire numarası. |
| `District` | `string` | `""` | İlçe adı. |
| `IsEmpty` *(salt okunur)* | `bool` | `true` | Bütün alanlar boş mu? |
| `Neighborhood` | `string` | `""` | Mahalle ya da semt. |
| `PostalCode` | `string` | `""` | 5 haneli posta kodu. |
| `Province` | `string` | `""` | İl adı. |
| `ProvinceCode` *(salt okunur)* | `int?` | `null` | Plaka kodu (il bulunamazsa null). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
