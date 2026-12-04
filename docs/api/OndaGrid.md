# OndaGrid

Sanal çizimli veri tablosu: filtre satırı, çoklu kelime arama (vurgulu), sıralama, satır içi düzenleme ve değişiklik takibi, toplamlar, rozet/ilerleme/onay hücreleri, yumuşak kaydırma ve kolon boyutlandırma. List<T>, BindingList, DataTable destekler. Gruplama (grup toplamlarıyla) ve Excel'e aktarma Onda Pro'dadır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaSkeleton ve OndaGrid.IsLoading](../geri-bildirim.md#ondaskeleton-ve-ondagridisloading)  
**Kılavuz:** [geri-bildirim › OndaGrid yükleme durumu](../geri-bildirim.md#ondagrid-yükleme-durumu)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllRows` *(salt okunur)* | `IReadOnlyList<object>` |  | Filtreden bağımsız, gridin tuttuğu bütün kayıtlar. |
| `AllowColumnReorder` | `bool` | `true` | Başlığı sürükleyerek kolon sırasını değiştirmeye izin verir. |
| `AllowEdit` | `bool` | `false` | Satır içi düzenleme: F2, Enter, çift tık veya doğrudan yazmaya başlayınca hücre düzenlenir. ←/→ hücre değiştirir, Tab sonraki hücre, Esc vazgeçer. Onay kutuları tek tıkla değişir. |
| `AllowRowReorder` | `bool` | `false` | Satırlar fareyle (tutamaç ya da satırın herhangi bir yeri) ve Alt+↑/↓ ile yeniden sıralanabilir. Sıralama, filtre, arama ve gruplama açıkken devre dışıdır. |
| `AutoGenerateColumns` | `bool` | `true` | Kolon tanımlanmamışsa veri kaynağının özelliklerinden kolonları kendiliğinden üretir. |
| `AutoSelectFirst` | `bool` | `false` | Filtre sonrası seçim yoksa ilk satırı seç. |
| `ChangeCount` *(salt okunur)* | `int` | `0` | Kaydedilmemiş hücre değişikliği olan satır sayısı. |
| `Columns` *(salt okunur)* | `List<OndaGridColumn>` |  | Grid kolonları; veri bağlanmadan önce doldurulur. |
| `CurrencySymbol` | `string` | `"₺"` | `OndaColumnKind.Money` kolonlarında tutarın yanında gösterilen para birimi simgesi; boşsa simge yazılmaz. |
| `DataProvider` *(salt okunur)* | `object` |  | Sunucu modundaki sağlayıcı ([`IOndaDataProvider`](IOndaDataProvider.md)); kapalıysa null. |
| `DataSource` | `object` |  | Gösterilecek kayıtlar (liste, `DataTable` vb.); atanınca grid yenilenir. |
| `DetailGridSetup` | `Action<OndaGrid>` |  | Her açılan detay grid'ini yapılandırır (kolon ekleme, toplam...). DataSource bundan sonra atanır; kolon eklenmezse otomatik üretilir. Kolonlardan biri toplam gösteriyorsa alt çubuk kendiliğinden açılır. |
| `DetailSource` | `Func<object, object>` |  | Satır nesnesinden detay listesini verir (DataSource'un kabul ettiği her şey: List, DataTable, DataView...). Atandığında her satırın soluna ▸/▾ oku gelir; açılan satırın altında iç bir OndaGrid çizilir. null: ana-detay kapalı. Değişince açık detaylar kapanır. |
| `EmptyText` | `string` | `""` | Boş listede görünen yazı; boş bırakılırsa [`OndaStrings.NoRecords`](OndaStrings.md). |
| `FrozenColumnCount` | `int` | `0` | Soldaki ilk N görünür kolon yatay kaydırmada yerinde kalır (çok geniş kullanılırsa gridin yarısından fazlasını kaplayanlar sabitlenmez). |
| `HasChanges` *(salt okunur)* | `bool` | `false` | Kaydedilmemiş hücre değişikliği var mı. |
| `HasDetails` *(salt okunur)* | `bool` | `false` | Ana-detay açık mı ([`DetailSource`](OndaGrid.md) atanmış mı). |
| `HeaderHeight` | `int` | `42` | Kolon başlık satırının yüksekliği (piksel). |
| `HoverSelect` | `bool` | `false` | Fare üzerindeki satırı seçer (açılır listeler için). |
| `IsLoading` | `bool` | `false` | true iken veri satırları yerine iskelet satırlar çizilir (başlık ve filtre satırı normal kalır), alt bilgi [`LoadingText`](OndaGrid.md) olur; erişilebilirlikte Busy durumu bildirilir. Veri gelince false yapın. |
| `IsServerMode` *(salt okunur)* | `bool` | `false` | Sunucu modu açık mı. |
| `LoadingText` | `string` | `"Yükleniyor…"` | Yükleniyor durumunda alt bilgide görünen yazı. |
| `RowCount` *(salt okunur)* | `int` | `0` | Filtre ve aramadan geçen kayıt sayısı. |
| `RowHeight` | `int` | `38` | Satır yüksekliği (piksel); en az 20. |
| `RowReorderBlocked` *(salt okunur)* | `bool` | `false` | Sürükleme şu an engelli mi (AllowRowReorder açık ama sıralama/filtre/arama etkin). |
| `RowReorderBlockedReason` *(salt okunur)* | `string` | `null` | AllowRowReorder açıkken sürüklemeyi engelleyen neden (sıralama/filtre/arama/gruplama); engel yoksa null. |
| `RowReorderBlockedText` | `string` | `"Sıralama, filtre veya arama açıkken satı…"` | Sürükleme engelliyken kullanıcıya gösterilecek neden; boşsa varsayılan Türkçe metin. |
| `RowTint` | `Func<object, Color?>` |  | Satıra özel arka plan tonu (örn. riskli kayıtlar kırmızımsı). |
| `SearchText` | `string` | `""` | Bütün kolonlarda arar. Boşlukla ayrılan her kelime bir yerde geçmeli. |
| `SelectedIndex` | `int` | `-1` | Ekrandaki satır sırası (grup başlıkları dahil). |
| `SelectedItem` | `object` |  | Seçili kayıt (grup başlığı seçiliyse null). |
| `ServerQuery` *(salt okunur)* | [OndaDataQuery](OndaDataQuery.md) |  | Sunucu modunda sağlayıcıya giden geçerli sorgu (sayfa bilgisi hariç); kapalıysa null. |
| `ServerStats` *(salt okunur)* | [OndaPageCacheStats](OndaPageCacheStats.md) |  | Sunucu modunda sayfa önbelleğinin sayaçları (yüklenen sayfa, istek, isabet, son süre). |
| `ShowBorder` | `bool` | `true` | Gridin dış çerçevesini çizer. |
| `ShowFilterRow` | `bool` | `true` | Kolon başlığının altındaki filtre satırını gösterir. |
| `ShowFooter` | `bool` | `true` | Altta satır sayısı ve kolon toplamlarının göründüğü şeridi gösterir. |
| `ShowHeader` | `bool` | `true` | Kolon başlık satırını gösterir. |
| `Striped` | `bool` | `true` | Tek ve çift satırlara dönüşümlü arka plan verir. |
| `TotalCount` *(salt okunur)* | `int` | `0` | Filtre ve aramadan bağımsız toplam kayıt sayısı (sunucu kipinde sunucunun bildirdiği toplam). |
| `UndoStack` | [OndaUndoStack](OndaUndoStack.md) |  | Verilirse satır içi hücre düzenlemeleri ve sürükleyerek satır taşıma bu yığına kaydedilir (Ctrl+Z için [`OndaUndo.Attach`](OndaUndo.md) ile aynı yığını kullanın). Varsayılan: kapalı (null). |
| `VisibleRows` *(salt okunur)* | `IReadOnlyList<object>` |  | Filtre ve aramadan geçen kayıtlar (grup başlıkları hariç). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `CellValidating` | `OndaCellEventArgs` | Hücre değeri yazılmadan önce. e.Cancel = true ve e.Error ile reddedin. |
| `CellValueChanged` | `OndaCellEventArgs` | Hücre değeri değiştikten sonra. |
| `ColumnsReordered` | `EventArgs` | Kolon başlığı sürüklenerek yeri değiştirilince. |
| `DataError` | `OndaDataLoadEventArgs` | Sağlayıcı istisna fırlatınca (sunucu modu). Grid hata satırı ve "Yeniden dene" düğmesi gösterir. |
| `DataLoaded` | `OndaDataLoadEventArgs` | Sayfa gelince (sunucu modu): süre (ms), satır sayısı ve toplam satır. |
| `DataLoading` | `OndaDataLoadEventArgs` | Sağlayıcıdan sayfa istenmeye başlayınca (sunucu modu). |
| `DetailCollapsed` | `OndaRowEventArgs` | Bir satırın detayı kapanınca (ana-detay). |
| `DetailExpanded` | `OndaRowEventArgs` | Bir satırın detayı açılınca (ana-detay). |
| `RowActivated` | `OndaRowEventArgs` | Satıra çift tıklanınca veya Enter'a basılınca (düzenleme kapalıyken). |
| `RowsReordered` | `OndaRowMoveEventArgs` | Kayıt yeni yerine taşındıktan sonra. List/BindingList kaynakta öğe taşınmıştır; DataTable'a dokunulmaz (yalnız grid görünümü), kalıcı sırayı bu olayda uygulayın. |
| `RowsReordering` | `OndaRowMoveEventArgs` | Taşıma sırasıyla iptal edilebilir: kayıt yerinden oynamadan önce. |
| `SelectionChanged` | `EventArgs` | Seçili satır değişince. |
| `ViewChanged` | `EventArgs` | Filtre/arama/sıralama/gruplama sonrası görünen satırlar değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AcceptChanges()` | Değişiklik işaretlerini temizler (kaydettikten sonra çağırın). |
| `ApplyView()` | Filtre, arama, sıralama ve gruplamayı yeniden uygular. |
| `AutoFit(OndaGridColumn col)` | Kolonu içeriğine göre genişletir (başlık kenarına çift tık). |
| `BeginEdit(char? firstChar = null) → bool` | Seçili satırın geçerli hücresini düzenlemeye başlar. |
| `CancelEdit()` | Açık hücre düzenlemesini değeri yazmadan kapatır; düzenleme yoksa bir şey yapmaz. |
| `ClearDataProvider()` | Sunucu modunu kapatır; grid boşalır (yeniden [`DataSource`](OndaGrid.md) atayın). |
| `ClearFilters()` | Bütün filtreleri ve aramayı temizler. |
| `CollapseAllDetails()` | Açık bütün detayları kapatır. |
| `CollapseRow(object item)` | Satırın detayını kapatır. |
| `CommitEdit() → bool` | Düzenlenen hücreyi kaydeder. Değer geçersizse false. |
| `EnsureVisible(int index, bool smooth = true)` | `index` sıralı satırı görünür alana kaydırır; zaten görünüyorsa kaydırmaz. `smooth` animasyonlu kaydırmayı belirler. |
| `ExpandRow(object item)` | Satırın detayını açar (kayıt görünümde yoksa da açık kalır; DetailSource yoksa etkisiz). |
| `Fold(string s) → string` *(statik)* | Arama anahtarı: küçük harf + Türkçe karakterleri sadeleştirir (İ/I/ı→i, ş→s, ğ→g, ü→u, ö→o, ç→c). Harf harf çevrildiği için uzunluk değişmez; vurgulama konumu korunur. ([`OndaText.Fold`](OndaText.md)) |
| `GetText(OndaGridColumn col, object item) → string` | Hücrenin kolon biçimine göre ekranda görünen metnini döndürür. |
| `GetValue(OndaGridColumn col, object item) → object` | Satırdan kolonun ham değerini okur; alan adı boşsa satırın kendisini döndürür. |
| `IsExpanded(object item) → bool` | Satırın detayı açık mı. |
| `MoveRow(int oldIndex, int newIndex) → bool` | Kaydı oldIndex'ten newIndex'e taşır (RowsReordering/RowsReordered olaylarıyla). Sıralama-filtre-arama açıkken ya da olay iptal ederse false. Açık ana-detaylar önce kapanır. |
| `MoveSelection(int delta)` | Seçimi `delta` satır kaydırır (pozitif: aşağı), liste sınırlarında durur ve detay alanlarını atlar. |
| `PreferredHeightFor(int maxRows) → int` | Belirli sayıda satırı gösterecek yükseklik (açılır listeler için). |
| `RefreshData()` | Veri kaynağını yeniden okur (kayıt ekleyip sildikten sonra çağırın). |
| `RetryDataLoad()` | Sunucu modunda hatalı sayfaları yeniden ister (hata satırındaki "Yeniden dene" ile aynı). |
| `ScrollRows(int rows)` | Satır sayısı kadar kaydırır (pozitif: aşağı). |
| `SetDataProvider<T>(IOndaDataProvider<T> provider, int pageSize = 100)` | Sunucu modunu açar: kayıtlar belleğe alınmaz, ekrandaki sayfalar `provider`'dan asenkron istenir (son 12 sayfa önbellekte, kaydırma yönündeki sonraki sayfa önceden). Filtre satırı, başlıkla sıralama ve [`SearchText`](OndaGrid.md) sorguya ([`OndaDataQuery`](OndaDataQuery.md)) çevrilir; kolon adı = [`OndaGridColumn.Field`](OndaGridColumn.md). Kolon eklenmemişse `T`'nin özelliklerinden üretilir. Satır düzenleme, ana-detay, gruplama ve satır sürükleme bu modda kapalıdır. [`DataSource`](OndaGrid.md) atamak ya da [`ClearDataProvider`](OndaGrid.md) sunucu modunu kapatır. |
| `Sort(OndaGridColumn col, bool descending = false)` | Kolona göre sıralar (null: sıralamayı kaldırır). |
| `Sum(OndaGridColumn col) → double` | Kolonun filtreden geçen satırlardaki toplamı (sunucu kipinde sunucudan gelen toplam). |
| `ToggleRow(object item)` | Satırın detayını açar ya da kapatır. |

## İlgili türler

### OndaCellEventArgs

Hücre değişikliği bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Cancel` | bool | — |
| `Column` | OndaGridColumn | — |
| `Error` | string | — |
| `Item` | object | — |
| `NewValue` | object | CellValidating içinde değiştirilebilir. |
| `OldValue` | object | — |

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

### OndaRowEventArgs

| Özellik | Tür | Açıklama |
|---|---|---|
| `Index` | int | — |
| `Item` | object | — |

### OndaRowMoveEventArgs

Satır sürükleyerek yeniden sıralama bilgisi (indeksler, görünen/veri sırası; sıralama-filtre kapalıyken ikisi aynıdır).

| Özellik | Tür | Açıklama |
|---|---|---|
| `Cancel` | bool | RowsReordering içinde true yapılırsa taşıma yapılmaz. |
| `Item` | object | Taşınan kayıt. |
| `NewIndex` | int | Taşımadan sonraki sıra (0 tabanlı). |
| `OldIndex` | int | Taşımadan önceki sıra (0 tabanlı). |

> Bu sayfada yalnız `OndaGrid` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
