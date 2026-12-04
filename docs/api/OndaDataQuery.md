# OndaDataQuery

Sunucu modunda bir sayfanın isteği: hangi satırlar ([`Skip`](OndaDataQuery.md)/[`Take`](OndaDataQuery.md)), hangi sırayla ([`Sorts`](OndaDataQuery.md)), hangi kolon filtreleri ([`Filters`](OndaDataQuery.md), grid filtre satırı sözdizimi: `>1000`, `100..500`, `<>0`, `ist*`) ve hangi arama metniyle ([`Search`](OndaDataQuery.md), çok kelimeli). Değiştirilemez; `With…` yöntemleri yeni kopya döner. Değer eşitliği vardır ve [`ToString`](OndaDataQuery.md) önbellek anahtarıdır.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Filters` *(salt okunur)* | `IReadOnlyDictionary<string, string>` |  | Kolon filtreleri: kolon adı → ifade (boş ifade içermez). |
| `Search` *(salt okunur)* | `string` | `""` | Arama metni (kırpılmış; boş olabilir). |
| `SearchColumns` *(salt okunur)* | `IReadOnlyList<string>` |  | Aramanın baktığı kolonlar; boşsa sağlayıcı kendi varsayılanını kullanır. |
| `SearchWords` *(salt okunur)* | `string[]` |  | Arama metninin kelimeleri (boşluklardan bölünmüş, katlanmamış). |
| `ShapeKey` *(salt okunur)* | `string` | `""` | Sayfa bilgisi (Skip/Take) olmadan önbellek anahtarı. |
| `Skip` *(salt okunur)* | `int` | `0` | Atlanacak satır sayısı. |
| `Sorts` *(salt okunur)* | `IReadOnlyList<OndaSortField>` |  | Sıralama ölçütleri; boşsa sağlayıcının doğal sırası. |
| `Take` *(salt okunur)* | `int` | `100` | İstenen satır sayısı (sayfa boyu). |
| `TotalColumns` *(salt okunur)* | `IReadOnlyList<string>` |  | Toplamı istenen kolonlar. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaDataQuery(int skip, int take, IEnumerable<OndaSortField> sorts = null, IEnumerable<KeyValuePair<string, string>> filters = null, string search = null, IEnumerable<string> searchColumns = null, IEnumerable<string> totalColumns = null)` | — |
| `SameShape(OndaDataQuery other) → bool` | Sayfa dışındaki her şey (sıralama, filtre, arama, kolonlar) aynı mı. Aynı biçimdeki sorgular aynı toplam satır sayısını verir; sayfa önbelleği biçim değişince geçersiz olur. |
| `ThenBy(string column, bool descending = false) → OndaDataQuery` | Var olan sıralamanın sonuna ikincil ölçüt ekler (aynı kolon varsa yönü güncellenir). |
| `WithFilter(string column, string expression) → OndaDataQuery` | Kolon filtresi koyar; boş ifade o kolonun filtresini kaldırır. |
| `WithPage(int skip, int take) → OndaDataQuery` | Aynı sorgunun başka bir sayfası. |
| `WithSearch(string search, IEnumerable<string> columns = null) → OndaDataQuery` | Arama metnini değiştirir. |
| `WithSort(string column, bool descending = false) → OndaDataQuery` | Sıralamayı tek kolona çevirir (null ya da boş: sıralamayı kaldırır). |
| `WithTotals(IEnumerable<string> columns) → OndaDataQuery` | Toplamı istenen kolonları değiştirir. |
| `WithoutFilters() → OndaDataQuery` | Bütün kolon filtrelerini kaldırır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
