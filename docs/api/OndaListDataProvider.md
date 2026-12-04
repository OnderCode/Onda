# OndaListDataProvider<T>

Bellekteki listeyi sunucu modu sağlayıcısı olarak sunar: filtre ([`OndaFilterTerm`](OndaFilterTerm.md)), arama ve sıralama [`OndaDataView`](OndaDataView.md) motoruyla yapılır, sonuç aynı sorgu biçimi için bir kez hesaplanıp sayfalar ondan kesilir. Testler, küçük/orta veri ve gerçek sağlayıcı yazılmadan önce ekranı denemek için uygundur.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaDataProvider](IOndaDataProvider.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Culture` | `CultureInfo` |  | Sayı/tarih filtrelerinin ve metin görünümünün kültürü (varsayılan: oluşturulduğu andaki kültür). |
| `Items` *(salt okunur)* | `IReadOnlyList<T>` |  | Bütün kayıtlar. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaListDataProvider(IEnumerable<T> items, Func<T, string, object> value = null)` | — |
| `FetchAsync(OndaDataQuery query, CancellationToken cancellationToken) → Task<OndaDataPage<T>>` | Bellekteki listeyi sorguya göre süzer, sıralar ve istenen sayfayı döndürür. |
| `SetItems(IEnumerable<T> items)` | Kayıtları değiştirir; hesaplanmış görünüm atılır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
