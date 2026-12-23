# OndaShell

Uygulama kabuğu: yan menü, sayfalar, geri/ileri geçmişi, kısayollar ve komut paleti (Ctrl+K). Sayfalar ilk açılışta oluşturulur ve bellekte kalır. Alt+Sol / Alt+Sağ ve farenin yan tuşları geçmişte gezer, F5 açık sayfayı yeniler. `var shell = new OndaShell { Text = "Stok" }; shell.AddGroup("Günlük"); shell.AddPage<TodayPage>("Bugün", OndaIcons.Home); shell.AddPage<OrdersPage>("Siparişler", OndaIcons.Document, Keys.F2); shell.AddDetailPage<OrderPage>("Sipariş"); // shell.Navigate<OrderPage>(siparisNo)`

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaForm](OndaForm.md) → `Form`  
**Kılavuz:** [kabuk-ve-gezinme › OndaShell](../kabuk-ve-gezinme.md#ondashell)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CanGoBack` *(salt okunur)* | `bool` | `false` | Geçmişte önceki sayfa var mı? |
| `CanGoForward` *(salt okunur)* | `bool` | `false` | Geçmişte sonraki sayfa var mı? |
| `Current` *(salt okunur)* | [OndaShellEntry](OndaShellEntry.md) |  | Açık sayfanın kaydı; hiçbiri açık değilse null. |
| `CurrentPage` *(salt okunur)* | `Control` |  | Açık sayfa. |
| `Pages` *(salt okunur)* | `IReadOnlyList<OndaShellEntry>` |  | Ekleme sırasıyla bütün sayfalar. |
| `Palette` *(salt okunur)* | [OndaCommandPalette](OndaCommandPalette.md) |  | Ctrl+K ile açılan komut paleti. Kayıt aramak için [`OndaCommandPalette.Provider`](OndaCommandPalette.md) verin. |
| `SideMenu` *(salt okunur)* | [OndaSideMenu](OndaSideMenu.md) |  | Yan menü: başlık, alt başlık ve kullanıcı kartı buradan ayarlanır. Öğeleri kabuk yönetir; `SideMenu.Items`'a elle eklemeyin, [`AddPage``1`](OndaShell.md) ve [`AddCommand`](OndaShell.md) kullanın. |
| `UsePalette` | `bool` | `true` | Ctrl+K komut paletini açsın mı? Pencere gösterilmeden önce ayarlayın. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Navigated` | `OndaNavigatedEventArgs` | Sayfa değiştikten sonra, verisi yüklenmeden önce. |
| `Navigating` | `OndaNavigatingEventArgs` | Sayfa değişmeden önce; `Cancel` ile durdurulabilir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddCommand(string text, Action execute, string icon = "", Keys shortcut = Keys.None, bool inMenu = false) → OndaCommand` | Komut ekler: kısayolu pencerenin her yerinde çalışır, komut paletinde görünür. |
| `AddDetailPage<T>(string text) → OndaShellEntry` | Menüde görünmeyen ayrıntı sayfası ekler. `Navigate<T>(kayıtNo)` ile açılır; başlığında geri düğmesi çıkar, menüde geldiği sayfa seçili kalır. |
| `AddGroup(string text)` | Menüye grup başlığı ekler; sonra eklenen sayfalar bu grupta görünür. Görünen sayfası olmayan başlık çizilmez. |
| `AddPage<T>(string text, string icon) → OndaShellEntry` | Menüye sayfa ekler; anahtarı türün adıdır. Sayfa ilk açılışta oluşturulur. |
| `AddPage<T>(string text, string icon, Keys shortcut) → OndaShellEntry` | Menüye kısayol tuşu olan bir sayfa ekler (F2, Ctrl+1…); anahtarı türün adıdır. |
| `AddPage(string key, string text, string icon, Func<Control> create) → OndaShellEntry` | Menüye sayfa ekler. Sayfa ilk açılışta `create` ile oluşturulur (bağımlılık enjeksiyonu için uygundur). |
| `AddPage(string key, string text, string icon, Func<Control> create, Keys shortcut) → OndaShellEntry` | Menüye kısayol tuşu olan bir sayfa ekler; sayfa ilk açılışta `create` ile oluşturulur. |
| `GoBack() → bool` | Önceki sayfaya döner. |
| `GoForward() → bool` | Geri dönülen sayfadan ileri gider. |
| `Navigate<T>() → T` | Türüyle eklenmiş sayfayı açar ve döndürür; açılamadıysa null. |
| `Navigate(string key) → bool` | Sayfayı açar. Açık sayfada kaydedilmemiş değişiklik varsa önce sorulur. Sayfa yoksa, gizliyse ya da kullanıcı vazgeçerse false döner. |
| `Navigate<T>(object parameter) → T` | Türüyle eklenmiş sayfayı bir değerle açar ve döndürür; açılamadıysa null. |
| `Navigate(string key, object parameter) → bool` | Sayfayı bir değerle açar (örneğin listeden seçilen kaydın numarası). |
| `ReloadCurrentAsync() → Task` | Açık sayfanın verisini yeniler (bir pencerede kayıt değiştikten sonra). |

## İlgili türler

### OndaNavigatedEventArgs

[`Navigated`](OndaShell.md) olayının bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Entry` | OndaShellEntry | Açılan sayfa. |
| `Parameter` | object | Sayfaya verilen değer. |

### OndaNavigatingEventArgs

[`Navigating`](OndaShell.md) olayının bilgisi; `Cancel` geçişi durdurur.

| Özellik | Tür | Açıklama |
|---|---|---|
| `From` | OndaShellEntry | Açık sayfa; ilk açılışta null. |
| `Parameter` | object | Sayfaya verilen değer. |
| `To` | OndaShellEntry | Geçilecek sayfa. |

> Bu sayfada yalnız `OndaShell` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaForm](OndaForm.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
