# Changelog

All notable changes to Onda are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.16.0] — 2027-01-01

### Eklenenler
- **OndaStamp:** kaydın üstüne "ONAYLANDI" gibi bir kaşe. `Ctrl+Shift+D` kaşe menüsünü açar; seçilen kaşe fareye yapışır ve tıklanan yere basılır. Klavyeyle oklar taşır, `Enter` basar. Kim, ne zaman bastı üstünde yazar.
- Kaşe altındaki alanları engellemez, fare üstüne gelince solar; formla birlikte taşınır ve kayar. `ShowIn` ile tabloda küçük kaşe olarak görünür.
- Kimin hangi kaşeyi basabileceği `Define` ile verilir, program `Stamping` olayında nedenini söyleyerek engelleyebilir. Kaşeyi yalnız basan kaldırır, geri alınabilir.
- Kaşeler ortak bir klasörde (`OndaStampFolder`) ya da üç yöntemli `IOndaStampStore` ile kendi veritabanınızda durur. Kaşe imza yerine geçmez.
- Demo ve Atölye: "Kaşe".
- **Kılavuz artık zip'in içinde:** `kilavuz` klasöründe Türkçe ve İngilizce kılavuz ile API belgesi, internet gerekmeden tarayıcıda açılır. Yanında İngilizce `README.txt` var.
- **İngilizce kılavuz tamamlandı:** giriş alanları, kabuk, geri bildirim, tema, yazdırma, içe aktarma, tasarımcı, geliştirici araçları, Pro ve karşılaştırma sayfaları eklendi.
- **Demo İngilizce de açılıyor:** Windows'un diline göre seçilir, menünün altından ya da `--lang en|tr` ile değiştirilir.
- `OndaStrings.CultureName` ve `GetCulture()`: bileşenlerin ay, gün ve sayı yazımı metinlerin diliyle aynı olur. `PercentFormat`, `StatCardDeltaText`, `ChartMillionSuffix`, `ChartThousandSuffix`.

### Düzeltilenler
- `OndaForm`: yarım ekrana yaslanan pencere (Win+Sol, Win+Sağ) yaslanmış gibi davranıyor; kenarda boşluk ve çerçeve kalmıyor. Büyüt düğmesi Windows 11'in yerleşim menüsüne tanıtıldı. Pencere etkin değilken başlığı soluklaşıyor.
- `OndaFormLayout`: içerik sığmayınca Windows'un gri kaydırma çubuğu yerine Onda'nınki çıkıyor.
- Dil İngilizceyken tablodaki ilerleme yüzdesi `%25` yerine `25%` yazılıyor.
- Onda Pro: dil İngilizceyken takvim, Gantt, iş panosu ve pivot Türkçe ay adı ve sayı yazımı kullanıyordu; grafik ve gösterge kartlarında da `Mn`, `%` ve "geçen aya göre" kalıyordu.
- Onda Pro, `OndaStatCard`: dar kartta açıklama yazısı küçük grafiğin üstüne binmiyor.

## [1.15.0] — 2027-01-01

### Eklenenler
- **OndaSticky:** kaydın bir alanına yapışkan not. `Shift+F2` bulunulan alana ya da tablo hücresine not yazdırır; köşesi kıvrılır ve kaydı açan herkes notu o alanda görür. `Ctrl+Shift+F2` penceredeki sonraki nota gider, gerekirse sekmeyi açar.
- Not fareyle üstüne gelince ya da alana girince açılır, odağı almaz. "Tamam" herkesten kaldırır ve geri alınabilir; notu yalnız yazan düzenler. Süreli not günü geçince görünmez.
- Notlar ortak bir klasörde (`OndaStickyFolder`) ya da üç yöntemli `IOndaStickyStore` ile kendi veritabanınızda durur. Programın gizlediği alanların notu gösterilmez, parola alanına not bırakılamaz.
- Demo ve Atölye: "Yapışkan not".

### Düzeltilenler
- `OndaToast`: bildirim açılırken pencere odağını alabiliyordu; kullanıcı yazarken harfler boşa gidiyordu.

## [1.14.0] — 2027-01-01

### Eklenenler
- **OndaPostcard:** tabloda seçili kayıtlar telefonda okunabilen bir resim olur. `Ctrl+Shift+C` önizlemeyi açar, `Enter` panoya kopyalar, `Ctrl+S` PNG kaydeder. Kolonlar sığmazsa kayıtlar alt alta dizilir; resim koyu temada da açık renklidir.
- Önizlemede kolonlar resimden çıkarılır, başlık yerinde değiştirilir; toplam seçili kayıtlardan hesaplanır. Tablo geçmişteyken (`OndaRewind`) o tarih resme yazılır.
- `NeverShow` ile işaretlenen kolonlar (maliyet, kâr) resme hiçbir zaman giremez. `WarnWhenMixed` seçimde iki müşterinin kaydı varsa kopyalamadan önce sorar. `Copying` olayı paylaşımı durdurabilir, `Render()` resmi önizlemesiz verir.
- Demo ve Atölye: "Resim olarak paylaş".

## [1.13.0] — 2026-12-31

### Eklenenler
- **OndaTrail:** `Ctrl+Shift+Backspace` kullanıcıyı son değiştirdiği alana geri götürür: doğru pencere, doğru kayıt, doğru alan ya da tablo hücresi. İmleç zaten oradaysa bir öncekine gider. `Ctrl+Shift` basılı kalırsa son yerler eski ve yeni değerleriyle liste olarak açılır.
- Kapanmış kayıt penceresi `OndaTrail.Register(..., open:)` ile yeniden açılır. `OndaShell` sayfaları, sekmeler ve açılır bölümler kendiliğinden gösterilir; `OndaEditForm` kaydını kendisi bildirir. Koddan yüklenen değerler ve parola alanları izlenmez, geçmiş yalnız bellekte durur.
- **OndaFind:** `Ctrl+F` pencerenin tamamında arar: alan adları, değerler, düğme ve onay kutusu yazıları, tablo başlıkları ve hücreleri. Kapalı sekmeler ve bölümler de aranır, başlıklarında kaç sonuç olduğu görünür. `Enter` sonrakine gider ve gerekirse sekmeyi açar; `Esc` kapatır, imleç bulunan alanda kalır. `vade 45` gibi sözcükler alanın adında ve değerinde birlikte aranır.
- OndaFind, programın gizlediği alanları (`Visible = false`), parola değerlerini ve filtreye takılan satırları göstermez. Kendi sayfa geçişiniz varsa `OndaFind.Include` ve `RevealRequested` ile tanıtılır.
- **OndaLink:** `Ctrl+Shift+L` imlecin bulunduğu kaydın ve alanın bağlantısını kopyalar. İş arkadaşınız mesajı kopyalayıp kendi programına dönünce altta bir şerit çıkar; "Aç" ya da `Ctrl+Shift+O` aynı kaydı açar, doğru sekmeye geçer ve alanı parlatır.
- OndaLink bağlantısında değer ve kayıt adı yoktur, bağlantı hiçbir şeyi değiştirmez. Programın gizlediği alan açılmaz, `Opening` olayıyla yetki denetlenir, `Scope` başka firmanın aynı numaralı kaydının açılmasını önler.
- Demo ve Atölye: "Nerede kalmıştım", "Bu pencerede ara" ve "Kayıt bağlantısı".

### Düzeltilenler
- Geri al ve yinele: alanın çevresinde kısa süre parlayan çerçevenin sağ ve alt kenarında ince bir çizgi kalabiliyordu.

## [1.12.0] — 2026-12-27

### Eklenenler
- **OndaPeek:** tabloda Boşluk'a basılı tutunca seçili kaydın kartı açılır, bırakınca kapanır. Kısa basış kartı açık bırakır; ok tuşları kayıtlar arasında gezdirir, `Enter` kaydı açar (`OpenRequested`), `Esc` kapatır. Tek satırla (`new OndaPeek(grid)`) kart kolonlardan kurulur.
- **OndaPeekCard<T>:** kendi kartınız için başlık, alt başlık, durum etiketi ve satırlar; `LineAsync` ile sonradan gelen değerler. Başka kayda geçince eski istek iptal edilir.
- Demo ve Atölye: "Hızlı bakış".

## [1.11.1] — 2026-12-26

### Düzeltilenler
- Onda Pro, iş panosu: bırakılan kart yerine kayarken filtre ya da aramayla gizlenirse çizim artık hata vermiyor.

### Değişenler
- İndirilen zip artık yalnız demoyu değil, kütüphanenin DLL ve paketlerini de içeriyor.
- Kurulum anlatımı (README, `docs/baslarken.md`, `docs/en/getting-started.md`, `docs/tasarimci.md`) gerçek indirme yolunu gösteriyor: ondercode.com'daki zip'in içindeki `kitaplik` ve `paketler` klasörleri. nuget.org rozetleri kaldırıldı.

## [1.11.0] — 2026-12-23

### Eklenenler
- **OndaRewind:** tablonun geçmişini gösteren zaman çubuğu. Çubuk geri çekilince `OndaGrid` o andaki hâline döner; değişen hücreler işaretlenir, silinen satırlar geri gelir, sıralama, filtre ve toplamlar o ana göre hesaplanır. Değişiklikler arasında klavyeyle gezilir (`Alt+PgUp`, `Alt+PgDn`), tek bir değer sağ tıkla geri getirilir.
- **OndaChangeLog<T>** ve **OndaChange:** kim, ne zaman, hangi alanı değiştirdi; veritabanından yüklenir ya da tablodaki düzenlemeleri kendisi kaydeder (`RecordEdits`).
- `OndaGrid.IsRewound`.
- Demo ve Atölye: "Tablo geçmişi".

## [1.10.0] — 2026-12-23

### Eklenenler
- **OndaApp:** uygulamanın açılışı tek sınıfta. Kültür, tek kopya denetimi (ikinci açılışta var olan pencere öne gelir), açılış işi ve açılış ekranı, beklenmeyen hata penceresi ve günlüğü, tema ile pencere konumunun hatırlanması.
- **OndaShell:** yan menü, sayfalar, geri/ileri geçmişi (Alt+Sol, Alt+Sağ, farenin yan tuşları), kısayollar, `Ctrl+K` paleti, rozet, yetkiye göre gizleme ve menüde görünmeyen ayrıntı sayfaları.
- **OndaPage:** başlık, sağ üst düğmeler ve içerik alanı; yükleniyor, boş ve hata görünümleri; üst üste binmeyen, iptal edilebilen yenileme; kaydedilmemiş değişiklik sorusu.
- Demo: "Uygulama kabuğu" sayfası ve örnek uygulama. Atölye: "Sayfa" ve "Uygulama kabuğu".

### Değişenler
- `dotnet new onda-app` şablonu `OndaApp`, `OndaShell` ve `OndaPage` kullanıyor: `MainForm.cs`, `AppSettings.cs` ve `Pages/Page.cs` kalktı, menü ve sayfalar `Program.cs` içinde. Daha önce üretilmiş projeler etkilenmez.

## [1.9.0] — 2026-12-21

### Eklenenler
- **OndaGrid bant başlıkları:** `OndaGridColumn.Band` aynı bandı taşıyan yan yana kolonların üstünde ortak başlık gösterir (sabit kolonlar, yatay kaydırma ve RTL ile çalışır).
- **OndaGrid birleşik hücreler:** `OndaGridColumn.MergeCells` alt alta aynı metni taşıyan hücreleri tek hücre gibi çizer; yazı görünen kısımda ortalanır, yalnız görünen satırlar taranır.
- Demo: "Bant ve birleşik hücre" sayfası.

### Düzeltilenler
- `OndaToast` durumu arayüz iş parçacığına özel: birden çok arayüz iş parçacığı olan uygulamada bildirimler birbirinin penceresine dokunmaz. Arka plan iş parçacığından (`Task.Run`) çağrılan bildirim açık formun iş parçacığına taşınır (önceden ekranda donuk kalabiliyordu).
- `OndaContextMenu`: açık menü bilgisi arayüz iş parçacığına özel.

### Geliştirme
- CI testleri dört bölge ayarında koşturur (tr-TR, en-US, de-DE, sabit kültür); yerelde `ONDA_TEST_CULTURE` ile seçilir.

## [1.8.1] — 2026-12-20

1.8 serisinin ilk yayını (`v1.8.0` etiketi yayımlanmadı).

### Eklenenler
- **Visual Studio tasarımcı desteği** (`Onda.Design`): her Onda kontrolünde akıllı etiket (sağ üstteki ok) en çok kullanılan özellikleri, "Koyu temada göster" önizlemesini ve yerleşim kısayollarını sunar.
  - **OndaGrid:** `Columns` Özellikler penceresinde düzenlenir ve `.Designer.cs`'e yazılır; "Veri sınıfı" listesinden projedeki bir sınıf seçilip **"Sınıftan kolonları üret"** ile tek tıkla kolon gelir (tutar/tarih/onay kutusu türü, başlık `[DisplayName]`'den ya da ad bölünerek); `DataSource` bir BindingSource'a bağlanınca kolonlar kendiliğinden oluşur; tasarım yüzeyinde grid **örnek satırlarla** görünür (koda yazılmaz).
  - **OndaFormLayout:** içine bırakılan her kontrol etiketli alan olur; `LayoutLabel`, `LayoutSpan`, `LayoutRequired`, `LayoutHint`, `LayoutOrder` genişletici özellikleri; **"Sınıftan form alanlarını üret"** her özellik için uygun Onda kontrolünü ekler (metin, sayı, tarih, saat, anahtar), etiketleri ve `[Required]` alanları ayarlar, isteğe bağlı BindingSource oluşturup **bütün alanları bağlar**. Akıllı etiketten "Formda yukarı/aşağı taşı".
  - Simge özellikleri (`Icon`) adla seçilen listeyle açılır; yeni `OndaIcons` sabitleri (`OndaIcons.Save`, `OndaIcons.Delete`…).
  - Onda girişleri, etiketleri ve düğmeleri sürüklenirken **yazı tabanı hizalama çizgisi** (baseline snapline) verir.
  - Tasarımcı sınıfları public (`OndaControlDesigner`, `OndaContainerDesigner`, `OndaGridDesigner.ReplaceColumns`, `OndaFormLayoutDesigner.GenerateFields`): kendi tasarım araçlarınızda kullanılabilir.
- **Onda Tasarım Stüdyosu** (`samples/Onda.Studio`): Visual Studio'nun tasarım altyapısıyla (DesignSurface) çalışan örnek; bileşen ekleme, akıllı etiketler, sınıftan bağlı form ve kolon üretimi, Özellikler penceresi ve canlı `.Designer.cs` kodu.
- **Öğe şablonları:** `dotnet new onda-form` (kart + form yerleşimi + Kaydet/Vazgeç) ve `dotnet new onda-listform` (grid + düğmeler, async yükleme, düzen kalıcılığı); ikisi de tasarımcıda açılır.
- **Onda Atölye** (`samples/Onda.Atolye`): bütün bileşenleri canlı gösteren öğrenme uygulaması — senaryolar (kodu görünür, tek tıkla çalışır), özellik paneli, olay günlüğü, üretilen kod.

- **Canlı bağlama:** `OndaGrid` artık `BindingList<T>`, `BindingSource`, `DataTable`/`DataView`, `ObservableCollection<T>` ve `INotifyPropertyChanged` öğelerdeki değişiklikleri kendiliğinden yansıtır (ekleme/silme/sıfırlama/tek öğe). Seçim, kaydırma, sıralama, filtre ve arama korunur; olaylar ~16 ms'de birleşir, başka iş parçacığından gelenler arayüz iş parçacığına aktarılır; Dispose'da abonelikler kalkar. `LiveUpdates` ile kapatılır.
- `OndaGrid.LoadAsync(loader[, ct])` (+ genel `LoadAsync<T>`): `IsLoading` iskeletiyle asenkron yükleme; yeni çağrı öncekini iptal eder, hata çağırana gider.
- `OndaLookup`/`OndaComboBox`: uzaktan arama — `SearchProvider`, `SearchDelay` (300 ms), `MinSearchLength`; yazarken önceki arama iptal edilir, beklerken "Aranıyor…" (`OndaStrings.Searching`). `SelectedItemChanged` olayı eklendi (`DataBindings` ile `SelectedItem`).
- `Command`/`CommandParameter` (`ICommand`): `OndaButton`, `OndaSplitButton`, `OndaToolbarButton`; `CanExecute` düğmenin `Enabled` değerini yönetir.
- Giriş kontrolleri `DataBindings` ile çift yönlü bağlanır (sınandı: OndaTextBox, OndaNumericUpDown, OndaDatePicker, OndaTimePicker, OndaCheckBox, OndaSwitch, OndaLookup, OndaComboBox).
- Demo: "Canlı bağlama" sayfası.
- **Araç kutusu ikonları:** her Onda kontrolünün Visual Studio araç kutusunda kendi ikonu var (`ToolboxBitmap`).
- **İçe aktarma:** `OndaCsv` (RFC 4180 okuyucu/yazıcı; ayraç `; , sekme |`, UTF-8 BOM / UTF-16 / Windows-1254 kodlama algılama), `OndaXlsxReader` (harici paketsiz .xlsx okuyucu: sayfalar, paylaşılan metinler, sayı/tarih/bool, 1900 ve 1904 tarih sistemi), ortak sonuç `OndaTable`; `OndaImportMapper<T>` başlıkları özelliklere eşler (ad, `[Display]`/`[DisplayName]`, Türkçe duyarsız: "Ürün Adı" → `UrunAdi`), Türkçe ve İngilizce sayı yazımlarını ("1.234,56" / "1,234.56"), tarih ve evet/hayır sözcüklerini çevirir, satır satır hata (`OndaImportError`) verir; `Require`/`Validate`/`Check` ile zorunlu alan ve kural (ör. `OndaRules.Tckn`). WinForms'ta `OndaImportDialog.Show<T>(owner)`: dosya seç/sürükle, Excel sayfası seç, ilk 50 satır önizleme, sütun eşleştirme listesi, hatalı satırlar kırmızı.
- **`OndaSettingsStore`** (Onda.Core): `%LOCALAPPDATA%\<Uygulama>\onda-settings.json` içinde anahtar/değer (metin, sayı, bool, JSON nesnesi); atomik yazma, bozuk dosya sessizce sıfırlanır (`.bak` kalır). **`OndaPersist.Attach`**: pencere konumu/boyutu/büyütülmüş durumu (ekran dışında kalan konum birincil ekrana çekilir), `OndaGrid` düzeni (`LayoutChanged` ile), `OndaSplitContainer` ayırıcısı ve `OndaTabs` seçili sekmesi kendiliğinden saklanır.
- **`OndaRichTextEditor`:** araç çubuklu zengin metin düzenleyici (kalın, italik, altı çizili, üstü çizili, yazı boyutu, yazı rengi, madde işareti, hizalama, geri al/yinele; Ctrl+B/I/U); `Rtf`, `Text`, salt okunur `Html` (basit RTF → HTML; `OndaRichTextEditor.RtfToHtml`), `ReadOnly`, `ToolbarVisible`, `ContentChanged`. Demo: "İçe aktarma" ve "Zengin metin" sayfaları; kılavuz: `docs/ice-aktarma.md`.
- `OndaInputBase.HelpLine` (`OndaHelpLine.Auto/Always/Never`): açıklama/hata satırı için yer ayırma.
- İngilizce kılavuz: `docs/en` (Getting started, Grid, List and form).
- `THIRD-PARTY-NOTICES.md` (Material Design Icons, Apache 2.0) bütün paketlerde.

- **Sağdan sola (RTL) desteği:** `RightToLeft = Yes` ile OndaTextBox ve giriş ailesi, OndaLookup/OndaComboBox, OndaDatePicker (takvim dahil), OndaNumericUpDown, OndaCheckBox, OndaRadio, OndaSwitch, OndaButton, OndaCard, OndaSideMenu, OndaTabs, OndaForm başlık çubuğu, OndaGrid (çizim ve vuruş testi), OndaToast (`OndaToast.RightToLeft`), OndaMessageBox ve OndaToolbar yansıtılarak çizilir; diğer kontrollerde yazı sağdan sola okuma sırasıyla çizilir. `OndaControl`: `IsRtl`, `Mirror`, `MirrorX`; `Gfx`: `FlipAlign`, `Rtl`, `Mirror`, `MirrorX`, `TextRtl`, `Measure(…, rtl)`. Demo'da "Sağdan sola" sayfası, görsel regresyon testinde RTL görüntüsü.
- **`OndaDiagnostics`** (Onda.Core): `Error` olayı ve `Report(source, ex)`; gerçek hatalar (yazdırma) buradan bildirilir, `Trace` uyarısı da yazılır.
- `OndaStrings.UseTurkish()`.

### Değişenler
- `OndaGrid` kolonları kendisi üretirken tasarımcının kurallarını kullanır: okunur başlık ("MusteriAdi" → "Musteri Adi"), tutar/fiyat/bakiye adlı ondalıklar para kolonu, salt okunur özellikler düzenlenmez.
- `OndaTooltip` durumu arayüz iş parçacığına özel: başka iş parçacığındaki bir kontrol ekrandaki ipucunu kapatmaz.
- `OndaRichTextEditor`: tema değişince varsayılan yazı rengiyle yazılmış metin yeni temanın rengine geçer (özel renkler korunur); renk kutusu seçili metnin rengini gösterir.
- **`OndaStrings` varsayılan dili** artık arayüz kültürüne göre seçilir (`tr` → Türkçe, aksi halde İngilizce); önceden her zaman Türkçeydi. Türkçe isteyen uygulamalar başlangıçta `OndaStrings.UseTurkish()` çağırabilir. README'ye İngilizce bölüm ve kültür notu eklendi.
- **Tema değişimi iş parçacığı güvenli:** `OndaTheme.Changed` başka iş parçacığından tetiklense de OndaControl, OndaCard, OndaLabel, OndaPanel, OndaFormLayout, OndaForm, çekmece paneli ve tur katmanı olayı kendi iş parçacığında işler (eşzamanlı `Invoke` yok, kilitlenme yok); tutamacı olmayan kontrol değişikliği tutamaç oluşunca uygular.
- Boş `catch` blokları gözden geçirildi: beklenen durumlar belirli istisna türüyle ve gerekçesiyle sessiz geçilir, yazdırma hataları `OndaDiagnostics`'e bildirilir.
- Giriş alanları (OndaTextBox, OndaDatePicker, OndaLookup…) artık varsayılan olarak altlarında boş yardım satırı bırakmıyor: kontrol yalnız kutu kadar (tasarımcıdaki seçim çerçevesi kutuyla aynı). `HelperText` doluysa ya da alan `OndaFormLayout` içindeyse satır eskisi gibi ayrılır; satır yokken hata kutunun sağında ikonla, üstüne gelince mesajıyla gösterilir. Eski görünüm için `HelpLine = OndaHelpLine.Always`.

### Düzeltilenler
- Birden çok arayüz iş parçacığı olan uygulamalarda kilitlenme: animasyonlar ve geri alma vurgusu artık yalnız kontrolün kendi iş parçacığında yürür.
- `OndaRichTextEditor.Rtf`: RTF içine ham yazılmış Türkçe harfler, Türkçe olmayan Windows'ta bozulmuyor ("ı" → "i").
- OndaEditForm: sayısal (Money/Decimal) alan odak alınca biçim değiştiği için form değişmiş sayılıyor, kapatırken boşuna uyarı çıkıyordu.

## [1.7.0] — 2026-12-05

Everyday business screens: multi-select, conditional formatting and saved column layouts in the grid, multi-line and masked text boxes, a responsive form layout, and pie/donut charts in Onda Pro.

### Added
- **`OndaGrid` multi-select:** `MultiSelect` with Ctrl+click, Shift+click and Shift+arrows ranges, Ctrl+A and Ctrl+Space; `SelectedItems` (in view order), `SelectedCount`, `IsSelected`, `SetSelected`, `SelectAll`, `ClearSelection`; Ctrl+C copies every selected row; rows filtered out leave the selection; the footer shows the selected count.
- **Conditional formatting for `OndaGrid`:** `FormatRules` (`OndaFormatRule.LessThan / GreaterThan / EqualTo / Where / Row`) colour a cell or the whole row with theme tones (`OndaFormatTone`: Success, Warning, Danger, Info, Primary, Muted) that stay readable in light and dark themes, or with explicit colours and bold; the `CellFormatting` event can adjust every visible cell.
- **Column menu, column chooser and saved layouts:** right-click a header to sort, best-fit, hide, freeze up to a column, open the chooser, clear filters or reset the layout (`AllowColumnMenu`); `ShowColumnChooser()`, `SetColumnVisible()`; `SaveLayout()` / `LoadLayout()` / `ResetLayout()` / `MarkDefaultLayout()` keep column order, widths, visibility, sorting and frozen columns as text, and `LayoutChanged` tells when to save.
- **`OndaTextBox` multi-line and masks:** `Multiline` (`MinLines`, `ShowCounter`, Ctrl+Enter submits the form, the scroll bar appears only when needed and is dark in the dark theme) and `Mask` (`0` digit, `9` optional digit, `L` letter incl. Turkish, `A` letter or digit, `\` literal) with `MaskCompleted`; the mask engine is `OndaMask` in Onda.Core.
- **`OndaFormLayout`:** label + editor pairs laid out in 1–3 responsive columns with aligned labels (left or top), spans, required stars, hints and errors, collapsible groups, separators and right-aligned button rows; `ValidateAll()` writes errors to the fields, opens the group and focuses the first invalid one.
- **Onda Pro — `OndaPieChart`:** pie and donut charts with an "Other" slice for small values, centre total, legend on the right or bottom, hover lift, tooltips, `SliceClick` and an opening animation; the open core gains `OndaStrings.PieOther` / `PieTotal`.
- **API reference (`docs/api`):** one Turkish page per public type with every property (type, default value), event, method and related enum/EventArgs, generated from the XML docs by `tools/Onda.DocGen`; every public member of the open core now has an XML summary.
- **Onda Pro — report designer (`OndaReportDesigner`):** banded reports (report/page header, group header/footer, detail, report footer, page footer) designed by drag and drop, with fields, totals, carried totals (`{RunSum:...}`), page numbers and amounts in Turkish words; ready invoice template, `.ondarpt` files, undo/redo, preview, print and PDF through `OndaPrintPreview`. The open core gains the texts (`OndaStrings.Report*`) and an internal custom-drawing hook in the print pipeline; the demo shows the page when built with Pro.

## [1.6.0] — 2026-12-04

Developer tools for large business applications: server-mode grid for millions of rows, a source generator for forms and columns, undo/redo, theme files and a code editor, plus four new components.

### Added
- **Server mode for `OndaGrid`:** `SetDataProvider(IOndaDataProvider<T>)` shows millions of rows without loading them: pages are fetched asynchronously as you scroll, missing rows are drawn as skeletons, and the filter row, header sorting and search become queries. `OndaQueryableDataProvider<T>` turns them into an `IQueryable` expression tree (Where / OrderBy / Skip / Take with parameterised values), so EF Core and other LINQ providers run them in the database; `OndaListDataProvider<T>` works on in-memory lists; `OndaPageCache<T>` caches pages, prefetches in the scroll direction and cancels stale requests. Error row with "Retry", `DataLoading` / `DataLoaded` / `DataError` events and live statistics. Benchmarks in `tests/Onda.Benchmarks` (BenchmarkDotNet).
- **Onda Source Generator:** put `[OndaForm]`, `[OndaField]` and `[OndaColumn]` on a plain class and an edit form (`XOndaForm.Edit`) and grid/list columns (`XOndaForm.Configure`) are generated at compile time: no reflection, AOT- and trimming-friendly, C# 7.3 compatible output, smart defaults from property types and names, eleven diagnostics (ONDA001–ONDA011). Shipped inside the `Onda.WinForms` package as an analyzer.
- **Undo and redo:** `OndaUndoStack` (groups, merging of consecutive typing, limit, dirty tracking, history) and `OndaUndo.Attach(form)`, which records every Onda input and makes Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z work anywhere on the form, focusing and highlighting the restored field. `OndaEditForm` and `OndaGrid` (cell edits, row moves) use it; `OndaAction.Undo` / `Redo`.
- **Theme files:** `OndaThemeTokens` (both palettes, radius, font, density) with JSON import/export, `OndaTheme.Export` / `Apply(tokens)` / `LoadFile` / `SaveFile`, and WCAG contrast checks.
- **`OndaCodeEditor`:** a code editor drawn from scratch — SQL, JSON, C# and XML highlighting, line numbers, find/replace with Turkish-aware matching, go to line, auto-indent and bracket pairing, multi-line comment toggle, line moving, completion provider, diagnostic markers with tooltips, IME support.
- **`OndaMentionBox`:** comment box with `@` people and `#` record mentions shown as chips, suggestions with avatars, markup import/export and Ctrl+Enter submit.
- **`OndaStatusFlow`:** workflow status strip (quote → approval → shipping → invoice) with done/current/pending/skipped/failed steps, animated progress and a vertical layout for narrow spaces.
- **`OndaColorPicker`:** colour input with saturation/value square, hue and alpha bars, hex/RGB/HSL entry, palettes, recent colours and an eyedropper.
- **`OndaSplitButton`:** main action plus a drop-down menu, optionally remembering the last choice.
- Demo: theme editor, undo, server mode, source generator, code editor, mention, status flow and colour picker pages.
- User guide: new "Geliştirici araçları" page (server mode, source generator, undo/redo, theme files, code editor) and sections for `OndaMentionBox`, `OndaColorPicker`, `OndaStatusFlow` and `OndaSplitButton`.
- Project health: code of conduct, security policy, issue and pull request templates; SourceLink and symbol packages (`.snupkg`).

### Changed
- `OndaPanel` with `AutoScroll` uses dark scrollbars in dark theme.
- The dark-theme accent is lightened only as far as white text on it keeps a 4.5:1 contrast ratio.

## [1.5.1] — 2026-12-01

Visual Studio designer fixes for projects that reference the DLLs directly.

### Fixed
- The designer no longer writes theme-driven values into `InitializeComponent`: the transparent background and theme font of every control, and the theme colours of `OndaLabel` and `OndaPanel`. Previously an app that started in dark theme showed designer-placed labels and panels in light-theme colours.
- Default texts that come from `OndaStrings` (placeholders of date, time, lookup and combo inputs; `OndaFileDrop`, `OndaListView`, `OndaTreeView` and `OndaGrid` texts; the `OndaEmptyState` accessible name) are no longer frozen into designer code, so `OndaStrings.English()` also changes controls placed in the designer.
- `OndaAvatarGroup` no longer serializes an empty `Names` list.

### Added
- NuGet package: Visual Studio adds the controls to an "Onda" toolbox tab when the package is installed (`tools/VisualStudioToolsManifest.xml`).
- Designer tests: every toolbox control is added to a `DesignSurface`, and theme and language defaults must not be serialized.
- User guide: using the DLLs in Visual Studio (references, toolbox, `OndaForm` title bar area).

## [1.5.0] — 2026-12-01

Six new components that the big suites and skin libraries do not ship ready-made, a project template and visual regression tests.

### Added
- **`OndaTour`:** in-app product tours. A layered overlay dims the window and cuts a rounded spotlight around the target; an arrowed balloon with title, text, progress dots and Back/Next/Finish moves smoothly between steps. Automatic placement that stays on screen, keyboard (→/Enter, ←, Esc), `BeforeShow` per step, optional target interaction, and `ShowOnce(form, key)` to show a tour only once.
- **Notification center:** `OndaNotificationBell` (bell with unread badge, shake on new items) and `OndaNotificationCenter` with a popup panel — Today / Yesterday / This week / Earlier groups, All / Unread tabs, mark read, remove, inline action button, relative times, virtual drawing, full keyboard support and optional toasts.
- **Turkish address input:** `OndaAddressPicker` (province and district lookups with Turkish-aware search, neighbourhood suggestions through `NeighborhoodProvider`, postal code checked against the province, Stacked / Compact / Inline layouts) and, in Onda.Core, `OndaTurkey` (81 provinces, 973 districts, postal code rules) and `OndaAddress`.
- **`OndaSignaturePad`:** smooth, speed-sensitive ink with undo and clear (clear can be undone), PNG / SVG export, compact text format for databases (`ToData` / `LoadData`), `LoadStrokes`, DPI-independent coordinates and required-field validation through `OndaValidate.All`.
- **`OndaCalendarHeatmap`:** year (GitHub-style) and month views of daily values, quantile or fixed thresholds, custom colour scale, tooltips, click and range selection, keyboard navigation and an entrance wave.
- **Printing without dependencies:** `OndaPrintDocument` (headings, paragraphs, key–value boxes, tables with repeated headers and totals, images, signature lines; `FromGrid` / `FromListView`) paginated on A4, and `OndaPrintPreview` with page thumbnails, zoom, portrait/landscape, printing and saving as PDF.
- **Visual regression tests:** components are rendered in light and dark theme and compared with stored images in CI.
- **Project template:** `dotnet new install Onda.Templates`, then `dotnet new onda-app -n MyApp` creates a ready-to-run WinForms application with a side menu, a dashboard (summary cards, activity timeline, quick actions), a customer list with search, filters and an edit form, and theme settings that are remembered. Options: `--Framework net10.0-windows | net8.0-windows | net48`, `--Company`, `--OndaVersion`. CI builds the template for all three frameworks.

### Fixed
- `OndaGantt` (Onda Pro): adding the first tasks after the control has been sized no longer scrolls the timeline away from them.
- `OndaTooltip` and the tour balloon no longer change the process-wide `StringFormat.GenericTypographic` object (centering and no-wrap could leak into other text drawn with it).

## [1.4.0] — 2026-11-29

Building blocks for modern business screens, two new Onda Pro showcase components, and a complete user guide.

### Added
- **`OndaTagBox`:** tag/chip input like Linear and Notion — wrapping rows, coloured dots, Turkish-aware suggestions, "create" row (`AllowCustom`), `MaxTags`, duplicate guard, two-step Backspace delete, drag to reorder, cancellable `TagAdding`, and `TagValidator` for marking invalid chips (e.g. bad e-mail addresses).
- **`OndaDrawer`:** sliding side panel (right, left or bottom) with a dimmed owner, outside-click/Esc close, cancellable `Closing`, fixed button strip, resizable width that can be remembered, and a pinned mode that sits next to the content without dimming.
- **`OndaAccordion`:** collapsible sections with title, subtitle, icon and badge, animated height, `SingleExpand`, full keyboard support and drag-to-reorder sections.
- **`OndaTimeline`:** activity feed with coloured nodes, relative times ("3 dk önce", "dün 14:20"), day group headers, "more" for long descriptions, virtual drawing for thousands of items and an animated entrance for new items.
- **Building blocks:** `OndaAvatar` / `OndaAvatarGroup` (Turkish initials, stable colours, presence dot, "+3"), `OndaBadge`, `OndaProgress` (bar and ring, indeterminate, smooth value changes), `OndaEmptyState` (icon, title, description, actions; drops the icon and then the description when space is short, so buttons are never clipped) and `OndaRating` (half stars, hover preview, keyboard).
- **`OndaGridColumn.Fill`:** a column takes the remaining width (several fill columns share it); `Width` becomes its minimum.
- **User guide** in Turkish under [`docs/`](docs/README.md): getting started, grid, list and form screens, inputs, shell and navigation, feedback, theming and localisation, Onda Pro, and an honest comparison with other WinForms libraries.
- `OndaStrings`: Turkish and English texts for all new components.

### Onda Pro
- **`OndaDashboard`:** drag-and-drop tile dashboard on a 12-column grid — tiles lift and neighbours slide out of the way, corner resizing, tile menu (refresh, full screen, remove), `Locked`, responsive columns and `SaveLayout`/`LoadLayout`.
- **`OndaGantt`:** project timeline with a task tree, day/week/month scales and Ctrl+wheel zoom, today line, weekend shading, drag to move, resize and set progress, milestones, summary tasks, dependency arrows and optional automatic pushing of dependent tasks.

### Changed
- Demo: the menu is grouped into sample app, data entry, navigation and layout, interaction and Onda Pro; every page was checked at 1240×800 and full size in light and dark themes, and pages no longer clip text or buttons in small windows.
- Demo: `--tour <folder> [--docs]` saves screenshots of every page in both themes.

### Fixed
- `OndaGantt` no longer draws half-clipped task labels at the left edge of the timeline.

## [1.3.0] — 2026-11-28

Web-style interactions everywhere: things lift, slide and settle like in a modern web app.

### Added
- **Drag to reorder** with animated gaps, an opaque lifted ghost, Esc to cancel and edge auto-scroll: `OndaGrid.AllowRowReorder` (rows), `OndaTabs.AllowTabReorder` (Chrome-style tabs), `OndaTreeView.AllowNodeDrag` (before/after/inside, auto-expand on hover, no dropping into its own subtree). Each has a keyboard alternative.
- **`OndaContextMenu`:** right-click menu with icons, shortcuts, check marks, danger items and submenus; fade-in, full keyboard support. `OndaToolbar` menus now use it and can be driven from the keyboard.
- **`OndaTooltip`:** modern tooltips with delay and fade; used by toolbar hints, collapsed side menu, truncated tab titles and truncated grid cells.
- **Loading states:** `OndaGrid.IsLoading` (shimmering skeleton rows) and the new `OndaSkeleton` control.
- **Motion:** toasts slide in, pause on hover, show a progress bar, can be swiped away, stack with a "+N" card and support an action (`OndaToast.Undo`); dialogs can dim their owner and scale in (`OndaForm.DimOwner`, `AnimateOpen`; message boxes by default); `OndaCard.Hoverable`/`Clickable`; springy switches, drawn check marks, smooth focus rings, sliding error text and `OndaInputBase.Shake()`. `OndaTheme.Animations` turns all of it off (also off automatically when Windows UI effects are disabled).

### Changed
- `OndaTabs` truncates titles longer than 220 px with "…" (full title in the tooltip).

## [1.2.0] — 2026-11-28

### Onda Pro
- **Scheduler:** day, week, month and resource-timeline views; overlapping appointments laid out side by side, now indicator, all-day lane, drag to create, move and resize with cancellable change events.
- **Kanban board:** Trello-style drag and drop with animated gaps, WIP limits, collapsible columns, tags, avatars, due dates and Turkish-aware search.
- **Pivot grid:** rows × columns with subtotals and grand totals, drag-and-drop field panel, filters, % of row/column/total, heat map and drill-down; 100,000 rows in about half a second.

### Added
- `OndaStrings`: Turkish and English texts for the Pro scheduler, Kanban board and pivot grid.

## [1.1.0] — 2026-11-28

Six new components for everyday ERP screens, all MIT.

### Added
- **Master-detail grid:** `OndaGrid.DetailSource` and `DetailGridSetup` show a nested grid under any row (invoice → lines), with `ExpandRow`/`CollapseRow`/`ToggleRow`, `DetailExpanded`/`DetailCollapsed` events and keyboard support (`Ctrl+→` / `Ctrl+←`, `+` / `-`). Expanded rows survive filtering, searching and sorting.
- **`OndaDateRangePicker`:** date range input with 11 presets (today, this/last week, this/last month, last 7/30 days, this quarter, this/last year), a two-month calendar with hover preview, typed ranges (`1.11-30.11`) and `Compute(preset, today)` for reports.
- **`OndaNumericUpDown`:** number input with spin buttons (hold to repeat), arrow/PageUp/PageDown/wheel stepping, min/max, decimal places and Turkish number formatting.
- **`OndaTimePicker`:** time input with quick typing (`930` → 09:30), arrow-key stepping, min/max and a drop-down list of times.
- **`OndaSplitContainer`:** two-pane container with a draggable splitter, min sizes, fixed panel, collapse button and optional layout persistence (`AutoSaveKey`).
- **`OndaFileDrop`:** drag-and-drop file area with type, size and count limits, a file list and `FileRejected` reasons.
- All new texts are in `OndaStrings` (Turkish and English).

### Fixed
- `OndaSideMenu` now scrolls (wheel, thin indicator, keeps the selected item visible) when its items do not fit; previously the last items were cut off.

## [1.0.0] — 2026-11-28

First stable release. Onda 1.0 adds the UI-independent `Onda.Core`, six new WinForms components, per-monitor DPI scaling and UI Automation accessibility, and .NET Framework 4.8 support. The public API is now locked by analyzers, and every user-visible text (including accessibility names) is available in Turkish and English through `OndaStrings`.

### Added
- **.NET Framework 4.8 support:** `Onda.WinForms` now also targets `net48` (with `Onda.Core` on .NET Standard 2.0), so existing .NET Framework ERP applications can use it from NuGet. Behavior on .NET 8 / .NET 10 is unchanged; the test suite runs on net48 as well.
- **New WinForms components:** `OndaListView` + `OndaEditForm<T>` (ready-made CRUD screens), `OndaTabs`, `OndaToolbar`, `OndaTreeView`, `OndaWizard`, `OndaCommandPalette` (Ctrl+K). Each has a demo page and tests.
- `OndaGrid`: `FrozenColumnCount` (frozen columns) and drag-to-reorder column headers (`AllowColumnReorder`, `ColumnsReordered`).
- **Onda.Core** (.NET Standard 2.0 + .NET 8): UI-independent rules shared by WinForms and Blazor — `OndaRules` (TCKN, VKN, IBAN, phone, e-mail), `OndaText` (Turkish folding, multi-word search, highlight ranges), `OndaFilter` (`>1000`, `<>0` …), `OndaFormat`.
- **`OndaDataView<TItem, TColumn>`** in Onda.Core: the grid data engine (column filters, multi-word search, stable sorting, totals) with no UI dependency. `OndaValues` holds the shared compare/number rules.
- **`OndaStrings`** in Onda.Core: every user-visible text of the WinForms and Blazor components (action buttons, message boxes, toasts, validation messages, grid footer and filter hints, date picker, lookup, shell tooltips, Excel total row). Turkish by default, `OndaStrings.English()` built in, `With(...)` to override single texts.
- **High DPI (Per-Monitor V2) and accessibility:** every WinForms component scales its layout, drawing and popups with the monitor DPI (public sizes such as `RowHeight` and column `Width` stay logical 96-DPI values). Interactive controls expose UI Automation / MSAA objects (role, name, value, state, default action and child items for tabs, menu, tree, grid rows, toolbar, command palette); the demo runs as `PerMonitorV2`.
- Accessibility action and fallback names (`ActionClick`, `ActionSelect`, `ActionOpen`, `ActionExpand`, `ActionCollapse`, `ActionRun`, `ActionToggle`, `A11yMenu`, `A11yTabs`, `A11yToolbar`, `A11yTree`, `A11yTable`) and `StepAnnouncementFormat` are now part of `OndaStrings`; `OndaWizard.StepAnnouncementFormat` falls back to it when not set.
- 131 new tests (185 in total), including UI-free data engine tests.

### Changed
- The public API of Onda.Core, Onda.WinForms and Onda.Web is now recorded in `PublicAPI.*.txt` files and enforced by `Microsoft.CodeAnalysis.PublicApiAnalyzers`; accidental removals, changes and unrecorded additions fail the build.
- `OndaValidate` (WinForms) and `Onda.Web.Core.OndaFormat` now delegate to Onda.Core; public API unchanged.
- WinForms and Blazor grids share one search rule: every word must appear in at least one column (Blazor no longer matches across column boundaries).
- WinForms grid parses each column filter once per view refresh instead of once per row.
- WinForms and Blazor grids run on `OndaDataView`: same filtering, sorting (nulls first, mixed numeric types compared as numbers) and totals.
- Blazor grid computes its view once per render instead of once per access (count, page, totals).
- `OndaMessageBox` title parameters, `OndaGrid.EmptyText` (WinForms) and Blazor `EmptyText`, `SearchPlaceholder`, `CountSuffix`, `OndaEmpty.Title` default to `null`/empty and fall back to `OndaStrings.Current`. Code that passes its own text is unaffected.

### Fixed
- Sorting or summing a `char` column no longer throws.

## [0.4.0] — 2026-11-27

### Added
- `Onda.WinForms` now targets both **.NET 8** and **.NET 10**.
- Unit test suite (`tests/Onda.Tests`): TCKN, VKN, IBAN, phone and e-mail validation; grid filter expressions, Turkish-aware search, sorting, totals and `DataTable` binding.
- Continuous integration on GitHub Actions; NuGet packages with README and icon.
- English README.

### Changed
- The public API of Onda.Core, Onda.WinForms and Onda.Web is now recorded in `PublicAPI.*.txt` files and enforced by `Microsoft.CodeAnalysis.PublicApiAnalyzers`; accidental removals, changes and unrecorded additions fail the build.
- **Open core.** Grid grouping (with group totals), Excel export, `OndaChart` and `OndaStatCard` moved to **Onda Pro**. Everything else stays MIT.
- `OndaSegmented.Items` is now serialized correctly by the .NET 10 WinForms designer.

### Fixed
- `Gfx.Text` respects the current clip region, so text no longer bleeds into the filter row while the grid scrolls.

## [0.3.0] — 2026-11

- Grid grouping with totals, inline editing with change tracking, xlsx export.
- `Onda.Web` (Blazor) first release.

## [0.2.0] and earlier

- Initial components: grid, inputs, date picker, lookup, side menu, theme engine.
