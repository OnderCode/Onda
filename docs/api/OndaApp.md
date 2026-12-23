# OndaApp

Uygulamanın açılışı: kültür, tek kopya denetimi, açılış ekranı, beklenmeyen hata penceresi ve günlüğü, temanın ve pencere konumunun hatırlanması. `Program.Main` birkaç satıra iner: `[STAThread] static int Main() { ApplicationConfiguration.Initialize(); var app = new OndaApp("Stok Takip") { Culture = new CultureInfo("tr-TR"), SingleInstance = true }; app.Startup = async durum => { durum.Report("Veritabanı hazırlanıyor…"); await Db.InitializeAsync(); }; return app.Run(shell => shell.AddPage<TodayPage>("Bugün", OndaIcons.Home)); }`

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaApp](../kabuk-ve-gezinme.md#ondaapp)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Culture` | `CultureInfo` |  | Bütün iş parçacıklarının kültürü; verilmezse Windows ayarı kullanılır. |
| `Current` *(salt okunur)* *(statik)* | [OndaApp](OndaApp.md) |  | Çalışan uygulama; `Run` dışında null. |
| `LogFile` *(salt okunur)* | `string` |  | Hata günlüğünün tam yolu (ayar dosyasının yanındaki `hata.log`). 1 MB'ı geçince eskisi `hata.log.old` olur. |
| `Name` *(salt okunur)* | `string` |  | Uygulamanın görünen adı. |
| `RememberTheme` | `bool` |  | Kullanıcının seçtiği tema (açık/koyu, vurgu rengi, köşe, yoğunluk) hatırlansın mı? Varsayılan: true. |
| `RememberWindow` | `bool` |  | Ana pencerenin konumu, boyutu ve büyütülmüş durumu hatırlansın mı? Varsayılan: true. |
| `Settings` | [OndaSettingsStore](OndaSettingsStore.md) |  | Ayar deposu; [`OndaSettingsStore.Default`](OndaSettingsStore.md) da bu olur. Varsayılan: `%LOCALAPPDATA%\<ad>\onda-settings.json`. Taşınabilir kurulum için `OndaSettingsStore.ForFile` ile başka bir yer verin; günlük de aynı klasöre yazılır. |
| `SingleInstance` | `bool` |  | true ise program ikinci kez açılmaz: açık olan pencere öne gelir. Aynı ayar dosyasını kullanan kopyalar "aynı program" sayılır. Varsayılan: false. |
| `Startup` | `Func<IProgress<string>, Task>` |  | Ana pencereden önce yapılacak iş (veritabanını hazırlamak gibi). Arayüz donmasın diye arka planda çalışır, içinde kontrollere dokunmayın. 0,3 saniyeden uzun sürerse açılış ekranı görünür; `Report` ile verilen metin orada yazar. Hata verirse program açılmaz. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Activated` | `EventArgs` | Program ikinci kez başlatılıp bu pencere öne getirilince ([`SingleInstance`](OndaApp.md)). |
| `Error` | `OndaAppErrorEventArgs` | Beklenmeyen hata olunca, hata penceresinden önce. Arka plan iş parçacığından da gelebilir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaApp(string name)` | Uygulamayı tanımlar. |
| `Log(Exception exception)` | Hatayı pencere göstermeden günlüğe yazar. Aynı hata art arda gelirse beş saniyede bir kez yazılır. Yazılamazsa sessizce geçilir. |
| `Report(Exception exception)` | Yakaladığınız bir hatayı beklenmeyen hata gibi bildirir: günlüğe yazar ve hata penceresini gösterir. Her iş parçacığından çağrılabilir. |
| `Run(Action<OndaShell> build) → int` | Yan menülü bir [`OndaShell`](OndaShell.md) kurup çalıştırır; pencere kapanınca döner. |
| `Run(Func<Form> createMainForm) → int` | Kendi ana pencerenizle çalıştırır; pencere, [`Startup`](OndaApp.md) bittikten sonra oluşturulur. |

## İlgili türler

### OndaAppErrorEventArgs

[`Error`](OndaApp.md) olayının bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Exception` | Exception | Yakalanmayan hata. |
| `Handled` | bool | true yapılırsa Onda hata penceresini göstermez (hata günlüğe yine yazılır). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
