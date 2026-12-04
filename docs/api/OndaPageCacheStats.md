# OndaPageCacheStats

Sayfa önbelleğinin anlık sayaçları (canlı gösterge ve testler için).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Cancelled` *(salt okunur)* | `long` |  | İptal edilen istek sayısı. |
| `Fetches` *(salt okunur)* | `long` |  | Sağlayıcıya giden toplam istek sayısı. |
| `Hits` *(salt okunur)* | `long` |  | Önbellekten karşılanan sayfa istekleri. |
| `LastFetchMs` *(salt okunur)* | `double` |  | Son başarılı isteğin süresi (milisaniye). |
| `LoadedPages` *(salt okunur)* | `int` |  | Bellekteki sayfa sayısı. |
| `PendingRequests` *(salt okunur)* | `int` |  | Süren ya da sırada bekleyen istek sayısı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPageCacheStats(int loadedPages, int pendingRequests, long fetches, long hits, long cancelled, double lastFetchMs)` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
