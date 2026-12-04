# IOndaDataProvider<T>

Sunucu modu veri kaynağı: grid bütün kayıtları belleğe almaz, yalnız ekrandaki sayfaları bu arabirimden ister. Veritabanı, web API ya da hesaplanan veri için kendi sağlayıcınızı yazın; hazırları: [`OndaListDataProvider`](OndaListDataProvider.md) (bellekteki liste) ve [`OndaQueryableDataProvider`](OndaQueryableDataProvider.md) (IQueryable / EF Core).

Aynı anda birden çok çağrı gelebilir (önden yükleme); sağlayıcı iş parçacığı güvenli olmalı ya da [`OndaPageCache`](OndaPageCache.md)'in eşzamanlı istek sınırını 1'de bırakın (varsayılan). İptal edilen istekte `OperationCanceledException` fırlatmak doğrudur; grid bunu hata saymaz.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `FetchAsync(OndaDataQuery query, CancellationToken cancellationToken) → Task<OndaDataPage<T>>` | Sorgunun istediği sayfayı ve filtreden geçen toplam satır sayısını döner. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
