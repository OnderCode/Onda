# OndaImportError

İçe aktarma sırasında bir satırdaki bir hücre için bulunan hata.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Column` *(salt okunur)* | `string` |  | Hatalı sütunun başlığı. |
| `Message` *(salt okunur)* | `string` |  | Kullanıcıya gösterilebilir açıklama. |
| `Row` *(salt okunur)* | `int` |  | Dosyadaki satır numarası: başlık satırı 1, ilk veri satırı 2 (Excel/CSV'de görünen numara). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaImportError(int row, string column, string message)` | Hatayı oluşturur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
