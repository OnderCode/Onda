# Tema, yerelleştirme, yüksek DPI ve erişilebilirlik

Bu sayfa bütün bileşenleri ilgilendiren ortak konuları toplar: açık/koyu tema ve vurgu rengi (`OndaTheme`), ekrandaki bütün metinlerin dili (`OndaStrings`), yüksek DPI ve çok monitör desteği, erişilebilirlik, .NET Framework 4.8 notları ve kendi kontrolünüzü `OndaControl`'den türetme. Bütün örneklerde `using Onda;` var sayılır.

- [OndaTheme](#ondatheme)
- [OndaStrings](#ondastrings)
- [Yüksek DPI](#yüksek-dpi)
- [Erişilebilirlik](#erişilebilirlik)
- [.NET Framework 4.8 notları](#net-framework-48-notları)
- [Kendi kontrolünü yazma](#kendi-kontrolünü-yazma)

---

## OndaTheme

Onda'nın tema motoru. Bütün bileşenler renklerini, köşe yuvarlaklığını ve yazı tiplerini buradan alır. Temayı değiştirdiğinizde açık olan bütün pencereler ve kontroller anında yeni görünüme geçer; yeniden başlatmak ya da kontrolleri yeniden oluşturmak gerekmez.

![Açık tema](images/look-acik.png)

### Hızlı başlangıç
```csharp
// Uygulama başlarken, ilk pencereden önce
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));   // koyu tema, mor vurgu
OndaTheme.Radius = 12;                                               // daha yuvarlak köşeler

// Sonradan: yalnız modu değiştir, vurgu rengi korunur
OndaTheme.Apply(OndaThemeMode.Light);

// Açık/koyu arasında geçiş
OndaTheme.Toggle();

// Geçerli durum
bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
Color accent = OndaTheme.Accent;
```

### Önemli özellikler ve yöntemler
| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Apply(mode, accent = null)` | yöntem | | Modu ve (verilirse) vurgu rengini uygular, paleti yeniden kurar, `Changed` olayını tetikler. `accent` verilmezse mevcut vurgu rengi kalır. |
| `Toggle()` | yöntem | | Açık ↔ koyu (vurgu rengi aynı kalır). |
| `Mode` | `OndaThemeMode` | `Light` | `Light` ya da `Dark`. Salt okunur; `Apply` ile değişir. |
| `Accent` | `Color` | `37, 99, 235` (mavi) | Vurgu rengi. Salt okunur; `Apply` ile değişir. |
| `Colors` | `OndaPalette` | açık palet | Geçerli renk paleti (aşağıda). Salt okunur. |
| `Radius` | `int` | `8` | Köşe yuvarlaklığı, mantıksal piksel (0–20 arasına kırpılır). Değişince `Changed` tetiklenir. |
| `Animations` | `bool` | `true` | Geçiş animasyonlarını açar/kapatır; bkz. [Hareket](geri-bildirim.md#hareket-ve-animasyonlar). `Changed` tetiklemez. |
| `Font`, `FontSemibold`, `FontSmall`, `FontSemiboldSmall`, `FontSemiboldLarge`, `FontTitle`, `FontHeader`, `FontValue`, `FontMono` | `Font` | Segoe UI / Consolas | Ortak yazı tipleri (gövde 9,75 pt). |
| `IconFamily`, `IconFont`, `IconFontSmall`, `IconFontLarge` | | | Windows 11'de "Segoe Fluent Icons", Windows 10'da "Segoe MDL2 Assets"; hangisi kuruluysa o seçilir. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `OndaTheme.Changed` | `Apply`, `Toggle` ya da `Radius` ile tema, vurgu rengi veya köşe yuvarlaklığı değişince. `sender` `null`'dır. |

### Renk paleti (OndaTheme.Colors)
`OndaPalette` 13 renk içerir. Bileşenlerinizi çizerken renkleri her seferinde buradan okuyun.

| Renk | Açık tema | Koyu tema | Kullanım |
|---|---|---|---|
| `Background` | `#F3F5F9` | `#0F1115` | Sayfa zemini |
| `Surface` | `#FFFFFF` | `#181B21` | Kart, panel, giriş yüzeyi |
| `SurfaceAlt` | `#F0F2F6` | `#21252D` | İkincil yüzey, iz (track) |
| `Border` | `#DCE1E8` | `#2D323C` | Çerçeve, ayırıcı |
| `BorderStrong` | `#B4BCC8` | `#4A5160` | Vurgulu çerçeve |
| `Text` | `#111827` | `#E8EAED` | Ana yazı |
| `TextMuted` | `#6B7280` | `#9AA1AC` | İkincil yazı |
| `Primary` | vurgu rengi | vurgu rengi, %10 açılmış | Birincil eylem, seçili öğe |
| `OnPrimary` | beyaz | beyaz | `Primary` üzerindeki yazı |
| `Success` | `#16A34A` | `#22C55E` | Başarılı, aktif |
| `Warning` | `#D97706` | `#F59E0B` | Uyarı, bekliyor |
| `Danger` | `#DC2626` | `#EF4444` | Hata, silme |
| `Info` | `#2563EB` | `#3B82F6` | Bilgi |

Renk yardımcıları için `ColorX` sınıfı vardır: `Blend(a, b, t)`, `Shade(c, t)` (pozitif açar, negatif koyulaştırır), `Alpha(c, alfa)`, `HueShift(c, derece)`, `FromHsl(...)` ve koyu temada rengi biraz açan `Readable(c)`.

![Koyu tema](images/look-koyu.png)

### Temayı kaydetme ve geri yükleme
```csharp
// Kapanırken
Settings.Default.Dark = OndaTheme.Mode == OndaThemeMode.Dark;
Settings.Default.Accent = OndaTheme.Accent;
Settings.Default.Save();

// Açılırken (ilk pencereden önce)
OndaTheme.Apply(Settings.Default.Dark ? OndaThemeMode.Dark : OndaThemeMode.Light, Settings.Default.Accent);
```

### Tema değişince kendi ekranını güncelleme
Onda kontrolleri ve `OndaForm` temayı kendiliğinden izler. Standart WinForms kontrollerini (ya da kendi çizimlerinizi) temaya uydurmak için `Changed` olayına bağlanın ve işiniz bitince bağlantıyı koparın:

```csharp
public partial class ReportForm : OndaForm
{
    public ReportForm()
    {
        InitializeComponent();
        OndaTheme.Changed += OnThemeChanged;
        OnThemeChanged(null, EventArgs.Empty);
    }

    void OnThemeChanged(object? sender, EventArgs e)
    {
        legacyLabel.ForeColor = OndaTheme.Colors.TextMuted;
        legacyPanel.BackColor = OndaTheme.Colors.Surface;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        OndaTheme.Changed -= OnThemeChanged;   // statik olay: bağlantıyı koparmazsanız form bellekte kalır
        base.OnFormClosed(e);
    }
}
```

### İpuçları
- `OndaTheme.Colors` her `Apply` çağrısında yeni bir nesneyle değişir. Rengi bir alanda saklamayın; çizim sırasında `OndaTheme.Colors.X` (ya da `OndaControl` içinde `C.X`) okuyun.
- İlk pencereyi göstermeden önce `Apply` çağırırsanız açılışta tema titremesi olmaz.
- Koyu temada `Primary` rengi vurgu renginin %10 açılmış halidir; vurgu rengini seçerken her iki temada da deneyin.
- Köşe yuvarlaklığı `Radius` ile tek yerden verilir: keskin için 3, normal için 8, yuvarlak için 14 iyi görünür.

---

## OndaStrings

Bileşenlerin ekranda gösterdiği bütün metinler (düğme adları, mesaj başlıkları, doğrulama iletileri, ay ve gün adları, tablo alt bilgileri…) tek bir sınıfta toplanır. Varsayılan dil, ilk erişimde `CultureInfo.CurrentUICulture`'a bakılarak seçilir: iki harfli dil kodu `tr` ise Türkçe, değilse İngilizce. WinForms ve Blazor bileşenleri aynı metinleri kullanır.

### Hızlı başlangıç
```csharp
// Hazır İngilizce
OndaStrings.Current = OndaStrings.English();

// Türkçe metinleri koru, birkaçını değiştir
OndaStrings.Current = OndaStrings.Turkish().With(s =>
{
    s.Save = "Kaydet ve kapat";
    s.Delete = "Kaldır";
    s.DeleteConfirm = "Seçili kayıt kalıcı olarak silinsin mi?";
});

// Türkçeyi açıkça seç (kültürden bağımsız)
OndaStrings.UseTurkish();

// Başlangıca dön (null = arayüz kültürüne göre yeniden seçilir)
OndaStrings.Current = null!;
```

### Üyeler
| Üye | Açıklama |
|---|---|
| `OndaStrings.Current` | Bileşenlerin kullandığı metin kümesi. İlk erişimde arayüz kültürüne göre seçilir (`tr` → Türkçe, aksi halde İngilizce). `null` atanırsa yeniden kültüre göre seçilir. |
| `CultureName`, `GetCulture()` | Ay ve gün adlarının, sayıların yazıldığı kültür (`tr-TR` ya da `en-US`). Metinleri başka dile çevirirseniz bunu da o dile alın; programın kültürü aynı dildeyse (ör. `en-GB`) o kullanılır. |
| `OndaStrings.UseTurkish()` | `Current`'ı Türkçe yapar (kültürden bağımsız). |
| `OndaStrings.Turkish()` | Türkçe metinlerin yeni bir kopyası. |
| `OndaStrings.English()` | İngilizce metinlerin yeni bir kopyası. |
| `With(Action<OndaStrings> change)` | Kopya alır, değiştirir, kopyayı döner; asıl nesne değişmez. |
| `OndaStrings.Format(format, args)` | Biçim metnini geçerli kültürle doldurur. |

Metinler düz özelliklerdir (`Save`, `Cancel`, `Loading`, `Undo`, `TimelineToday`, `PivotGrandTotal`…) ve ayarlanabilir.

### Metin türleri
- **Düz metin:** `Save = "Kaydet"`.
- **Biçim metni:** `{0}`, `{1}` yer tutucular içerir; adı genelde `Format` ile biter (`RecordsFormat = "{0:N0} kayıt"`, `TimelineMinutesAgoFormat = "{0} dk önce"`). Yer tutucuların sırasını ve sayısını koruyun.
- **Diziler:** `DayNamesShort` (Pazartesi ile başlayan 7 kısa gün adı), `DayNames` (Pazar ile başlayan 7 gün adı), `MonthNames` ve `MonthNamesShort` (12 ay adı). Boyutları değişmemelidir.

### Kendi dilini tanımlama
Hazır olmayan bir dil için en kolay yol, `English()` ya da `Turkish()` kopyasından başlayıp çevirdiğiniz metinleri yazmaktır; çevirmediğiniz metinler o dilde kalır.

```csharp
OndaStrings.Current = OndaStrings.English().With(s =>
{
    // Düğmeler ve başlıklar
    s.Save = "Speichern"; s.Cancel = "Abbrechen"; s.Delete = "Löschen"; s.Close = "Schließen";
    s.Yes = "Ja"; s.No = "Nein"; s.Ok = "OK";
    s.Info = "Information"; s.Warning = "Warnung"; s.Error = "Fehler"; s.Question = "Frage";
    s.Loading = "Wird geladen";
    s.Undo = "Rückgängig";

    // Biçim metinleri: yer tutucuları koru
    s.RecordsFormat = "{0:N0} Datensätze";
    s.FilteredRecordsFormat = "{0:N0} / {1:N0} Datensätze";
    s.ToastOverflowFormat = "+{0} Benachrichtigungen";

    // Takvim adları
    s.DayNamesShort = new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" };
    s.DayNames = new[] { "Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag" };
    s.MonthNames = new[] { "Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember" };
});
```

### Tek bir bileşende değiştirme
Bazı bileşenlerde ilgili metnin kendi özelliği vardır; verilirse genel metni ezer, verilmezse `OndaStrings.Current`'a bakılır:

```csharp
OndaToast.UndoText = "Geri al";
timeline.TodayText = "Bugün";
timeline.EmptyTitle = "Bu fatura için hareket yok";
grid.LoadingText = "Müşteriler getiriliyor…";
skeleton.LoadingText = "Yükleniyor";
avatarGroup.MoreText = "{0} kişi daha";
```

### İpuçları
- `OndaStrings.Current` atamasını uygulamanın başında, pencereler açılmadan önce yapın. Bazı metinler (ör. `OndaAction` ile gelen düğme yazısı) ilgili özellik ayarlandığı anda okunur; sonradan dil değiştirirseniz açık ekranları yeniden oluşturmanız gerekebilir.
- `OndaStrings` dili değiştirir ama kültürü değiştirmez. Sayı, tarih ve para biçimi için `CultureInfo.CurrentCulture` ayrıca ayarlanmalıdır (demo uygulama `tr-TR` kullanır).
- Tarih kalıpları (`TimelineDateFormat`, `TimelineFullDateFormat`) yer tutucu sırasıyla dile uyarlanır; örneğin İngilizce sürüm "{1} {0}" kullanır ("November 12" gibi).
- Eksik bir metin görürseniz önce `OndaStrings` içinde özellik adını arayın; çoğunlukla ilgili bileşenin adıyla başlar (`Kanban…`, `Pivot…`, `Timeline…`).

---

## Sağdan sola (RTL)

Arapça, İbranice, Farsça gibi dillerde arayüz sağdan sola akar. Onda bunun için WinForms'un standart `RightToLeft` özelliğini kullanır (`WS_EX_LAYOUTRTL` kullanılmaz): kontrol çizimi ve fare vuruşları yansıtılır.

### Hızlı başlangıç
```csharp
// Formun tamamı: alt kontroller değeri ebeveynden miras alır
form.RightToLeft = RightToLeft.Yes;

// Tek bir kontrol
textBox.RightToLeft = RightToLeft.Yes;

// Bildirimler (kendi formu olmayan) için
OndaToast.RightToLeft = RightToLeft.Yes;
```

### Neler yansır
- **Tam yansıtma (düzen, hiza, ikon, açılır ok, vuruş testi):** OndaTextBox ve giriş ailesi (OndaLookup/OndaComboBox, OndaDatePicker ve takvimi, OndaNumericUpDown), OndaCheckBox, OndaRadio, OndaSwitch, OndaButton, OndaCard başlığı, OndaSideMenu, OndaTabs, OndaForm başlık çubuğu (denetim düğmeleri sola geçer), OndaGrid (ilk kolon sağda, kaydırma ve filtre kutuları dahil), OndaToast, OndaMessageBox, OndaToolbar.
- **Yalnız okuma yönü:** diğer bütün Onda kontrollerinde yazı sağdan sola okuma sırasıyla çizilir, ama yerleşim yansıtılmaz. OndaFormLayout'ta etiketler soldaki konumunda kalır.
- Açılan pencereler (liste, takvim) sahibinin yönünü alır; açılır liste sağ kenara hizalanır.

### Kendi kontrolünde
`OndaControl`'den türeyen bir kontrolde `IsRtl`, `Mirror(Rectangle)` ve `MirrorX(int)` yardımcıları vardır; `Gfx.Text` ortam yönünü kendisi uygular, `Gfx.TextRtl`, `Gfx.FlipAlign`, `Gfx.Rtl` ve `Gfx.Mirror` elle kullanım içindir. Kendi çizimini yansıtmak için `SupportsRtl` üyesini `true` yapıp dikdörtgenleri `RtlRect(...)` ile hesaplayın.

### İpuçları
- Konumları elle verilen düzenlerde (`SetBounds`) WinForms sağdan sola yansıtmayı kendisi yapmaz; konumu `parentWidth - x - width` ile hesaplayın ya da `OndaFormLayout` kullanın.
- Demo uygulamasında "Sağdan sola" sayfası Arapça örnek bir formla yön anahtarını gösterir.

### Tema değişimi ve iş parçacığı
`OndaTheme.Changed` herhangi bir iş parçacığından tetiklenebilir. Onda kontrolleri olayı kendi iş parçacıklarında işler (`BeginInvoke`); sapma ya da kilitlenme olmaz. Kendi kontrolün bu olaya abone oluyorsa `Dispose`'da abonelikten çık, işleyicide `InvokeRequired` denetle.

### Hata bildirimi
Beklenen ve zararsız hatalar sessiz geçilir; gerçek hatalar (ör. yazdırma) `OndaDiagnostics.Error` olayıyla bildirilir ve `Trace` uyarısı olarak yazılır: `OndaDiagnostics.Error += (_, e) => log.Warn(e.Source, e.Exception);`

## Yüksek DPI

Onda kontrolleri her monitörün DPI değerine göre kendini ölçekler (Per-Monitor V2). Pencereyi 100% ölçekli monitörden 150% ölçekliye sürüklediğinizde yazılar, ikonlar, çizgiler ve boşluklar yeniden hesaplanır; bulanıklık oluşmaz.

### Uygulamayı DPI duyarlı yapma
.NET 8 ve sonrasında proje dosyasına tek satır eklemek yeterlidir (şablonlardaki `ApplicationConfiguration.Initialize()` bunu uygular):

```xml
<PropertyGroup>
  <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
</PropertyGroup>
```

```csharp
[STAThread]
static void Main()
{
    ApplicationConfiguration.Initialize();     // DPI modu proje ayarından gelir
    Application.Run(new MainForm());
}
```

Kodla belirtmek isterseniz, hiçbir pencere oluşturulmadan önce:

```csharp
Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
```

.NET Framework 4.8 için `app.manifest` dosyası gerekir (Windows 10 1703 ve sonrası):

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}" />   <!-- Windows 10 / 11 -->
    </application>
  </compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
```

### Mantıksal boyutlar
Onda'nın boyutla ilgili özellikleri 96 DPI'a göre **mantıksal piksel** olarak yazılır ve kontrol bunları kendi DPI'ına göre ölçekler. Örneğin `OndaAvatar.AvatarSize = 40` her ekranda "40 piksellik" avatar demektir; 150% ölçekte 60 cihaz pikseli çizilir. Aynı kural köşe yuvarlaklığı (`OndaTheme.Radius`), halka kalınlığı (`OndaProgress.Thickness`), başlık çubuğu yüksekliği (`OndaForm.CaptionHeight`) ve benzeri özelliklerde geçerlidir. Düğmenin `ButtonSize` yüksekliği (30, 36, 44) de mantıksaldır.

`Size`, `Location`, `Bounds` gibi standart WinForms özellikleri her zamanki gibi cihaz pikseli değeri alır; bunları ölçeklemek için formunuzun `AutoScaleMode = AutoScaleMode.Dpi` ayarına ve standart WinForms ölçeklemesine güvenin.

### Hızlı başlangıç: kendi çiziminde ölçekleme
`OndaControl`'den türeyen bir kontrolde `Dpi(...)` yöntemini kullanın:

```csharp
int pad = Dpi(12);                 // 96 DPI'da 12, 144 DPI'da 18
float radius = Dpi(8f);            // kesirli değerler için float aşırı yükleme
float scale = DpiScale;            // 1.0 = 96 DPI, 1.5 = 144 DPI
```

### Önemli üyeler (OndaControl)
| Üye | Tür | Açıklama |
|---|---|---|
| `Dpi(int px)` | `int` | Mantıksal pikseli bu kontrolün DPI'ına göre ölçekler (en yakına yuvarlar). |
| `Dpi(float px)` | `float` | Kesirli değer için (çizgi kalınlığı, köşe yarıçapı). |
| `DpiScale` | `float` | Geçerli ölçek (`DeviceDpi / 96`). |
| `OnDpiScaleChanged()` | yöntem | Kontrol başka DPI'lı monitöre geçince çağrılır; DPI'a bağlı önbellekleri burada sıfırlayın. |

### İpuçları
- Çizimde sabit piksel yazmayın; her ölçüyü `Dpi(...)` ile sarın. Ölçü önbelleğe alıyorsanız `OnDpiScaleChanged` içinde geçersiz kılın.
- Yüksek DPI'da keskin görünmesi için ikonları görüntü (bitmap) yerine yazı tipi glifi (`OndaTheme.IconFont`) olarak kullanın; glifler her boyutta vektör kalır.
- `Dpi(int)` değeri yuvarlar; kesirli çizgi kalınlığı gerekiyorsa `Dpi(float)` kullanın.
- Pencere DPI'ı farklı bir monitöre geçtiğinde `OndaForm` başlık çubuğunu ve yerleşimini yeniden hesaplar.

---

## Erişilebilirlik

Onda kontrolleri ekran okuyucuya (Narrator, NVDA, JAWS) rolünü, adını, değerini ve durumunu bildirir; ayrıca klavyeyle kullanılabilir. Çoğu zaman ek bir şey yapmanız gerekmez, yalnızca anlamlı ad ve açıklama vermeniz yeterlidir.

### Roller ve adlar
| Kontrol | Rol | Ad / değer |
|---|---|---|
| `OndaButton` | Düğme | Metin (ya da eylem metni); rozet metni değer; `Busy` iken "meşgul" durumu |
| `OndaProgress` | İlerleme çubuğu | `Caption`; değer yüzde olarak; belirsizken "meşgul" |
| `OndaSkeleton` | Animasyon | `LoadingText` |
| `OndaAvatar` | Grafik | "Ad Soyad, Çevrimiçi" |
| `OndaAvatarGroup` | Grup | Bütün adlar ve "+N" |
| `OndaBadge` | Statik metin | Görünen metin ya da sayı |
| `OndaEmptyState` | Statik metin | "Başlık. Açıklama" |
| `OndaTimeline` | Liste, öğeleri liste öğesi | "Başlık, göreli zaman, kişi"; açıklama ayrıca |
| `OndaToast` | Uyarı | Başlık ve ileti; gösterilirken ekran okuyucuya uyarı olayı gönderilir |
| `OndaMessageBox` | Pencere (form) | Ad = başlık, açıklama = metin |
| `OndaGrid` | Tablo | `IsLoading` iken "meşgul" durumu |

Menü, sekme, araç çubuğu, ağaç ve tablo için adı verilmemişse kullanılan varsayılan adlar `OndaStrings` içindedir (`A11yMenu`, `A11yTabs`, `A11yToolbar`, `A11yTree`, `A11yTable`); eylem adları (Tıkla, Seç, Aç, Genişlet…) için `ActionClick`, `ActionSelect`, `ActionOpen` ve benzerleri vardır. Sihirbaz adım değişince "Adım 2 / 4: Adres" biçiminde duyurur (`StepAnnouncementFormat`).

### Kendi ad ve açıklamanızı verme
Standart `AccessibleName` ve `AccessibleDescription` özellikleri her zaman önceliklidir:

```csharp
var search = new OndaTextBox { Placeholder = "Ara…", AccessibleName = "Müşteri ara" };
var stars  = new OndaRating { Value = 4.5f, AccessibleName = "Anadolu Metal Sanayi puanı" };
var delete = new OndaButton { Action = OndaAction.Delete, AccessibleDescription = "Seçili müşteriyi siler" };
```

### Klavye
| Tuş | İşlev |
|---|---|
| Tab / Shift+Tab | Kontroller arasında gezinme |
| Boşluk | Düğme, onay kutusu gibi kontrolleri tıklama/işaretleme |
| Enter / Esc | `AcceptButton` / `CancelButton`; mesaj kutusunda varsayılan düğme / vazgeç |
| Ok tuşları, Home, End, PageUp, PageDown | Liste, ağaç, sekme, zaman akışı gibi kontrollerde gezinme |

Klavye odağı yalnızca klavyeyle gezilirken görünür bir odak halkasıyla gösterilir.

### İpuçları
- Yalnız ikon taşıyan düğmelere (örn. kapat, ayarlar) mutlaka `AccessibleName` verin; ikon glifini okuyucu anlamlandıramaz.
- Anlamı yalnızca renkle vermeyin: rozete ve bildirime her zaman metin yazın.
- Animasyonlar Windows'un arayüz efektleri ayarına uyar; bu ayar kapalıysa hareket de kapanır.
- Kendi kontrolünüz için `AccessibleRole` ve `AccessibleName` atayın; değer değişince `A11yNotify(AccessibleEvents.ValueChange)` ile okuyucuyu bilgilendirin.

---

## .NET Framework 4.8 notları

`Onda.WinForms` üç hedef için derlenir: `net48`, `net8.0-windows` ve `net10.0-windows`. Aynı paket hepsinde çalışır; API ve davranış aynıdır.

### Hızlı başlangıç
```csharp
// .NET Framework 4.8, SDK stili proje (Program.cs)
using System;
using System.Windows.Forms;
using Onda;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        OndaTheme.Apply(OndaThemeMode.Light);
        Application.Run(new MainForm());
    }
}
```

### Dikkat edilecekler
| Konu | Not |
|---|---|
| Örtük `using`'ler | `net48` projesinde `ImplicitUsings` yoktur; `System`, `System.Drawing`, `System.Windows.Forms` ve `Onda` için `using` satırlarını kendiniz yazın. |
| Yüksek DPI | `app.manifest` gerekir (yukarıdaki örnek). Windows 10 1703 öncesinde Per-Monitor V2 yoktur; kontroller sistem DPI'ına göre ölçeklenir. |
| `ApplicationConfiguration` | Yalnız .NET 6+ içindir; .NET Framework'te `Application.EnableVisualStyles()` ve manifest kullanın. |
| Palet kaydı | `OndaPalette` bir `record`'dur. Yalnız okuyorsanız sorun yoktur; `with` ifadesiyle kopya almak ya da `init` özelliklerini ayarlamak için C# 9 ve `IsExternalInit` tanımı gerekir. |
| Nullable | Kütüphane nullable açıklamalıdır; `net48` projeniz `Nullable` kapalıysa açıklamalar yok sayılır. |
| Simge yazı tipi | Windows 10'da "Segoe MDL2 Assets", Windows 11'de "Segoe Fluent Icons" kullanılır; seçim otomatiktir. Yuvarlak pencere köşeleri yalnız Windows 11'de görünür. |
| Erişilebilirlik | Aynı şekilde desteklenir; `net48` derlemesi ekran okuyucu bilgilerini aynı arabirimle verir. |

### İpuçları
- Çoklu hedef yapıyorsanız (`net48;net8.0-windows`) `OndaTheme`, `OndaStrings` ve bileşen kodunuz aynı kalır; ayrım yalnızca başlangıç kodundadır (`ApplicationConfiguration` / manifest).
- `net48`'de dil sürümünü `LangVersion` ile yükseltmek mümkündür ama çalışma zamanı kütüphaneleri (`IsExternalInit`, `Index/Range` gibi) .NET Framework'te yoktur; bunlara bağlı kod yazmayın ya da polyfill ekleyin.
- Demo uygulama `net10.0-windows` ile derlenir; `net48` için aynı kod, yalnızca proje dosyası ve manifest değişikliğiyle çalışır.

---

## Kendi kontrolünü yazma

Onda ile aynı davranan bir kontrol (tema, DPI, hover/animasyon, çift tamponlu çizim) yazmak için `OndaControl`'den türetin. Taban sınıf çizim ayarlarını, saydam zemini, hover geçişini, tema değişimini dinlemeyi ve animasyon döngüsünü hazır getirir.

### Hızlı başlangıç
Aşağıdaki kontrol, depo doluluğunu gösteren bir çubuktur: temadaki renkleri kullanır, her ölçüyü `Dpi` ile ölçekler, değer değişince yumuşakça ilerler.

```csharp
using Onda;

public sealed class StockLevel : OndaControl
{
    int _value;            // hedef (0–100)
    float _shown;          // ekranda çizilen (animasyonlu)

    public StockLevel()
    {
        Size = new Size(Dpi(180), Dpi(24));
        AccessibleRole = AccessibleRole.ProgressBar;
        AccessibleName = "Stok seviyesi";
    }

    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Max(0, Math.Min(100, value));
            if (OndaTheme.Animations && SystemInformation.UIEffectsEnabled) Animate();   // OnAnimate her karede çağrılır
            else { _shown = _value; Invalidate(); }
            A11yNotify(AccessibleEvents.ValueChange);
        }
    }

    protected override bool OnAnimate()
    {
        float step = 3f;
        _shown = _shown < _value ? Math.Min(_value, _shown + step) : Math.Max(_value, _shown - step);
        return _shown != _value;       // true: bir sonraki karede yine çağrılır
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var track = new RectangleF(0, (Height - Dpi(8)) / 2f, Width, Dpi(8));
        float r = track.Height / 2f;
        Gfx.FillRound(g, C.SurfaceAlt, track, r);                     // C = OndaTheme.Colors

        if (_shown > 0)
        {
            var fill = new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * _shown / 100f), track.Height);
            var color = _shown < 20 ? C.Danger : _shown < 50 ? C.Warning : C.Success;
            Gfx.FillRound(g, ColorX.Blend(color, C.Text, 0.15f * HoverT), fill, r);   // HoverT: 0..1 yumuşak hover
        }
    }

    protected override void OnThemeChanged()
    {
        // Renk önbelleği tutuyorsanız burada sıfırlayın; çizim zaten otomatik yenilenir.
    }

    protected override void OnDpiScaleChanged()
    {
        // Ölçüye bağlı önbellekleri (yazı tipi, yerleşim) burada geçersiz kılın.
    }
}
```

### OndaControl'ün sunduğu üyeler
| Üye | Açıklama |
|---|---|
| `C` | `OndaTheme.Colors` (`protected static`). Rengi her çizimde buradan okuyun. |
| `Dpi(int)`, `Dpi(float)`, `DpiScale` | Mantıksal pikseli ölçekler; bkz. [Yüksek DPI](#yüksek-dpi). |
| `Animate()` | Animasyonu başlatır. Ortak 60 fps zamanlayıcı, kontrol için `OnAnimate`'i çağırır; her karede ardından yeniden çizer. |
| `OnAnimate()` | `virtual bool`. Animasyon sürecekse `true`, bittiyse `false` döndürün; `false`'ta kontrol döngüden çıkar. |
| `OnThemeChanged()` | Tema (ya da vurgu/yarıçap) değişince çağrılır; çağrıdan sonra kontrol kendiliğinden yeniden çizilir. |
| `OnDpiScaleChanged()` | Monitör DPI'ı değişince çağrılır. |
| `HoverT` | 0–1 arası yumuşak hover değeri; renk geçişleri için. |
| `IsHover`, `IsPressed` | Fare üstünde / basılı. |
| `SetHover(bool)` | İç çocuk kontrolü olanlar hover durumunu buradan bildirir. |
| `ShowFocusRing` | Klavyeyle odaklandığında `true`; odak halkasını bu durumda çizin. |
| `A11yNotify(olay, çocuk = -1)` | Ekran okuyucuya olay bildirir. |

Yardımcı çizim sınıfları herkese açıktır: `Gfx.FillRound`, `Gfx.DrawRound`, `Gfx.Round`, `Gfx.Text`, `Gfx.Measure`, `g.Smooth()` ve `ColorX` renk fonksiyonları.

### İpuçları
- Renkleri alana kaydetmeyin; `C.Primary` gibi doğrudan okuyun. Kaydederseniz `OnThemeChanged` içinde güncelleyin.
- `OnAnimate` içinde iş bitince mutlaka `false` döndürün; `true` döndürmeye devam eden bir kontrol zamanlayıcıyı sürekli çalışır tutar.
- Onda'nın iç `Tween` ve `OndaMotion` yardımcıları herkese açık değildir; kendi geçişinizi basit bir adımla (yukarıdaki gibi) ya da zamanı ölçerek yazın. Hareketi `OndaTheme.Animations` ve `SystemInformation.UIEffectsEnabled` ayarlarına uydurun.
- Kontrol gizliyken (`Visible = false`) animasyon sürdürmeyin; `OnAnimate` içinde `Visible` ve `IsHandleCreated` kontrol edin.
- Tasarımcıda görünmesi için `[ToolboxItem(true)]` ekleyin; özellikler için `[Category("Onda")]` ve `[DefaultValue(...)]` kullanın.

[← Kılavuz ana sayfası](README.md)
