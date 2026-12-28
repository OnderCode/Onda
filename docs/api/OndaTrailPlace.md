# OndaTrailPlace

Kullanıcının değiştirdiği bir yer: hangi kaydın hangi alanı.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Field` *(salt okunur)* | `string` |  | Alanın başlığı. |
| `NewText` *(salt okunur)* | `string` |  | Son değerin ekrandaki yazılışı; bilinmiyorsa null (örneğin değişiklikten vazgeçildi). |
| `OldText` *(salt okunur)* | `string` |  | Değişiklikten önceki değerin ekrandaki yazılışı; bilinmiyorsa null. |
| `Record` *(salt okunur)* | `string` |  | Kaydın adı ("Ürün Koli 40x30"); kayıt bilinmiyorsa sayfanın ya da pencerenin başlığı. |
| `Time` *(salt okunur)* | `DateTime` |  | Son değişikliğin zamanı. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
