# OndaImportResult<T>

Eşleştirme sonucu: aktarılabilen kayıtlar ve hatalar.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ErrorRows` *(salt okunur)* | `ISet<int>` |  | Hatası olan satır numaraları (başlık = 1). |
| `Errors` *(salt okunur)* | `IReadOnlyList<OndaImportError>` |  | Hatalar (satır, sütun, ileti). Hatalı satırlar [`Items`](OndaImportResult.md) içine girmez. |
| `ItemRows` *(salt okunur)* | `IReadOnlyList<int>` |  | [`Items`](OndaImportResult.md) ile aynı sırada, kaydın geldiği dosya satırı numaraları (başlık = 1). |
| `Items` *(salt okunur)* | `IReadOnlyList<T>` |  | Hatasız satırlardan üretilen kayıtlar. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
