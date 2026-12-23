# OndaPage

Uygulama sayfası: başlık, alt başlık, sağ üstte işlem düğmeleri ve [`Content`](OndaPage.md) içerik alanı. Veriyi [`LoadAsync`](OndaPage.md) içinde yükleyin; yükleniyor, boş ve hata görünümleri hazır gelir, üst üste gelen yenileme istekleri sıraya girer (eski veri yeninin üstüne yazamaz). [`OndaShell`](OndaShell.md) ile ya da tek başına kullanılır. `sealed class OrdersPage : OndaPage { readonly OndaGrid _grid = new() { Dock = DockStyle.Fill }; public OrdersPage() { Title = "Siparişler"; Content.Controls.Add(_grid); } protected override async Task LoadAsync(CancellationToken ct) => _grid.DataSource = await Db.OrdersAsync(ct); }`

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPanel](OndaPanel.md) → `Panel`  
**Kılavuz:** [kabuk-ve-gezinme › OndaPage](../kabuk-ve-gezinme.md#ondapage)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Content` *(salt okunur)* | [OndaPanel](OndaPanel.md) |  | Kontrollerin ekleneceği içerik alanı. Yükleme ve hata görünümleri yalnız bu alanı kaplar. |
| `ContentMargin` | `int` | `28` | İçeriğin ve başlığın kenar boşluğu (mantıksal piksel). İçeriği kenara dayamak için 0 verin. |
| `HasUnsavedChanges` | `bool` | `false` | Kaydedilmemiş değişiklik var mı? Başlığa nokta koyar; başka sayfaya geçerken ve program kapanırken sorulur. |
| `Parameter` *(salt okunur)* | `object` |  | Sayfaya geçilirken verilen değer (örneğin açılacak siparişin numarası). |
| `RefreshOnShow` | `bool` | `true` | Sayfa her gösterildiğinde veri yenilensin mi? Kapalıyken yalnız ilk gösterimde ve [`Parameter`](OndaPage.md) değişince yüklenir. |
| `Shell` *(salt okunur)* | [OndaShell](OndaShell.md) |  | Sayfanın içinde bulunduğu kabuk; kabuk dışında null. |
| `ShowHeader` | `bool` | `true` | Başlık alanı gösterilsin mi? Kapalıyken içerik sayfanın tamamını kaplar. |
| `State` *(salt okunur)* | `OndaPageState` | `Ready` | Sayfanın şu anki durumu. |
| `Subtitle` | `string` | `""` | Başlığın altındaki soluk yazı (kayıt sayısı, ipucu); boşsa yeri içeriğe kalır. |
| `Title` | `string` | `""` | Sayfa başlığı. [`OndaShell`](OndaShell.md), boş bırakılan başlığı menüdeki adla doldurur. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `LoadFailed` | `OndaPageErrorEventArgs` | [`LoadAsync`](OndaPage.md) hata verince (iptal hata sayılmaz). |
| `StateChanged` | `EventArgs` | [`State`](OndaPage.md) değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddHeaderActions(params Control[] controls)` | Başlığın sağına düğme (ya da başka bir kontrol) ekler; verilen sırayla soldan sağa dizilir. |
| `ReloadAsync() → Task` | Veriyi yeniden yükler. Yükleme sürüyorsa onu iptal eder ve bitince bir kez daha yükler. Dönen görev son yükleme bitince tamamlanır; hata fırlatmaz ([`LoadFailed`](OndaPage.md) ve [`State`](OndaPage.md) bildirir). [`LoadAsync`](OndaPage.md) içinden (ya da orada doldurulan bir süzgecin olayından) çağrılırsa bir şey yapmaz. |
| `ShowContent()` | Boş ya da hata görünümünü kaldırıp içeriği gösterir. |
| `ShowEmpty(string title, string description = "", string actionText = null, Action action = null, string icon = "")` | İçerik yerine boş durum gösterir. [`LoadAsync`](OndaPage.md) içinden çağrılabilir; sonraki yükleme çağırmazsa içerik geri gelir. Arama sonucu boşsa bunu değil listenin kendi boş yazısını kullanın: arama kutusu da içerikle birlikte gizlenir. |

## İlgili türler

### OndaPageState

[`OndaPage`](OndaPage.md) sayfasının durumu.

| Değer | Açıklama |
|---|---|
| `Ready` | İçerik görünüyor. |
| `Loading` | `LoadAsync` çalışıyor. |
| `Empty` | Gösterilecek kayıt yok ([`ShowEmpty`](OndaPage.md)). |
| `Error` | İlk yükleme başarısız; "Tekrar dene" görünüyor. |

### OndaPageErrorEventArgs

[`LoadFailed`](OndaPage.md) olayının bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Exception` | Exception | Yükleme sırasında oluşan hata. |
| `Handled` | bool | true yapılırsa Onda kendi bildirimini ya da hata ekranını göstermez. |

> Bu sayfada yalnız `OndaPage` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPanel](OndaPanel.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
