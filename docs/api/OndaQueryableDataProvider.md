# OndaQueryableDataProvider<T>

`IQueryable` üzerinde sunucu modu sağlayıcısı: grid sorgusunu `Where`/`OrderBy`/`Skip`/`Take` ifade ağacına çevirir; EF Core, LINQ to DB gibi sağlayıcılar bunu doğrudan SQL'e dönüştürür. Filtre satırı sözdizimi (`>1000`, `100..500`, `<>0`, `ist*`, `=Ankara`, `03.2026`, `>=01.01.2026`) türüne göre sayı karşılaştırması, aralık, metin (Contains/StartsWith) ve tarih aralığı olur. Değerler sabit değil parametre olarak gömülür (SQL sorgu planı yeniden kullanılır). EF Core bağımlılığı yoktur.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaDataProvider](IOndaDataProvider.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CacheTotalCount` | `bool` |  | Aynı filtre/arama için toplam satır sayısı ve toplamlar bir kez sorgulanır (varsayılan açık). Veri değişince [`Invalidate`](OndaQueryableDataProvider.md). |
| `Culture` | `CultureInfo` |  | Filtre ifadelerindeki sayı ve tarihlerin kültürü (varsayılan: oluşturulduğu andaki kültür). |
| `KeyColumn` | `string` |  | Sayfalamanın kararlı olması için son sıralama ölçütü olarak eklenen anahtar kolon. null ise `Id` ya da `<Tür>Id` özelliği aranır; bulunamazsa eklenmez. Boş metin: hiç eklenmez. |
| `Source` *(salt okunur)* | `IQueryable<T>` |  | Sorgulanan kaynak. |
| `TextMode` | `OndaTextMode` |  | Metin filtresi ve aramanın çevrilme biçimi. |
| `UsesFoldedText` *(salt okunur)* | `bool` |  | Etkin metin çevirme biçimi (Auto çözülmüş). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaQueryableDataProvider(IQueryable<T> source)` | — |
| `Apply(OndaDataQuery query) → IQueryable<T>` | Filtre + arama + sıralama + Skip/Take: sağlayıcıya gidecek tam sorgu. |
| `ApplyFilters(IQueryable<T> source, OndaDataQuery query) → IQueryable<T>` | Kaynağa filtre ve aramayı uygular (sıralama ve sayfa yok). |
| `ApplySort(IQueryable<T> source, OndaDataQuery query) → IQueryable<T>` | Sıralamayı uygular; sona kararlı sayfalama için [`KeyColumn`](OndaQueryableDataProvider.md) eklenir. |
| `BuildPredicate(OndaDataQuery query) → Expression<Func<T, bool>>` | Filtre ve aramanın `Where` koşulu; ikisi de boşsa null. |
| `FetchAsync(OndaDataQuery query, CancellationToken cancellationToken) → Task<OndaDataPage<T>>` | Sorguyu `IQueryable` kaynağına uygular (süzme, sıralama, sayfalama) ve sayfayı döndürür. |
| `Invalidate()` | Saklanan toplam satır sayısını ve toplamları atar (kayıt eklenip silindikten sonra). |
| `SumSelector(string column) → Expression<Func<T, double?>>` | Kolon toplamı için seçici: `x => (double?)x.Kolon`. |

## İlgili türler

### OndaTextMode

Metin filtresi ve aramanın ifade ağacına nasıl çevrileceği.

| Değer | Açıklama |
|---|---|
| `Auto` | Kaynak bellekteyse (`EnumerableQuery`) `OndaTextMode.Folded`, değilse `OndaTextMode.Database`. |
| `Database` | `Contains`/`StartsWith`/`==`: EF Core gibi sağlayıcılar SQL'e çevirir (LIKE); harf duyarlılığı veritabanı harmanlamasına bağlıdır. |
| `Folded` | Türkçe harf duyarsız ([`OndaText.Fold`](OndaText.md)); yalnız bellekteki kaynaklar için (SQL'e çevrilemez). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
