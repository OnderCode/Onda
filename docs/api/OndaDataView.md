# OndaDataView<TItem, TColumn>

Grid'in arayüzden bağımsız veri motoru: kolon filtreleri (`>1000`, `ist`), çok kelimeli Türkçe arama, kararlı sıralama ve toplamlar. WinForms ve Blazor grid'i aynı motoru kullanır; böylece aynı veride aynı satırları gösterir.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Culture` | `CultureInfo` |  | Sayısal filtrelerin ve metin sıralamasının kültürü (varsayılan: o anki kültür). |
| `FilterCount` *(salt okunur)* | `int` |  | Filtresi olan kolon sayısı. |
| `Items` *(salt okunur)* | `IReadOnlyList<TItem>` |  | Son [`Refresh`](OndaDataView.md) sonucu: filtrelenmiş ve sıralanmış satırlar. |
| `SearchColumns` | `IReadOnlyList<TColumn>` |  | Aramanın baktığı kolonlar. |
| `SearchText` | `string` |  | Arama metni. Her kelime, [`SearchColumns`](OndaDataView.md) kolonlarından en az birinde geçmelidir. |
| `SearchWords` *(salt okunur)* | `IReadOnlyList<string>` |  | Aramanın katlanmış kelimeleri (vurgulama için [`OndaText.Highlights`](OndaText.md)'a verilir). |
| `SortColumn` *(salt okunur)* | `TColumn` |  | Etkin sıralama kolonu; null ise kaynak sırası. |
| `SortDescending` *(salt okunur)* | `bool` |  | Sıralama azalan mı; kolon yoksa her zaman false. |
| `Source` *(salt okunur)* | `IReadOnlyList<TItem>` |  | Bütün kayıtlar (filtresiz). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaDataView(Func<TItem, TColumn, object> value, Func<TItem, TColumn, string> text)` | — |
| `ClearFilters()` | Bütün kolon filtrelerini kaldırır (arama kalır). |
| `Refresh() → IReadOnlyList<TItem>` | Filtre, arama ve sıralamayı uygular; sonucu [`Items`](OndaDataView.md) içine yazar ve döner. |
| `SetFilter(TColumn column, string expression, bool numeric = false)` | Kolon filtresi koyar (boş ifade filtreyi kaldırır). Sayısal kolonda `>1000`, `<>0`, `=12,5` karşılaştırma olarak, diğer her şey Türkçe duyarsız "içerir" araması olarak uygulanır. İfade burada bir kez çözülür. |
| `SetSource(IEnumerable<TItem> items)` | Kayıtları değiştirir. Sonucu görmek için [`Refresh`](OndaDataView.md) çağırın. |
| `Sort(TColumn column, bool descending = false)` | Kolona göre sıralar (null: kaynak sırasına döner). Eşit değerler kaynak sırasını korur. |
| `Sum(TColumn column) → double` | Görünen satırlarda kolonun toplamı (sayı olmayan ve boş değerler 0 sayılır). |
| `SumDecimal(TColumn column) → decimal` | Para gibi kuruş hassasiyeti gereken toplamlar için [`Sum`](OndaDataView.md)'ın decimal hali. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
