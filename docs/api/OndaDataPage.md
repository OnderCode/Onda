# OndaDataPage<T>

Sağlayıcının döndüğü sayfa: satırlar, filtreden geçen toplam satır sayısı ve isteğe bağlı kolon toplamları.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` *(salt okunur)* | `IReadOnlyList<T>` |  | Sayfadaki satırlar. |
| `TotalCount` *(salt okunur)* | `int` |  | Filtreden geçen toplam satır sayısı. |
| `Totals` *(salt okunur)* | `IReadOnlyDictionary<string, double>` |  | Kolon toplamları (kolon adı → toplam); sağlayıcı vermediyse null. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaDataPage(IReadOnlyList<T> items, int totalCount, IReadOnlyDictionary<string, double> totals = null)` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
