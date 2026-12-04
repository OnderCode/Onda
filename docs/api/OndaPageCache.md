# OndaPageCache<T>

Sunucu modunun sayfa önbelleği: son [`Capacity`](OndaPageCache.md) sayfayı tutar (en eski kullanılan atılır), aynı sorgu biçimi için bir sayfayı ikinci kez istemez, aynı anda istenen sayfayı tek isteğe indirir, kaydırma yönünde bir sonraki sayfayı önceden ister, ekrandan çıkan sayfaların süren isteklerini `CancellationToken` ile iptal eder. Sorgu biçimi ([`OndaDataQuery.ShapeKey`](OndaDataQuery.md)) değişince her şey geçersiz olur.

Olaylar, çağıranın eşitleme bağlamında (WinForms'ta arayüz iş parçacığı) tetiklenir. Sağlayıcı iş parçacığı havuzunda çağrılır, böylece eşzamanlı yazılmış bir sağlayıcı da arayüzü dondurmaz.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Capacity` *(salt okunur)* | `int` |  | Bellekte tutulan en fazla sayfa. |
| `IsBusy` *(salt okunur)* | `bool` |  | Süren istek var mı. |
| `LastError` *(salt okunur)* | `Exception` |  | Son hata (yeniden denenene ya da sorgu değişene kadar); yoksa null. |
| `PageSize` *(salt okunur)* | `int` |  | Sayfa boyu (satır). |
| `Provider` *(salt okunur)* | `IOndaDataProvider<T>` |  | Veri sağlayıcı. |
| `Query` *(salt okunur)* | [OndaDataQuery](OndaDataQuery.md) |  | Geçerli sorgu biçimi (Skip = 0, Take = [`PageSize`](OndaPageCache.md)). |
| `Stats` *(salt okunur)* | [OndaPageCacheStats](OndaPageCacheStats.md) |  | Anlık sayaçlar. |
| `TotalCount` *(salt okunur)* | `int?` |  | Filtreden geçen toplam satır; ilk sayfa gelene kadar null. |
| `Totals` *(salt okunur)* | `IReadOnlyDictionary<string, double>` |  | Sağlayıcının verdiği kolon toplamları (yoksa null). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `PageFailed` | `OndaDataLoadEventArgs` | Sağlayıcı istisna fırlatınca (iptal hata sayılmaz). |
| `PageLoaded` | `OndaDataLoadEventArgs` | Bir sayfa gelince. |
| `PageLoading` | `OndaDataLoadEventArgs` | Bir sayfa istenmeye başlayınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPageCache(IOndaDataProvider<T> provider, int pageSize = 100, int capacity = 12, int maxConcurrentFetches = 1)` | — |
| `EnsureRange(int firstIndex, int lastIndex) → int` | Ekrandaki satır aralığını bildirir: eksik sayfaları ister, kaydırma yönündeki bir sonraki sayfayı önceden ister ve artık gerekmeyen sayfaların süren isteklerini iptal eder. Her çizimde çağrılabilir; gereksiz istek göndermez. İstenen sayfa sayısını döner. |
| `GetPageAsync(int page) → Task<OndaDataPage<T>>` | Sayfayı ister ve gelmesini bekler; bellekteyse hemen döner, istek sürüyorsa aynı isteği bekler. İptal ya da sorgu değişirse null. |
| `IndexOf(T item, IEqualityComparer<T> comparer = null) → int` | Bellekteki satırlar arasında öğenin satır numarası (yoksa -1). |
| `Invalidate()` | Bütün sayfaları atar ve süren istekleri iptal eder (veri değişince); sorgu aynı kalır. |
| `IsPageLoaded(int page) → bool` | Sayfa bellekte mi. |
| `IsPageLoading(int page) → bool` | Sayfa için istek sürüyor mu. |
| `PageAge(int page) → long` | Sayfanın gelişinden bu yana geçen süre (ms); sayfa yoksa -1. Yerine oturma animasyonu için. |
| `PageOf(int index) → int` | Satırın sayfa numarası. |
| `Retry()` | Hatalı sayfaları yeniden ister (ekrandaki aralık son [`EnsureRange`](OndaPageCache.md) çağrısından alınır). |
| `SetQuery(OndaDataQuery query) → bool` | Sorgu biçimini değiştirir. Biçim değiştiyse (sayfa dışında bir şey) bütün sayfalar atılır, süren istekler iptal edilir ve true döner; aynıysa hiçbir şey yapmaz. Sorgunun Skip/Take değerleri önemsizdir. |
| `TryGetItem(int index, out T item) → bool` | Satır bellekteyse döner (kullanım zamanını tazeler). |

## İlgili türler

### OndaDataLoadEventArgs

Sayfa yükleme olayının bilgisi (grid'in `DataLoading`, `DataLoaded`, `DataError` olayları da bunu taşır).

| Özellik | Tür | Açıklama |
|---|---|---|
| `ElapsedMs` | double | Sağlayıcı çağrısının süresi (milisaniye). |
| `Error` | Exception | Sağlayıcının fırlattığı istisna (hata olayında). |
| `Page` | int | Sayfa numarası (0'dan). |
| `Query` | OndaDataQuery | İstenen sayfanın sorgusu. |
| `Rows` | int | Gelen satır sayısı. |
| `TotalCount` | int | Filtreden geçen toplam satır sayısı (bilinmiyorsa -1). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
