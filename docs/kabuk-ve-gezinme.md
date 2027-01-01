# Uygulama kabuğu, düzen ve gezinme

Bu bölüm, bir Onda uygulamasının iskeletini oluşturan bileşenleri anlatır: uygulama açılışı (`OndaApp`), kabuk (`OndaShell`) ve sayfa (`OndaPage`), çerçevesiz pencere, yan menü, kart ve panel gibi kapsayıcılar, sekmeler, araç çubuğu, ağaç, sihirbaz, bölücü, açılır bölümler, yan panel (çekmece), komut paleti, bağlam menüsü ve ipucu. Tümü `using Onda;` ile kullanılır, temaya (açık/koyu, vurgu rengi) ve DPI ölçeğine kendiliğinden uyar.

İçindekiler:

- [OndaApp](#ondaapp)
- [OndaShell](#ondashell)
- [OndaPage](#ondapage)
- [OndaForm](#ondaform)
- [OndaSideMenu ve OndaMenuItem](#ondasidemenu-ve-ondamenuitem)
- [OndaPanel](#ondapanel)
- [OndaCard](#ondacard)
- [OndaLabel](#ondalabel)
- [OndaTabs](#ondatabs)
- [OndaToolbar](#ondatoolbar)
- [OndaTreeView](#ondatreeview)
- [OndaWizard](#ondawizard)
- [OndaSplitContainer](#ondasplitcontainer)
- [OndaAccordion](#ondaaccordion)
- [OndaDrawer](#ondadrawer)
- [OndaCommandPalette](#ondacommandpalette)
- [OndaContextMenu](#ondacontextmenu)
- [OndaTooltip](#ondatooltip)
- [OndaTour](#ondatour)
- [OndaNotificationBell ve OndaNotificationCenter](#ondanotificationbell-ve-ondanotificationcenter)
- [OndaTrail](#ondatrail)
- [OndaFind](#ondafind)
- [OndaLink](#ondalink)
- [OndaSticky](#ondasticky)
- [OndaStamp](#ondastamp)

---

## OndaApp
Uygulamanın açılışı. Her programda yeniden yazılan parçaları üstlenir: kültür, tek kopya denetimi, açılış ekranı, beklenmeyen hata penceresi ve günlüğü, temanın ve pencere konumunun hatırlanması.

```csharp
[STAThread]
static int Main()
{
    ApplicationConfiguration.Initialize();          // .NET Framework'te gerekmez
    var app = new OndaApp("Stok Takip")
    {
        Culture = new CultureInfo("tr-TR"),
        SingleInstance = true,
    };
    app.Startup = async durum =>
    {
        durum.Report("Veritabanı hazırlanıyor…");
        await Veritabani.HazirlaAsync();
    };
    return app.Run(shell =>
    {
        shell.AddPage<BugunPage>("Bugün", OndaIcons.Home, Keys.F2);
        shell.AddPage<SiparislerPage>("Siparişler", OndaIcons.Cart, Keys.F3);
    });
}
```

Kendi ana pencerenizle çalıştırmak için: `app.Run(() => new AnaForm())`.

| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Name` | — | Görünen ad; ayar ve günlük klasörü de bu addan üretilir (`%LOCALAPPDATA%\<ad>`). |
| `Settings` | ada göre | Ayar deposu. Taşınabilir kurulumda `OndaSettingsStore.ForFile(yol)` verin; `OndaSettingsStore.Default` da bu olur. |
| `Culture` | Windows ayarı | Bütün iş parçacıklarının kültürü. |
| `SingleInstance` | `false` | Program ikinci kez açılınca var olan pencere öne gelir (`Activated` olayı). Aynı ayar dosyasını kullanan kopyalar aynı program sayılır. |
| `RememberWindow`, `RememberTheme` | `true` | Pencerenin yeri ve kullanıcının seçtiği tema. Yalnız kullanıcının değiştirdiği tema değerleri saklanır; programın varsayılan rengini sonradan değiştirebilirsiniz. |
| `Startup` | — | Pencereden önceki iş. Arka planda çalışır; 0,3 saniyeyi geçerse açılış ekranı görünür. Hata verirse program açılmaz, `Run` 1 döner. |
| `Error` | — | Beklenmeyen hatada önce bu olay gelir; `Handled = true` pencereyi gizler. |
| `Report(ex)`, `Log(ex)` | — | Yakaladığınız hatayı pencereyle bildirir / yalnız günlüğe yazar. |
| `LogFile` | — | `hata.log`; 1 MB'ı geçince eskisi `hata.log.old` olur. |

- `Startup` arayüz iş parçacığında çalışmaz: içinde kontrollere dokunmayın, ilerlemeyi `Report` ile bildirin.
- Arka plan iş parçacığında (`new Thread`) yakalanmayan hata .NET'te programı her zaman sonlandırır; Onda onu günlüğe yazar ve söyler, ama durduramaz.

---

## OndaShell
Uygulama kabuğu: yan menü, sayfalar, geri/ileri geçmişi, kısayollar ve `Ctrl+K` komut paleti. `OndaForm`'dan türer; tek başına da, `OndaApp` ile de kullanılır.

![Uygulama kabuğu](images/appshell-acik-siparisler.png)

```csharp
var shell = new OndaShell { Text = "Sipariş Takip" };
shell.SideMenu.Subtitle = "Merkez şube";

shell.AddGroup("Günlük");
shell.AddPage<BugunPage>("Bugün", OndaIcons.Home, Keys.F2);
shell.AddPage<SiparislerPage>("Siparişler", OndaIcons.Cart, Keys.F3).Badge = "4";
shell.AddDetailPage<SiparisPage>("Sipariş");                      // menüde görünmez

shell.AddGroup("Yönetim");
shell.AddPage<KullanicilarPage>("Kullanıcılar", OndaIcons.Lock).Visible = oturum.Yonetici;
shell.AddPage("rapor", "Raporlar", OndaIcons.Document, () => servisler.GetRequiredService<RaporPage>());

shell.AddCommand("Yeni sipariş", () => shell.Navigate<SiparislerPage>()?.Yeni(), OndaIcons.Add, Keys.Control | Keys.N);
```

Sayfa `OndaPage` ya da herhangi bir kontrol olabilir. İlk açılışta oluşturulur, sonra bellekte kalır.

| Üye | Açıklama |
|---|---|
| `AddGroup`, `AddPage<T>`, `AddPage(anahtar, …, işlev)` | Menü başlığı ve sayfa. `AddPage` bir `OndaShellEntry` döndürür: `Badge`, `Text`, `Visible`, `InMenu`. |
| `AddDetailPage<T>` | Menüde görünmeyen ayrıntı sayfası; başlığında geri düğmesi çıkar, menüde geldiği sayfa seçili kalır. |
| `AddCommand` | Komut: kısayolu her yerde çalışır, palette görünür; `inMenu: true` ile menüye de eklenir. |
| `Navigate<T>(değer)`, `Navigate(anahtar, değer)` | Sayfayı açar. `Navigate<T>` sayfayı, açılamadıysa `null` döndürür. |
| `GoBack`, `GoForward`, `CanGoBack`, `CanGoForward` | Geçmiş; sayfa değeriyle birlikte hatırlanır. |
| `ReloadCurrentAsync` | Açık sayfayı yeniler (bir pencerede kayıt değiştikten sonra). |
| `Navigating`, `Navigated` | Geçişten önce (`Cancel`) ve sonra. |
| `SideMenu`, `Palette` | Alttaki bileşenler. `Palette.Provider` ile kayıt araması ekleyin. |

| Tuş | İşlev |
|---|---|
| `Alt+Sol`, `Alt+Sağ`, farenin yan tuşları | Geri, ileri |
| `F5` | Açık sayfayı yeniler |
| `Ctrl+K` | Komut paleti (`UsePalette = false` ile kapatılır) |

- `Visible = false` sayfayı menüden, paletten ve kısayollardan kaldırır, `Navigate` de açmaz. Bu yalnız arayüzü sadeleştirir; asıl yetki denetimi iş katmanınızda kalmalıdır.
- Kaydedilmemiş değişikliği olan sayfadan çıkarken ve pencere kapanırken sorulur (`OndaPage.HasUnsavedChanges`).

---

## OndaPage
Uygulama sayfası: başlık, sağ üstte düğmeler, içerik alanı ve veri yüklemenin bütün durumları.

![Yüklenirken iskelet](images/appshell-acik-yukleniyor.png)

```csharp
sealed class SiparislerPage : OndaPage
{
    readonly OndaGrid _liste = new() { Dock = DockStyle.Fill };

    public SiparislerPage()
    {
        var yeni = new OndaButton { Text = "Yeni sipariş", Icon = OndaIcons.Add, Width = 140 };
        yeni.Click += (_, _) => Yeni();
        AddHeaderActions(yeni);
        Content.Controls.Add(_liste);                              // kontroller Content'e eklenir
        _liste.RowActivated += (_, e) => Shell?.Navigate<SiparisPage>(((Siparis)e.Item).No);
    }

    protected override async Task LoadAsync(CancellationToken iptal)
    {
        var kayitlar = await Db.SiparislerAsync(iptal);
        if (kayitlar.Count == 0) { ShowEmpty("Henüz sipariş yok", "İlk siparişi ekleyin.", "Yeni sipariş", Yeni); return; }
        _liste.DataSource = kayitlar;
        Subtitle = $"{kayitlar.Count} sipariş";
    }
}
```

**Yükleme.** `LoadAsync` sayfa her gösterildiğinde, `F5`'te ve `ReloadAsync()` çağrılınca çalışır.
- İlk yüklemede iskelet, sonrakilerde üstte ince bir çubuk görünür. Kısa süren yüklemede ikisi de görünmez.
- İki yükleme aynı anda yürümez. Yükleme sürerken yenileme istenirse `iptal` tetiklenir, o yükleme bitince yöntem bir kez daha çalışır; eski sorgunun sonucu yeninin üstüne yazamaz.
- İlk yükleme hata verirse sayfada hata ve "Tekrar dene" görünür. Veri daha önce geldiyse ekranda kalır, hata bildirimle söylenir. `LoadFailed` olayı ikisinden önce gelir.
- `LoadAsync` içinden `ReloadAsync` çağırmak (ya da orada doldurulan bir süzgecin olayının çağırması) bir şey yapmaz; sonsuz döngü oluşmaz.

| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Title`, `Subtitle` | menüdeki ad, `""` | Başlık ve altındaki soluk yazı. |
| `Content` | — | Kontrollerin ekleneceği alan. |
| `AddHeaderActions(…)` | — | Sağ üstteki düğmeler. |
| `LayoutContent(alan)` | — | Kontrolleri elle yerleştirmek için geçersiz kılın; her boyutlanmada çağrılır. Dock kullanıyorsanız gerekmez. |
| `ContentMargin`, `ShowHeader` | `28`, `true` | Kenar boşluğu; başlıksız sayfa. |
| `ShowEmpty`, `ShowContent`, `State` | — | Boş durum ve sayfanın durumu (`Ready`, `Loading`, `Empty`, `Error`). |
| `RefreshOnShow` | `true` | Kapalıyken yalnız ilk gösterimde ve değer değişince yüklenir. |
| `Parameter`, `OnNavigatedTo(değer)` | — | `Navigate` ile gelen değer. |
| `HasUnsavedChanges`, `ConfirmLeave()` | `false` | Kaydedilmemiş değişiklik işareti; `ConfirmLeave` geçersiz kılınıp "kaydet / vazgeç" gibi kendi sorunuz sorulabilir. |

> Arama sonucu boşsa `ShowEmpty` değil, listenin `EmptyText` yazısını kullanın: boş görünüm arama kutusunu da kapatır.

---

## OndaForm
Kenarlıksız, Windows 11 görünümlü pencere: kendi başlık çubuğu, küçült/büyüt/kapat düğmeleri, kenardan boyutlandırma ve tema desteği vardır. Formlarınızı `Form` yerine `OndaForm`'dan türetin. Büyütülünce görev çubuğunu örtmez (çalışma alanına sığar).

Windows'un pencere alışkanlıkları çalışır: `Win+Sol` / `Win+Sağ` yarım ekrana yaslar, başlığı ekran kenarına sürüklemek ve başlığa çift tıklamak da öyle. Windows 11'de büyüt düğmesinin üstünde bekleyince yerleşim seçenekleri açılır. Başka programa geçince başlık yazısı ve düğmeler solar.

![Onda penceresi, koyu tema](images/cust-koyu.png)

### Hızlı başlangıç
```csharp
using Onda;

sealed class AnaForm : OndaForm
{
    public AnaForm()
    {
        Text = "Onda Ticaret – Cari yönetimi";
        TitleIcon = "";            // Segoe Fluent Icons glifi
        Size = new Size(1280, 800);
        MinimumSize = new Size(1000, 640);
        CloseOnEscape = false;
        AnimateOpen = true;              // gösterilmeden önce ayarlanmalı

        // Dock = Fill olan içerik başlık çubuğunun altına yerleşir
        Controls.Add(new OndaPanel { Dock = DockStyle.Fill });
    }
}

// Modal iletişim kutusu: sahip form hafifçe kararır
sealed class AyarForm : OndaForm
{
    public AyarForm() { Text = "Ayarlar"; DimOwner = true; AnimateOpen = true; CloseOnEscape = true; ShowMaximizeButton = false; Resizable = false; }
}

// using var dlg = new AyarForm(); dlg.ShowDialog(this);
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Başlık çubuğunda görünen metin. |
| `TitleIcon` | `string` | `""` | Başlığın solundaki ikon glifi (Segoe Fluent Icons). |
| `CaptionHeight` | `int` | `42` | Başlık çubuğu yüksekliği (mantıksal piksel, en az 28). |
| `ShowMinimizeButton` | `bool` | `true` | Küçült düğmesi. |
| `ShowMaximizeButton` | `bool` | `true` | Büyüt/geri al düğmesi (`Resizable` kapalıysa görünmez). |
| `Resizable` | `bool` | `true` | Kenardan boyutlandırma; kapalıysa büyüt düğmesi de gizlenir. |
| `CloseOnEscape` | `bool` | `false` | Esc tuşu pencereyi kapatır. |
| `DimOwner` | `bool` | `false` | `ShowDialog` ile açılırken sahip pencerenin üstüne perde çekilir, kapanınca kalkar. |
| `AnimateOpen` | `bool` | `false` | Açılırken %96 → %100 ölçek ve belirme animasyonu (150 ms). |
| `DisplayRectangle` | `Rectangle` | — | Başlık çubuğu ve kenar tutamakları hariç kullanılabilir alan; `Dock`/`Anchor` buna göre çalışır. |

### Olaylar
`OndaForm`, `Form`'un olaylarını (`Shown`, `FormClosing`, `Resize` vb.) olduğu gibi kullanır; ek bir olay tanımlamaz.

### Klavye
| Tuş | İşlev |
|---|---|
| `Win+Sol`, `Win+Sağ` | Pencereyi ekranın yarısına yaslar (`Resizable` açıksa). |
| `Win+Yukarı`, `Win+Aşağı` | Büyütür, geri alır, küçültür. |
| `Esc` | `CloseOnEscape` açıksa pencereyi kapatır. |
| `OndaButton.Shortcut` | Formdaki herhangi bir `OndaButton`'ın `Shortcut` tuşu, form etkinken o düğmeyi tıklatır (görünür ve etkinse). |

### İpuçları
- `DimOwner` yalnız modal gösterimde (`ShowDialog`) ve sahibi olan formlarda çalışır. `OndaMessageBox` için aynı davranış `OndaMessageBox.DimOwner` (varsayılan `true`) ile açılıp kapatılır.
- `AnimateOpen`'ı `Show`/`ShowDialog` çağrılmadan önce (kurucuda) ayarlayın; sonradan ayarlamak etki etmez. Hareket kapalıysa (`OndaTheme.Animations = false` ya da sistem hareket ayarı) animasyon atlanır.
- Form arka planı ve kenarlığı tema değişince kendiliğinden güncellenir. `BackColor`/`ForeColor`'ı elle atamayın.
- Başlık çubuğu `DisplayRectangle`'a dahil değildir; `Dock` ile yerleşen kontroller başlığın altına oturur. Mutlak `Location` verirseniz koordinatlar formun sol üst köşesinden sayılır, bu yüzden Y değerini `CaptionHeight`'tan büyük tutun. Karışıklık istemiyorsanız `Dock` ya da bir `OndaPanel` kullanın.

---

## OndaSideMenu ve OndaMenuItem
ERP yan menüsü: marka alanı, gruplu menü (başlıklar), sayaç rozetleri, kayarak daralma, alttaki kullanıcı kartı ve tek tıkla açık/koyu tema düğmesi. Soldaki ana gezinme için kullanılır; içerik panelini sağda `Dock = Fill` olarak yerleştirin.

![Yan menü ve sayfa gövdesi](images/look-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var menu = new OndaSideMenu
{
    Title = "Onda ERP",
    Subtitle = "Onda Ticaret A.Ş.",
    UserName = "Ayşe Kaya",
    UserRole = "Muhasebe müdürü",
};
var panel = new OndaPanel { Dock = DockStyle.Fill };

var cari = new OndaMenuItem("Cari hesaplar", "", "cari") { Badge = "12" };
menu.Items.Add(OndaMenuItem.Header("Satış"));
menu.Items.Add(cari);
menu.Items.Add(new OndaMenuItem("Faturalar", "", "fatura"));
menu.Items.Add(OndaMenuItem.Header("Stok"));
menu.Items.Add(new OndaMenuItem("Ürünler", "", "urun"));

Controls.Add(panel);
Controls.Add(menu);                       // Dock = Left kendiliğinden

menu.SelectedChanged += (_, _) => Goster(menu.SelectedItem?.Tag as string);
menu.SelectedItem = cari;                 // ilk sayfa
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `List<OndaMenuItem>` | boş | Menü satırları ve başlıklar. |
| `SelectedItem` | `OndaMenuItem?` | `null` | Seçili öğe; başlık seçilemez. Atamak `SelectedChanged` tetikler. |
| `Title` | `string` | `"Onda"` | Marka adı (ilk harfi logo kutusunda görünür). |
| `Subtitle` | `string` | `"ERP"` | Markanın altındaki soluk satır. |
| `UserName` | `string` | `""` | Doluysa altta kullanıcı kartı (baş harfler avatar olur). |
| `UserRole` | `string` | `""` | Kullanıcı adının altındaki satır. |
| `ShowThemeToggle` | `bool` | `true` | Altta açık/koyu tema düğmesi. |
| `Collapsed` | `bool` | `false` | Daraltılmış (yalnız ikon) görünüm; geçiş animasyonludur. |
| `ExpandedWidth` | `int` | `256` | Açık genişlik (mantıksal piksel). |
| `CollapsedWidth` | `int` | `72` | Daralmış genişlik. |

`OndaMenuItem` üyeleri:

| Üye | Tür | Açıklama |
|---|---|---|
| `Text` | `string` | Satır metni. |
| `Icon` | `string` | Segoe Fluent Icons glifi. |
| `Badge` | `string?` | Sağdaki sayaç rozeti; daraltılmış menüde kırmızı nokta olur. |
| `Tag` | `object?` | Sayfa anahtarı gibi serbest veri. |
| `IsHeader` | `bool` | Başlık satırı (seçilemez). |
| `OndaMenuItem.Header(text)` | statik | Başlık öğesi üretir. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SelectedChanged` | `SelectedItem` değişince (tıklama, klavye ya da kodla). |

### Klavye
| Tuş | İşlev |
|---|---|
| `↑` / `↓` | Önceki / sonraki öğe (başlıklar atlanır). |
| `Home` / `End` | İlk / son öğe. |

Marka alanına ya da sağdaki oka tıklamak menüyü daraltır/açar. Daraltılmış menüde bir öğenin üzerine gelince adı ipucu olarak sağda çıkar. Liste sığmazsa fare tekeriyle kayar.

### İpuçları
- `Items` düz bir `List<>`'tir; değişiklik bildirimi yoktur. Menü ekranda görünürken öğe ekler/silerseniz ardından `menu.Invalidate()` çağırın. Çoğu uygulamada öğeler kurucuda eklendiği için gerekmez.
- `Tag` içine sayfa anahtarı (`string`) koyup `SelectedChanged` içinde sayfa değiştirmek en yalın kalıptır. Sayfaları ilk açıldıklarında oluşturup önbelleğe alırsanız form hızlı açılır.
- Menü 780 piksel gibi kısa pencerelerde kayar; çok sayıda öğe için başlıklarla gruplayın.
- `UserName` ve `ShowThemeToggle` ikisi de boşsa alt bölüm hiç ayrılmaz.

---

## OndaPanel
Titremesiz, temaya uyan düz kapsayıcı. Sayfa zemini ve alanları gruplamak için kullanılır; standart `Panel`'in yerine geçer.

### Hızlı başlangıç
```csharp
using Onda;

var zemin = new OndaPanel { Dock = DockStyle.Fill };                    // arka plan rengi
var kutu  = new OndaPanel { UseSurface = true, Height = 120, Dock = DockStyle.Top };  // kart rengi

kutu.Controls.Add(new OndaLabel { Text = "Dönem özeti", Style = OndaLabelStyle.Title, Location = new Point(16, 16) });
zemin.Controls.Add(kutu);
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `UseSurface` | `bool` | `false` | `true`: kart rengi (`Surface`); `false`: sayfa zemin rengi (`Background`). |

Alt sınıflar için `Dpi(int)`, `Dpi(float)`, `DpiScale` ve `OnDpiScaleChanged()` yardımcıları `protected` olarak sunulur.

### İpuçları
- Renk tema değişince kendiliğinden güncellenir; `BackColor` atamayın.
- Kendi bileşeninizi `OndaPanel`'den türetirseniz boyutları `Dpi(...)` ile ölçekleyin.

---

## OndaCard
Başlıklı, yuvarlak köşeli kart. İçine kontrol bırakılabilir (tasarımcı destekli). `Hoverable` ile üzerine gelince yükselen, `Clickable` ile tıklanabilen bir karta dönüşür.

### Hızlı başlangıç
```csharp
using Onda;

var kart = new OndaCard
{
    Title = "Vadesi geçen faturalar",
    Icon = "",
    Size = new Size(360, 180),
    Hoverable = true,
    Clickable = true,
};
var tutar = new OndaLabel { Text = "₺ 184.250,00", Style = OndaLabelStyle.Header };
tutar.Location = new Point(kart.Padding.Left, kart.ContentTop);   // başlığın altından başla
kart.Controls.Add(tutar);
kart.Click += (_, _) => FaturaListesiniAc();
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Title` | `string` | `""` | Başlık; doluysa üstte 52 px'lik başlık bandı çizilir. |
| `Icon` | `string` | `""` | Başlığın solunda renkli kutu içinde ikon glifi. |
| `Hoverable` | `bool` | `false` | Üzerine gelince 2 px yükselir, gölge derinleşir, kenarlık vurgu rengine kayar. Yükselme yalnız `Dock = None` iken olur. |
| `Clickable` | `bool` | `false` | El imleci, basılı hali, `Tab` ile odak ve `Enter`/`Boşluk` ile `Click`. |
| `ContentTop` | `int` (salt okunur) | — | İçerik alanının başladığı Y (başlık varsa başlığın altı). |
| `Padding` | `Padding` | 16 | İç boşluk. |

### Olaylar
`Click`, `MouseEnter` gibi standart denetim olayları kullanılır. `Clickable` açıkken `Enter`/`Boşluk` bırakıldığında da `Click` tetiklenir.

### Klavye
| Tuş | İşlev |
|---|---|
| `Enter` / `Boşluk` | `Clickable` kartta `Click` tetikler. |

### İpuçları
- Başlıklı kartta `Dock` ile yerleştirilen çocuklar başlık bandının altında başlar; mutlak `Location` verirken `ContentTop` kullanın.
- `Hoverable` kartın çizimini 4 px içeri çeker (gölge payı); kartları buna göre aralıklayın. Koyu temada gölge yerine hafif aydınlanma kullanılır.
- Kartın içindeki kontrollere geçmek üzerine gelme durumunu bozmaz; imleç kartın içinde kaldıkça vurgu sürer.

---

## OndaLabel
Temaya uyan yazı. `Style` ile başlık, alt yazı, kod gibi biçimler seçilir.

### Hızlı başlangıç
```csharp
using Onda;

var baslik = new OndaLabel { Text = "Cari kart", Style = OndaLabelStyle.Header, Location = new Point(16, 16) };
var alt    = new OndaLabel { Text = "Ege Yapı Malzemeleri Ltd. Şti.", Style = OndaLabelStyle.Muted, Location = new Point(16, 52) };
var kod    = new OndaLabel { Text = "TR33 0006 1005 1978 6457 8413 26", Style = OndaLabelStyle.Code, Location = new Point(16, 80) };
Controls.AddRange(new Control[] { baslik, alt, kod });
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Style` | `OndaLabelStyle` | `Body` | `Body`, `Strong` (yarı kalın), `Muted` (soluk), `Caption` (küçük, soluk), `Title`, `Header` (büyük başlık), `Code` (sabit aralıklı). |
| `AutoSize` | `bool` | `true` | `Label`'dan gelir; sabit boyut için `false` yapıp `Size` verin. |

### İpuçları
- Yazı tipi ve renk tema değişince yeniden uygulanır; `Font`/`ForeColor` atamak bir sonraki tema değişiminde ezilir.
- Arka plan saydamdır, bu yüzden kartın ve panelin zemininde doğal görünür.
- Kısayol harfi (mnemonic) işleme kapalıdır (`UseMnemonic = false`); `&` karakteri olduğu gibi yazılır.

---

## OndaTabs
Sekmeli kap: üstte çizilen sekme şeridi (kayan vurgu çizgisi, rozet, kapatma düğmesi, taşınca kaydırma okları), altında seçili sayfa. Sekmeler sürükleyerek yeniden sıralanabilir. Cari kartı, ayarlar gibi çok bölmeli ekranlar için uygundur.

![Sekmeler ve araç çubuğu](images/tabs-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var sekmeler = new OndaTabs { Dock = DockStyle.Fill };

var genel   = new OndaTabPage("Genel")     { Icon = "" };
var hareket = new OndaTabPage("Hareketler") { Icon = "", Badge = "12" };
var notlar  = new OndaTabPage("Notlar")     { Icon = "", Closable = true };

genel.Controls.Add(new OndaTextBox { Label = "Unvan", Text = "Ege Yapı Malzemeleri Ltd. Şti.", Location = new Point(18, 18), Width = 360 });
sekmeler.TabPages.Add(genel);
sekmeler.TabPages.Add(hareket);
sekmeler.TabPages.Add(notlar);

sekmeler.TabClosing += (_, e) =>
{
    if (!OndaMessageBox.Ask(FindForm(), "Notlar sekmesi kapatılsın mı?", "Sekmeyi kapat")) e.Cancel = true;
};
sekmeler.TabsReordered += (_, e) => OndaToast.Info($"{e.Page.Text}: {e.OldIndex + 1} → {e.NewIndex + 1}");
Controls.Add(sekmeler);
```

### Önemli özellikler
`OndaTabs`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `TabPages` | `OndaTabPageCollection` | boş | Sayfalar; `Add`/`Remove` sayfayı kontrolün içine alır/çıkarır. |
| `SelectedIndex` | `int` | `-1` (ilk sayfa eklenince `0`) | Seçili sekmenin sırası. |
| `SelectedTab` | `OndaTabPage?` | — | Seçili sayfa; atanabilir. |
| `AllowTabReorder` | `bool` | `true` | Sekmeleri fareyle ya da klavyeyle yeniden sıralama. |
| `PageArea` | `Rectangle` | — | Şeridin altındaki sayfa alanı (salt okunur). |

`OndaTabPage` (`OndaPanel`'den türer, içine kontroller eklenir):

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Sekme başlığı (220 px'ten uzunsa `…` ile kısalır, tamamı ipucunda). |
| `Icon` | `string` | `""` | Başlıktaki glif. |
| `Badge` | `string` | `""` | Başlığın yanındaki rozet metni; boşsa yok. |
| `Closable` | `bool` | `false` | Sekmede kapatma (x) düğmesi. |

Yöntemler: `CloseTab(page)` (önce `TabClosing`, iptal edilmezse sekmeyi kaldırır ve sayfayı `Dispose` eder), `SelectNext(int dir)` (döngüyle +1/-1), `MoveTab(oldIndex, newIndex)`.

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SelectedIndexChanged` | Seçili sekme değişince. |
| `TabClosing` | Kapatmadan önce; `e.Cancel = true` kapatmayı engeller. |
| `TabClosed` | Sekme kapatıldıktan sonra. |
| `TabsReordered` | Sıra değişince (`OldIndex`, `NewIndex`, `Page`). |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | Sonraki / önceki sekme (döngüsel). |
| `←` / `→` | Şerit odaktayken önceki / sonraki sekme. |
| `Ctrl+Shift+←` / `Ctrl+Shift+→` | Seçili sekmeyi sola / sağa taşır (`AllowTabReorder` açıksa). |
| `Delete` | `Closable` sekmeyi kapatır. |
| `Esc` | Sürüklemeyi iptal eder. |

Orta fare tuşu `Closable` sekmeyi kapatır; sığmayan şeritte tekerlek ve oklar sekmeleri kaydırır.

### İpuçları
- Sayfaları `TabPages.Add` ile ekleyin; sayfanın `Dock`'unu siz vermeyin, boyutu şeridin altını dolduracak biçimde `OndaTabs` ayarlar.
- `CloseTab` sayfayı yok eder. Sekmeyi sonra yeniden göstermek istiyorsanız kapatmak yerine kendi mantığınızla gizleyin ya da yeni bir `OndaTabPage` oluşturun.
- `TabClosing` içinde kaydedilmemiş değişiklik uyarısı gösterip `e.Cancel = true` ile vazgeçilebilir.
- Her sayfa kendi içerik düzenini `Resize` olayında ayarlamalıdır; sayfa boyutu şerit ve pencere değişince güncellenir.

---

## OndaToolbar
ERP düğme şeridi: düz (ghost) düğmeler, ayırıcı, sağa yaslı boşluk ve açılır menülü düğme. Sığmayan öğeler sağdaki "…" menüsüne gider. Yükseklik sabittir (44 mantıksal piksel).

### Hızlı başlangıç
```csharp
using Onda;

var bar = new OndaToolbar { Dock = DockStyle.Top };

bar.AddAction(OndaAction.New,  (_, _) => YeniCari());
bar.AddAction(OndaAction.Save, (_, _) => Kaydet()).Hint = "Kaydet (Ctrl+S)";
bar.AddSeparator();

var yazdir = bar.AddAction(OndaAction.Print);                       // açılır menülü düğme
yazdir.DropDownItems.Add(new OndaToolbarButton("Cari ekstre", "", (_, _) => Ekstre()));
yazdir.DropDownItems.Add(new OndaToolbarButton("Bakiye özeti", "", (_, _) => Ozet()));
yazdir.DropDownItems.Add(new OndaToolbarSeparator());
yazdir.DropDownItems.Add(new OndaToolbarButton("Etiket yazdır", "", (_, _) => Etiket()));

bar.AddSpacer();                                                    // sonrakiler sağa yaslanır
bar.AddButton("Excel'e aktar", "", (_, _) => Aktar());
Controls.Add(bar);
```

### Önemli özellikler
`OndaToolbar`:

| Üye | Tür | Açıklama |
|---|---|---|
| `Items` | `OndaToolbarItemCollection` | Düğme, ayırıcı ve boşluk öğeleri. |
| `AddButton(text, icon, onClick)` | `OndaToolbarButton` | Metin/ikonlu düğme ekler. |
| `AddAction(OndaAction, onClick)` | `OndaToolbarButton` | Hazır eylem (Kaydet, Yeni, Sil, Yazdır, Excel…) ekler; metin, ikon ve renk `OndaActions`'tan gelir. |
| `AddSeparator()` | `OndaToolbarSeparator` | Dikey ayırıcı çizgi. |
| `AddSpacer()` | `OndaToolbarSpacer` | Kalan boşluğu doldurur; sonrasındakiler sağa yaslanır. |
| `PerformClick(button)` | `void` | Düğmeyi tıklamış gibi çalıştırır (menülü düğmede menüyü açar). |
| `CloseMenu()` | `void` | Açık menüyü kapatır. |
| `VisibleItemCount` / `OverflowCount` | `int` | Çubukta görünen / taşma menüsüne giden öğe sayısı. |

`OndaToolbarButton`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Düğme metni. |
| `Icon` | `string` | `""` | İkon glifi. |
| `Hint` | `string` | `""` | Üzerine gelince gösterilen ipucu. |
| `Enabled` | `bool` | `true` | Devre dışıysa tıklanmaz ve klavye odağı atlar. |
| `Action` | `OndaAction?` | `null` | Atamak metin ve ikonu hazır eylemden alır. |
| `DropDownItems` | `Collection<OndaToolbarItem>` | boş | Doluysa tıklayınca açılır menü gösterir (düğme ve ayırıcı eklenebilir; iç içe menü desteklenir). |
| `Tag` | `object?` | `null` | Serbest veri. |

`OndaAction` değerleri: `None, Save, New, Edit, Delete, Cancel, Close, Ok, Search, Refresh, Print, Export, Excel, Filter, Back, Next, Send, Upload, Download, Settings, Copy`.

### Olaylar
| Olay | Ne zaman |
|---|---|
| `OndaToolbar.ItemClicked` | Bir düğme ya da açılır menü öğesi çalışınca (`e.Item`). |
| `OndaToolbarButton.Click` | O düğme çalışınca (açılır menü öğeleri için de). |

### Klavye
| Tuş | İşlev |
|---|---|
| `←` / `→` | Düğmeler arasında gezinir. |
| `Home` / `End` | İlk / son düğme. |
| `Enter` / `Boşluk` | Düğmeyi çalıştırır; menülüyse menüyü açar. |
| `↓` / `F4` | Menülü düğmenin menüsünü açar. |

### İpuçları
- Çubuk dar kalınca taşan öğeler "…" menüsüne gider ve boşluk (`AddSpacer`) öğeleri atılır; en önemli işlemleri başa koyun.
- `OndaAction.Delete` ile eklenen menü öğesi menüde tehlikeli (kırmızı) çizilir.
- Çubuğun yüksekliği sabittir; `Height` atamak etkisizdir. Genişliği `Dock = Top` ile verin.
- Açılır menü düğmelerinde `Click` olayı yalnız alt öğeler seçilince tetiklenir, üst düğme tıklanınca menü açılır.

---

## OndaTreeView
Sanal çizimli ağaç: aç/kapa okları, onay kutuları (üç durumlu), Türkçe harf duyarsız arama ve vurgulama, ince kaydırma çubuğu, tam klavye desteği ve sürükle-bırak düzenleme. Hesap planı, klasör ve yetki ağacı için uygundur; binlerce düğümde de akıcıdır (yalnız görünen satırlar çizilir).

![Hesap planı ağacı ve sihirbaz](images/tree-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var agac = new OndaTreeView { Dock = DockStyle.Fill, CheckBoxes = true, AllowNodeDrag = true };

agac.BeginUpdate();
var kasa = agac.Nodes.Add("100 Kasa", "", badge: "₺ 84.250");
kasa.Children.Add("100.01 TL Kasası", "", badge: "₺ 61.400");
kasa.Children.Add("100.02 Döviz Kasası (USD)", "", badge: "₺ 22.850");
var banka = agac.Nodes.Add("102 Bankalar", "", badge: "₺ 1.920.600");
banka.Children.Add("102.01 Ziraat Bankası Vadesiz", "");
kasa.Expanded = true;
agac.EndUpdate();

arama.TextChanged += (_, _) => agac.FilterText = arama.Text.Trim();   // "isik" → "Işık" da bulunur
agac.NodeActivated += (_, e) => HesapAc(e.Node.Tag);
agac.NodeChecked   += (_, e) => Say($"{agac.CheckedNodes().Count(n => n.Children.Count == 0)} hesap işaretli");
agac.NodeDropped   += (_, e) => OndaToast.Success($"{e.Node.Text} taşındı.");
```

### Önemli özellikler
`OndaTreeView`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Nodes` | `OndaTreeNodeCollection` | boş | Kök düğümler. `Add(text, icon, tag, badge)` yeni düğüm üretir; `AddRange` toplu ekler. |
| `SelectedNode` | `OndaTreeNode?` | `null` | Seçili düğüm (atamak onu görünür alana kaydırır). |
| `CheckBoxes` | `bool` | `false` | Her satırın başında onay kutusu. |
| `RowHeight` | `int` | `32` | Satır yüksekliği (mantıksal, en az 20). |
| `Indent` | `int` | `20` | Düzey başına girinti (mantıksal, en az 8). |
| `FilterText` | `string` | `""` | Arama; eşleşen düğümler ve ataları görünür, eşleşen kısım vurgulanır. |
| `EmptyText` | `string` | "Eşleşen kayıt yok" | Arama sonuçsuzsa gösterilen metin. |
| `AllowNodeDrag` | `bool` | `false` | Düğümleri sürükleyip yeniden düzenleme. |
| `BeginUpdate()` / `EndUpdate()` | `void` | — | Toplu eklemede yeniden çizimi ertelemek için. |
| `ExpandAll()` / `CollapseAll()` | `void` | — | Hepsini aç / kapat. |
| `AllNodes()` | `IEnumerable<OndaTreeNode>` | — | Bütün düğümler (derinlik öncelikli). |
| `Find(predicate)` | `OndaTreeNode?` | — | Koşulu sağlayan ilk düğüm. |
| `CheckedNodes()` | `IEnumerable<OndaTreeNode>` | — | İşaretli düğümler (yaprak ve ebeveyn). |
| `EnsureVisible(node)` | `void` | — | Atalarını açıp düğümü kaydırarak gösterir. |

`OndaTreeNode`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text`, `Icon`, `Badge` | `string` | `""` | Metin, ikon glifi, sağda küçük rozet (bakiye, adet vb.). |
| `Tag` | `object?` | `null` | Serbest veri. |
| `Children` | `OndaTreeNodeCollection` | boş | Alt düğümler. |
| `Parent` | `OndaTreeNode?` | — | Ebeveyn (kökte `null`). |
| `Expanded` | `bool` | `false` | Alt düğümler açık mı. |
| `Checked` | `bool` | `false` | Ebeveyne atanınca bütün çocuklara yayılır; çocuklar değişince ebeveyn güncellenir. |
| `CheckState` | `OndaCheckState` | — | `Unchecked`, `Checked`, `Indeterminate` (üç durum). |
| `AllowDrag` / `AllowDrop` | `bool` | `true` | Düğüm sürüklenebilir mi / içine düğüm bırakılabilir mi. |
| `Depth` | `int` | — | Kökten kaç düzey aşağıda. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SelectedNodeChanged` | Seçili düğüm değişince. |
| `NodeActivated` | Çift tık ya da `Enter` (`e.Node`). |
| `NodeChecked` | Bir düğümün işareti değişince. |
| `NodeDragging` | Sürüklerken hedef/konum değişince; `e.Cancel = true` oraya bırakmayı yasaklar (`Node`, `Target`, `Position`: `Before`/`After`/`Inside`). |
| `NodeDropped` | Düğüm yeni yerine taşındıktan sonra (`OldParent`, `OldIndex`, `NewParent`, `NewIndex`). |

### Klavye
| Tuş | İşlev |
|---|---|
| `↑` / `↓` | Önceki / sonraki satır. |
| `→` | Kapalıysa açar, açıksa ilk çocuğa geçer. |
| `←` | Açıksa kapatır, değilse ebeveyne çıkar. |
| `Home` / `End` / `PageUp` / `PageDown` | Başa, sona, sayfa sayfa. |
| `Boşluk` | `CheckBoxes` açıkken işareti değiştirir. |
| `Enter` | `NodeActivated`. |
| `Ctrl+↑` / `Ctrl+↓` | `AllowNodeDrag` açıkken düğümü kardeşleri arasında taşır. |
| `Ctrl+←` | Bir üst düzeye çıkarır. |
| `Ctrl+→` | Önceki kardeşin içine alır. |
| `Esc` | Sürüklemeyi iptal eder. |

### İpuçları
- Çok düğüm eklerken `BeginUpdate()`/`EndUpdate()` arasında çalışın.
- Aktif aramada ağaç, eşleşenlerin atalarını kendiliğinden açık gösterir; arama kutusu temizlenince önceki aç/kapa durumu geri gelir.
- Kendi alt ağacına düğüm bırakılamaz; başka kısıtlar için `NodeDragging` içinde `Cancel` kullanın veya düğümde `AllowDrop = false` verin.
- Ebeveyn düğümün `Checked` değerini atamak o ana kadar işaretli çocukların hepsini ezer; yetki ağaçlarında önce yaprakları, sonra ebeveyni değerlendirin.

---

## OndaWizard
Adım adım sihirbaz: üstte numaralı adım göstergesi (tamamlanan onay işareti, aktif vurgulu, gelecek soluk), ortada adımın paneli, altta Geri / İleri / Bitir düğmeleri. "İleri"ye basılınca mevcut adım doğrulanır.

### Hızlı başlangıç
```csharp
using Onda;

var sihirbaz = new OndaWizard { ShowCancel = true, FinishText = "Kaydı oluştur", Dock = DockStyle.Fill };

var kimlik = new OndaWizardStep("Kimlik", "Carinin resmî bilgileri");
var unvan = new OndaTextBox { Label = "Ünvan", Required = true, Location = new Point(0, 4), Width = 400 };
var vkn   = new OndaTextBox { Label = "Vergi kimlik no", Kind = OndaInputKind.Vkn, Required = true, Location = new Point(0, 80), Width = 400 };
kimlik.Controls.AddRange(new Control[] { unvan, vkn });
kimlik.Validate = () => { bool a = unvan.ValidateInput(), b = vkn.ValidateInput(); return a && b; };

var ozet = new OndaWizardStep("Özet", "Bilgileri gözden geçirin");
sihirbaz.Steps.Add(kimlik);
sihirbaz.Steps.Add(new OndaWizardStep("İletişim", "Telefon, e-posta ve adres"));
sihirbaz.Steps.Add(ozet);

sihirbaz.StepChanged += (_, e) => { if (e.NewIndex == 2) OzetiDoldur(); };
sihirbaz.Finished  += (_, _) => { OndaToast.Success("Cari kaydı oluşturuldu."); sihirbaz.CurrentIndex = 0; };
sihirbaz.Cancelled += (_, _) => OndaToast.Warning("Kayıt iptal edildi.");
```

### Önemli özellikler
`OndaWizard`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Steps` | `OndaWizardStepCollection` | boş | Adımlar; eklenen adım sihirbazın içine alınır. |
| `CurrentIndex` | `int` | `0` | Etkin adım. Atamak **doğrulama yapmadan** atlar; ileri gitmek için `Next()`. |
| `CurrentStep` | `OndaWizardStep?` | — | Etkin adım. |
| `IsLast` | `bool` | — | Son adımda mı. |
| `FinishText` | `string` | "Bitir" | Son adımdaki düğmenin metni. |
| `ShowCancel` | `bool` | `false` | Sol altta İptal düğmesi. |
| `StepAnnouncementFormat` | `string` | "Adım {0} / {1}: {2}" | Ekran okuyucunun okuduğu adım metni. |
| `Next()` | `bool` | — | Etkin adımı doğrular, geçerse ilerler. |
| `Back()` | `bool` | — | Bir önceki adıma döner (doğrulama yok). |
| `Finish()` | `bool` | — | Yalnız son adımda: doğrular ve `Finished`'ı tetikler. |

`OndaWizardStep` (bir `OndaPanel`; içine kontrol eklenir):

| Üye | Tür | Açıklama |
|---|---|---|
| `Title` | `string` | Adım göstergesinde ve içerik başlığında görünen ad. |
| `Description` | `string` | Başlığın altındaki kısa açıklama. |
| `Validate` | `Func<bool>?` | `false` dönerse ilerlenmez; hata iletisini bu işlev kendisi gösterir. |
| `StepValidating` | olay (`CancelEventHandler`) | `e.Cancel = true` ilerlemeyi engeller. |
| `ValidateStep()` | `bool` | Doğrulamayı çalıştırır. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `StepChanged` | Adım değişince (`OldIndex`, `NewIndex`). |
| `Finished` | Son adımda Bitir'e basılıp doğrulama geçince. |
| `Cancelled` | İptal düğmesine basılınca (`ShowCancel` açıkken). |

### İpuçları
- Adımın içindeki kontrollerin yerleşimini adımın `Resize` olayında siz yaparsınız; adım paneli göstergenin ve düğmelerin arasındaki alanı otomatik doldurur.
- Tamamlanmış (geride kalan) adımların göstergesine tıklayarak o adıma dönülebilir; ileri adıma tıklanamaz.
- `Finished` sonrasında formu sıfırlayacaksanız alanları temizleyip `CurrentIndex = 0` verin.
- Doğrulama için `OndaTextBox.ValidateInput()` iki alanı da çalıştırsın diye sonuçları ayrı değişkenlerde toplayın (`&&` kısa devre yapıp ikinci alanın hatasını göstermez).

---

## OndaSplitContainer
Ayraç ve daraltma düğmesi olan iki bölmeli kap (sol|sağ ya da üst/alt). Ayraç fareyle, klavyeyle ya da kodla hareket eder; konumu otomatik kaydedilebilir.

### Hızlı başlangıç
```csharp
using Onda;

var bolme = new OndaSplitContainer
{
    Dock = DockStyle.Fill,
    Orientation = Orientation.Vertical,      // sol | sağ
    DefaultSplitterDistance = 280,
    Panel1MinSize = 200,
    Panel2MinSize = 360,
    FixedPanel = OndaFixedPanel.Panel1,      // pencere büyüyünce sol bölme sabit kalır
    AutoSaveKey = "cari-liste-bolme",        // konum ve daraltma durumu kaydedilir
};

bolme.Panel1.Controls.Add(new OndaTreeView { Dock = DockStyle.Fill });
bolme.Panel2.Controls.Add(new OndaGrid { Dock = DockStyle.Fill });
bolme.SplitterMoved += (_, _) => Debug.WriteLine(bolme.SplitterDistance);
Controls.Add(bolme);
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Panel1` / `Panel2` | `OndaPanel` | — | Sol (üst) ve sağ (alt) bölme; çocuk kontrolleri bunlara ekleyin. |
| `Orientation` | `Orientation` | `Vertical` | `Vertical`: sol\|sağ, `Horizontal`: üst/alt. |
| `SplitterDistance` | `int` | `200` | Ayraç konumu (mantıksal piksel). |
| `DefaultSplitterDistance` | `int?` | `null` | Başlangıç konumu ve çift tıkta dönülen konum; boşsa orta. |
| `Panel1MinSize` / `Panel2MinSize` | `int` | `120` | Bölmelerin en küçük boyutu (mantıksal). |
| `FixedPanel` | `OndaFixedPanel` | `None` | Pencere boyutu değişince sabit kalan bölme (`None`, `Panel1`, `Panel2`). |
| `Panel1Collapsed` / `Panel2Collapsed` | `bool` | `false` | Bölmeyi daraltır / açar (animasyonlu). |
| `ShowCollapseButton` | `bool` | `true` | Ayracın ortasındaki daraltma oku. |
| `AutoSaveKey` | `string?` | `null` | Doluysa konum ve daraltma durumu kaydedilip açılışta geri yüklenir. |
| `LayoutFilePath` | `string?` (statik) | `null` | Kayıt dosyası; boşsa `%LOCALAPPDATA%\Onda\layout.txt`. |
| `ResetSplitter()` | `void` | — | Ayracı varsayılan konuma (yoksa ortaya) döndürür. |
| `SplitterText`, `CollapseText`, `ExpandText` | `string` | `OndaStrings` | Ekran okuyucu adları. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SplitterMoved` | Ayraç sürüklenince, klavyeyle ya da kodla değişince. |
| `CollapsedChanged` | Bir bölme daraltılınca ya da açılınca. |

### Klavye
Ayraç odaktayken:

| Tuş | İşlev |
|---|---|
| `←` / `→` (dikeyde), `↑` / `↓` (yatayda) | Ayracı 10 px kaydırır (`Shift` ile 50 px). |
| `Home` / `End` | Ayracı en başa / en sona taşır (en küçük boyutlara kadar). |
| `Enter` | Bölmeyi daraltır / açar. |

Ayraca çift tıklamak konumu `DefaultSplitterDistance`'a (yoksa ortaya) döndürür.

### İpuçları
- Aynı pencerede birden çok bölücü varsa her birine farklı `AutoSaveKey` verin.
- Çok kullanıcılı/portatif kurulumlarda kayıt yerini `OndaSplitContainer.LayoutFilePath` ile değiştirebilirsiniz; bunu ilk bölücü oluşturulmadan önce yapın.
- Bölmelerde `Dock = Fill` kullanan çocuklar bölme daralınca da doğru ölçeklenir; daraltılmış bölme gizlenir (`Visible = false`).
- `SplitterDistance` mantıksal pikseldir; DPI'a göre ölçeklenir. Min boyutlar da aynı birimdedir.

---

## OndaAccordion
Açılır/kapanır bölümler: her bölüm bir kart; başlığa tıklayınca içerik yükseklik animasyonuyla açılır. Uzun formları gruplamak için kullanılır. Bölümler başlığından tutulup sürüklenerek yeniden sıralanabilir.

![Açılır bölümler ve zaman çizgisi](images/accordion-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var akordeon = new OndaAccordion { Dock = DockStyle.Fill, SingleExpand = false };

akordeon.Sections.Add(new OndaAccordionSection("Genel bilgiler", GenelForm(), expanded: true)
{
    Subtitle = "Unvan, vergi bilgileri ve kategori",
    Icon = "",
});
akordeon.Sections.Add(new OndaAccordionSection("Banka bilgileri", BankaForm())
{
    Subtitle = "Ödeme yapılacak hesaplar",
    Icon = "",
    Badge = "2 hesap",
    ContentHeight = 150,           // mantıksal piksel; verilmezse içerik eklendiği andaki yükseklik
});

akordeon.SectionExpandedChanged += (_, e) => Say($"{e.Section.Title}: {(e.Section.Expanded ? "açıldı" : "kapandı")}");
akordeon.SectionsReordered      += (_, e) => Say($"{e.Section.Title} {e.OldIndex + 1} → {e.NewIndex + 1}");
Controls.Add(akordeon);
```

### Önemli özellikler
`OndaAccordion`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Sections` | `OndaAccordionSectionCollection` | boş | Bölümler. |
| `SingleExpand` | `bool` | `false` | `true`: aynı anda tek bölüm açık kalır. |
| `AllowReorder` | `bool` | `true` | Bölümleri başlığından sürükleyerek (ya da `Ctrl+Shift+↑/↓` ile) sıralama. Sürüklerken bölümler katlanır, bırakınca eski durumuna döner. |
| `FocusedIndex` | `int` | — | Klavye odağındaki bölüm. |
| `Expand(i)` / `Collapse(i)` / `Toggle(i)` | `void` | — | Bölümü aç / kapat / ters çevir. |
| `ExpandAll()` / `CollapseAll()` | `void` | — | Hepsini aç (`SingleExpand` açıksa yalnız ilkini) / kapat. |
| `MoveSection(old, new)` | `bool` | — | Bölümü taşır; `SectionsReordered` tetiklenir. |
| `EmptyTitle`, `EmptyText` | `string` | `OndaStrings` | Bölüm yokken gösterilen boş durum metni. |
| `ExpandActionText`, `CollapseActionText`, `AccessibleListName` | `string` | `OndaStrings` | Ekran okuyucu metinleri. |

`OndaAccordionSection`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Title` | `string` | `""` | Başlık. |
| `Subtitle` | `string` | `""` | Başlığın altındaki silik açıklama. |
| `Icon` | `string` | `""` | Başlığın solundaki glif. |
| `Badge` | `string` | `""` | Başlığın sağındaki rozet metni. |
| `Content` | `Control?` | `null` | Açılınca görünen içerik. |
| `ContentHeight` | `int` | `0` | İçerik yüksekliği (mantıksal piksel); `0` ise `Content` atandığı andaki yükseklik. |
| `Expanded` | `bool` | `false` | Atamak animasyonla açar/kapatır; `SingleExpand` açıksa diğerleri kapanır. |
| `Tag` | `object?` | `null` | Serbest veri. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SectionExpandedChanged` | Bir bölüm açılınca ya da kapanınca. |
| `SectionsReordered` | Sıra değişince (sürükleme, klavye ya da `MoveSection`). |

### Klavye
| Tuş | İşlev |
|---|---|
| `↑` / `↓` | Önceki / sonraki başlık. |
| `Home` / `End` | İlk / son başlık. |
| `Boşluk` / `Enter` | Bölümü açar/kapatır. |
| `→` / `←` | Bölümü açar / kapatır. |
| `Ctrl+Shift+↑` / `Ctrl+Shift+↓` | Odaktaki bölümü yukarı / aşağı taşır. |
| `Esc` | Sürüklemeyi iptal eder. |

### İpuçları
- İçerik olarak verdiğiniz kontrolün genişliğini akordeon belirler; yüksekliği `ContentHeight` ya da kontrolün eklendiği andaki yüksekliğidir. İçeriği genişlik değişince yeniden düzenlemek için içerik panelinin `Resize` olayını kullanın.
- İçerik sığmazsa akordeonun kendisi dikey kayar; açılan bölüm görünür alana kaydırılır.
- Uzun formlarda `SingleExpand = true` kullanmak hem dikey alan kazandırır hem de kullanıcıyı tek konuya odaklar.

---

## OndaDrawer
Kayan yan panel (detay çekmecesi): sahip formun kenarından kayarak açılır, arkası kararır, dışarı tıklama ya da `Esc` kapatır. Başlık, alt başlık, kaydırılabilir `Content` ve altta sabit düğme şeridi vardır. İç kenarından sürüklenerek boyutlanır. `OndaDrawer` bir kontrol değil, `IDisposable` bir yardımcı sınıftır; sayfanızda alan olarak tutun, kapanırken `Dispose` edin.

![Müşteri detayı çekmecesi](images/drawer-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

readonly OndaDrawer _detay = new()
{
    Side = OndaDrawerSide.Right,
    Width = 520,
    ShowPinButton = true,        // başlıkta "sabitle" düğmesi
};
bool _kirli;                     // kaydedilmemiş değişiklik var mı

// Kurucuda bir kez bağlayın
void CekmeceyiKur()
{
    _detay.Closing += (_, e) =>
    {
        if (_kirli && !OndaMessageBox.Ask(FindForm(), "Kaydedilmemiş değişiklik var. Kapatılsın mı?"))
            e.Cancel = true;
    };
    _detay.Closed += (_, _) => { _detay.Content.Controls.Clear(); _detay.ClearButtons(); };
}

void MusteriAc(Musteri m)
{
    var form = FindForm();
    if (form == null) return;

    _detay.Title = m.Unvan;
    _detay.Subtitle = $"{m.Kod}  •  {m.Sehir}";
    _detay.Content.Controls.Clear();
    _detay.Content.Controls.Add(new MusteriDetayPanel(m) { Dock = DockStyle.Top });

    _detay.ClearButtons();
    _detay.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => _detay.Close());
    _detay.AddButton("Kaydet", OndaButtonKind.Primary, (_, _) => { Kaydet(m); _kirli = false; OndaToast.Success("Kaydedildi."); });

    if (!_detay.IsOpen) _detay.Show(form);
}
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Side` | `OndaDrawerSide` | `Right` | Açıldığı kenar: `Right`, `Left`, `Bottom`. Açıkken değiştirilemez. |
| `Title` / `Subtitle` | `string` | `""` | Başlık ve alt satır. |
| `Content` | `OndaPanel` | — | Kontrolleri buraya ekleyin; sığmazsa dikey kaydırılır. |
| `Width` | `int` | `480` | Sol/sağ çekmecede genişlik (mantıksal piksel). |
| `Height` | `int` | `360` | Alt çekmecede yükseklik. |
| `MinWidth` / `MaxWidth` | `int` | `320` / `960` | Genişlik sınırları. |
| `MinHeight` / `MaxHeight` | `int` | `160` / `720` | Yükseklik sınırları (alt çekmece). |
| `Resizable` | `bool` | `true` | İç kenardan sürükleyerek (ya da `Ctrl+ok`) boyutlandırma. |
| `CloseOnOutsideClick` | `bool` | `true` | Karartmaya tıklayınca kapanır. |
| `CloseOnEscape` | `bool` | `true` | `Esc` ile kapanır. |
| `ShowCloseButton` | `bool` | `true` | Başlıktaki kapat düğmesi. |
| `ShowPinButton` | `bool` | `false` | Başlıkta sabitle/çöz düğmesi. |
| `Pinned` | `bool` | `false` | `true`: karartmasız, formun içeriğini daraltarak yanında durur. |
| `IsOpen` | `bool` | — | Açık mı (kapanış animasyonu bitene kadar `true`). |
| `Show(Form owner)` | `void` | — | Çekmeceyi formun üstünde kayarak açar. |
| `Close()` | `void` | — | Önce `Closing`; iptal edilmezse kapatır. |
| `AddButton(text, kind, onClick)` | `OndaButton` | — | Alt şeride düğme ekler (soldan sağa, şerit sağa yaslı). |
| `ClearButtons()` | `void` | — | Alt şeritteki düğmeleri kaldırır. |
| `CloseText`, `PinText`, `UnpinText`, `ResizeText` | `string` | `OndaStrings` | Düğme ve tutamaç erişilebilirlik adları. |

`OndaButtonKind` değerleri: `Primary, Secondary, Outline, Ghost, Soft, Danger, Success, Warning` (`AddButton` için varsayılan `Secondary`).

### Olaylar
| Olay | Ne zaman |
|---|---|
| `Shown` | Panel görünür olunca. |
| `Closing` | Kapanmadan önce; `e.Cancel = true` açık tutar (kaydedilmemiş değişiklik uyarısı için). |
| `Closed` | Panel kapanıp kaldırıldıktan sonra. |
| `PinnedChanged` | Sabitleme kipi değişince. |
| `WidthChanged` / `HeightChanged` | Boyut kullanıcı ya da kodla değişince. |

### Klavye
| Tuş | İşlev |
|---|---|
| `Esc` | Çekmeceyi kapatır (`CloseOnEscape` açıksa). |
| `Tab` / `Shift+Tab` | Karartmalı kipte odak çekmecenin içinde döner. |
| `Ctrl+←` / `Ctrl+→` | Sol/sağ çekmecenin genişliğini değiştirir. |
| `Ctrl+↑` / `Ctrl+↓` | Alt çekmecenin yüksekliğini değiştirir. |

### İpuçları
- `Pinned` kipinde formun ana içeriği `Dock = Fill` olmalı; çekmece kenara yaslanıp kalan alanı daraltır.
- Açık çekmecede başka bir kayda geçerken `Show` çağırmayın; yalnız `Title` ve `Content`'i güncelleyin. `Show` zaten açık bir çekmecede etkisizdir.
- Karartmalı kipte arkadaki formun görüntüsü yakalanır; bu yüzden form çok büyükse (4K, çok sayıda kontrol) ilk açılış bir kare gecikebilir.
- Çekmeceyi sayfayla birlikte `Dispose` edin; form kapanırken açıksa kendisi kapanır, ama `Dispose` zamanlayıcıyı da serbest bırakır.

---

## OndaCommandPalette
`Ctrl+K` komut paleti: sahip formun üstünde açılan, yazdıkça süzen, klavyeyle kullanılan arama penceresi. Sayfalara git, eylem çalıştır, kayıt bul gibi işleri tek kutuda toplar. Arama Türkçe harf duyarsızdır (`isik` yazınca "Işık" bulunur).

![Komut paleti](images/palette-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

readonly OndaCommandPalette _palet = new();

void PaletiKur()
{
    _palet.Commands.Add(new OndaCommand("Cari hesaplar sayfasına git", () => SayfaAc("cari"), "Sayfalar", "")
    {
        Keywords = "müşteri alıcı",
        Hint = "Sayfa",
    });
    _palet.Commands.Add(new OndaCommand("Yeni fatura", () => YeniFatura(), "Eylemler", "")
    {
        Shortcut = Keys.Control | Keys.N,          // yalnız gösterim; tuşu bağlamaz
        Keywords = "satış belge oluştur",
    });
    _palet.Commands.Add(new OndaCommand("Koyu temaya geç", () => OndaTheme.Apply(OndaThemeMode.Dark), "Eylemler"));

    // yazdıkça kayıt ara
    _palet.Provider = metin => Musteriler
        .Where(m => OndaText.MatchesAll(OndaText.Words(metin), new[] { m.Unvan, m.Kod, m.Sehir }))
        .Take(8)
        .Select(m => new OndaCommand(m.Unvan, () => KartAc(m), "Kayıtlar", "") { Hint = $"{m.Kod} · {m.Sehir}" });

    _palet.Attach(this);                           // Ctrl+K; form tutamacı oluştuktan sonra çağırın
}

// Düğmeyle açmak için: _palet.Show(this);
```

### Önemli özellikler
`OndaCommandPalette`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Commands` | `List<OndaCommand>` | boş | Sabit komutlar. |
| `Provider` | `Func<string, IEnumerable<OndaCommand>>?` | `null` | Yazılan metne göre ek komut (kayıt) üretir. Hata verirse arama bozulmaz. |
| `MaxResults` | `int` | `50` | En fazla gösterilen sonuç. |
| `Recent` | `IReadOnlyList<OndaCommand>` | boş | Son kullanılanlar (en yenisi başta, en çok 5); boş aramada üstte görünür. |
| `IsOpen` | `bool` | — | Palet açık mı. |
| `Placeholder`, `EmptyText`, `RecentGroupText`, `FooterText` | `string` | `OndaStrings` | Görünen metinler. |
| `Attach(Form form, Keys hotkey = Ctrl+K)` | `void` | — | Kısayolu forma bağlar. |
| `Detach()` | `void` | — | Kısayol bağlantısını kaldırır. |
| `Show(IWin32Window owner)` | `void` | — | Paleti elle açar. |
| `Close()` | `void` | — | Paleti kapatır. |
| `Search(commands, text, recent, maxResults, recentGroupText)` | statik | — | Süzme/sıralama mantığı (kendi arayüzünüzde kullanabilirsiniz). |

`OndaCommand`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Satırda görünen ad. |
| `Group` | `string` | `""` | Grup başlığı ("Sayfalar", "Eylemler", "Kayıtlar"…). Grup sırası komutların ilk görünüş sırasıdır. |
| `Icon` | `string` | `""` | İkon glifi. |
| `Hint` | `string` | `""` | Sağda soluk açıklama. |
| `Shortcut` | `Keys` | `None` | Sağda gösterilen kısayol (yalnız görüntü). |
| `Keywords` | `string` | `""` | Aramada eşleşen ek sözcükler (boşlukla ayrılmış). |
| `Execute` | `Action?` | `null` | Seçilince çalışan iş. |
| `Tag` | `object?` | `null` | Serbest veri. |

Kurucu: `new OndaCommand(text, execute, group, icon)`.

### Olaylar
| Olay | Ne zaman |
|---|---|
| `Executed` | Bir komut seçilip çalıştırılınca (`e.Command`); `Execute` bundan sonra çağrılır. |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+K` | Paleti açar (`Attach` ile bağlandıysa, form etkinken). |
| `↑` / `↓` | Sonuçlarda gezinir. |
| `PageUp` / `PageDown` | 6 satır atlar. |
| `Enter` | Seçili komutu çalıştırır. |
| `Esc` | Paleti kapatır. |

### İpuçları
- Aramada yazdığınız bütün sözcükler `Text`, `Group` ya da `Keywords` içinde geçmelidir; `Text` başında eşleşenler grubunun başına çıkar. Eş anlamlıları `Keywords`'e yazarak bulunurluğu artırın.
- `Attach`'ı form tutamacı oluştuktan sonra (örneğin `OnShown` ya da sayfa ilk gösterilirken) çağırın.
- `Shortcut` yalnız gösterir; gerçek tuşu kendiniz bağlamalısınız (ör. `OndaButton.Shortcut` ya da `ProcessCmdKey`).
- `Provider` her tuşta çalışır; büyük veri kaynaklarında sonuçları sınırlayın (`Take`) ve ağır sorguları önbellekleyin.

---

## OndaContextMenu
Web uygulamalarındaki gibi sağ tık / düğme menüsü: ikon, kısayol metni, başlık, onay işareti, alt menü, tehlikeli öğe, açılış animasyonu ve tam klavye kullanımı. Menü bir kontrol değildir; kod ile oluşturulup bir kontrole bağlanır ya da elle gösterilir.

![Bağlam menüsü ve ipuçları](images/menus-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

// Sağ tık (ve Menü tuşu / Shift+F10) ile her seferinde yeni menü üretilir
OndaContextMenu.Attach(dosyaKarti, () =>
{
    var m = new OndaContextMenu();
    m.AddHeader("Dosya");
    m.Add("Aç", "", () => Ac(), "Enter");
    m.AddKeyed("Yeniden adlandır", "", () => Adlandir(), Keys.F2);
    m.AddKeyed("Kopyala", "", () => Kopyala(), Keys.Control | Keys.C);

    var tasi = m.AddSubMenu("Taşı", "");
    tasi.SubItems.Add(new OndaContextMenuItem("Arşiv", "", () => Tasi("Arşiv")));
    tasi.SubItems.Add(new OndaContextMenuItem("Muhasebe", "", () => Tasi("Muhasebe")));

    m.AddSeparator();
    var fav = m.Add("Sık kullanılanlara ekle", "", () => FavoriDegistir());
    fav.Checked = favorideMi;
    m.Add("Sürüm geçmişi", "", null).Enabled = false;
    m.AddSeparator();
    m.AddKeyed("Sil", "", () => Sil(), Keys.Delete).Danger = true;
    return m;
});

// Elle göstermek için:
// menu.Show(kontrol, new Point(20, 20));      // kontrolün istemci koordinatı
// menu.ShowBelow(kontrol, dugme.Bounds);      // bir düğmenin altına
```

### Önemli özellikler
`OndaContextMenu`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `Collection<OndaContextMenuItem>` | boş | Menü öğeleri. |
| `Animated` | `bool` | `true` | Açılış animasyonu (belirme + 4 px kayma). |
| `IsOpen` | `bool` | — | Menü açık mı. |
| `Add(text, icon, onClick, shortcut)` | `OndaContextMenuItem` | — | Öğe ekler; `shortcut` yalnız metindir. |
| `AddKeyed(text, icon, onClick, Keys)` | `OndaContextMenuItem` | — | Kısayol metnini `Keys` değerinden üretir. |
| `AddSubMenu(text, icon)` | `OndaContextMenuItem` | — | Alt menülü öğe; alt öğeleri `SubItems`'a ekleyin. |
| `AddSeparator()` / `AddHeader(text)` | `OndaContextMenuItem` | — | Ayırıcı çizgi / soluk küçük başlık. |
| `Show(Control owner, Point clientPoint)` | `void` | — | Kontrolün istemci koordinatındaki noktada açar. |
| `Show(Point screenPoint)` | `void` | — | Ekran koordinatında açar. |
| `ShowBelow(Control owner, Rectangle anchor)` | `void` | — | Kontrol içindeki bir dikdörtgenin altında açar. |
| `Close()` | `void` | — | Menüyü ve alt menüleri kapatır. |
| `Attach(Control, Func<OndaContextMenu>)` | statik | — | Sağ tık ve Menü tuşu / `Shift+F10` ile açılışı bağlar. |
| `Detach(Control)` | statik | — | Bağlantıyı kaldırır. |

`OndaContextMenuItem`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Öğe metni. |
| `Icon` | `string` | `""` | İkon glifi. |
| `Shortcut` | `string` | `""` | Sağda gösterilen kısayol metni (örn. "Ctrl+C"). |
| `Enabled` | `bool` | `true` | Devre dışı öğe seçilemez. |
| `Checked` | `bool` | `false` | Solda onay işareti. |
| `CheckOnClick` | `bool` | `false` | Tıklanınca `Checked` değerini tersler. |
| `Danger` | `bool` | `false` | Tehlikeli işlem; hata renginde çizilir. |
| `SubItems` | `Collection<OndaContextMenuItem>` | boş | Doluysa alt menü açar. |
| `Tag` | `object?` | `null` | Serbest veri. |
| `OndaContextMenuItem.Separator()` / `Header(text)` | statik | — | Ayırıcı / başlık öğesi üretir. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `OndaContextMenu.Opened` / `Closed` | Menü açılınca / kapanınca. |
| `OndaContextMenu.ItemClicked` | Bir öğe çalıştırılınca (menü kapandıktan sonra). |
| `OndaContextMenuItem.Click` | O öğe çalıştırılınca. |

### Klavye
| Tuş | İşlev |
|---|---|
| `↑` / `↓` | Öğeler arasında gezinir. |
| `Home` / `End` | İlk / son öğe. |
| `→` | Alt menüyü açar. |
| `←` | Alt menüden bir üst düzeye döner. |
| `Enter` / `Boşluk` | Öğeyi çalıştırır (alt menülüyse açar). |
| `Esc` | Alt menüyü, sonra menüyü kapatır. |
| Harf / rakam | O harfle başlayan öğeye atlar. |
| `Tab` | Menüyü kapatır. |
| `Menü` tuşu / `Shift+F10` | `Attach` ile bağlı kontrolde menüyü kontrolün ortasında açar. |

### İpuçları
- `Attach`'a menü nesnesi değil üretici işlev (`Func<OndaContextMenu>`) verirsiniz; bu sayede seçili kayda göre her seferinde güncel durumu (örneğin `Checked`) yansıtabilirsiniz.
- Menü dışına tıklayınca, sahip pencere hareket edince, yeniden boyutlanınca ya da etkinliğini kaybedince kapanır.
- Yalnız ayırıcı ve başlıktan oluşan (seçilebilir öğesi olmayan) menü açılmaz.
- Araç çubuğundaki açılır düğmeler ve "…" taşma menüsü de bu bileşeni kullanır; aynı görünüm ve klavye kullanımı geçerlidir.

---

## OndaTooltip
Modern ipucu: koyu yuvarlak balon, küçük ok, yaklaşık 500 ms bekleme sonrası belirme; isteğe bağlı başlık, açıklama ve kısayol rozeti. Aynı anda tek ipucu görünür; standart `ToolTip` kullanılmaz. Statik bir sınıftır.

### Hızlı başlangıç
```csharp
using Onda;

// Kontrole bağlı ipucu: başlık + açıklama + kısayol
OndaTooltip.Set(kaydetDugmesi, "Değişiklikleri kaydeder.", "Kaydet", "Ctrl+S");
OndaTooltip.Set(silDugmesi, "Seçili dosyayı çöp kutusuna taşır.", "Sil", "Del");
OndaTooltip.Set(paylasDugmesi, "Bağlantıyı e-postayla gönderir.");        // yalnız metin

// Kaldırmak için:
OndaTooltip.Remove(paylasDugmesi);

// Kendi çizdiğiniz bir kontrolde alan bazlı ipucu (MouseMove içinde):
protected override void OnMouseMove(MouseEventArgs e)
{
    base.OnMouseMove(e);
    var hucre = HucreAt(e.Location);
    if (hucre != null) OndaTooltip.Show(this, hucre.Bounds, hucre.TamMetin);
    else OndaTooltip.Hide();
}
```

### Önemli özellikler
| Üye | Açıklama |
|---|---|
| `Set(control, text, title = null, shortcut = null)` | Kontrolün üzerine gelinince ipucu gösterir. Boş metin ipucunu kaldırır; aynı kontrole tekrar çağırmak metni günceller. |
| `Remove(control)` | `Set` ile verilen ipucunu kaldırır (kontrol `Dispose` edilince kendiliğinden kalkar). |
| `Show(owner, area, text, title = null, delayMs = 500, shortcut = null, placement = Auto)` | Kontrol içindeki bir alan için ipucu ister; aynı alan için tekrar çağrı bekleme süresini sıfırlamaz. |
| `Hide()` | İpucunu gizler ve bekleyen isteği iptal eder. |
| `OndaTooltipPlacement` | `Auto` (altta, sığmazsa üstte) ya da `Right` (alanın sağında). |

### İpuçları
- İpucu fareyle kontrolün üzerine gelindikten ~500 ms sonra çıkar; yakın zamanda başka bir ipucu görünmüşse bekleme 100 ms'ye iner (peş peşe gezerken akıcı olur).
- Balon en çok 280 px genişliktedir, uzun metin alt satıra sarılır. Kısa ve eylem odaklı yazın.
- Form etkin değilken ya da fare alanın dışına çıktıysa ipucu gösterilmez; tıklamak ipucunu gizler.
- `OndaTabs`, `OndaToolbar` (`Hint`), `OndaSideMenu` (daralmış hâl) gibi bileşenler ipucunu kendileri yönetir; ayrıca bir şey yapmanız gerekmez.

---

## OndaTour

Uygulama içi ürün turu: yeni kullanıcıya ekranı adım adım tanıtır. Sahip formun üstünde karartma açar, her adımda bir kontrolü yuvarlak bir "delik"le vurgular ve yanında oklu bir balon gösterir. Adım değişince delik ve balon kayar. `Component` olduğundan formda alan olarak tutulur.

![Çalışan tur](images/tour-acik-run.png)

### Hızlı başlangıç
```csharp
using Onda;

readonly OndaTour _tur = new();

void TuruKur()
{
    _tur.Steps.Add(new OndaTourStep(null, "Müşteriler ekranına hoş geldiniz",
        "Bu kısa tur listeyi bulmanın ve dışa aktarmanın yollarını gösterir."));   // hedef yok: balon ortada
    _tur.Steps.Add(new OndaTourStep(_arama, "Arama",
        "Ünvan, şehir ya da kodun bir parçasını yazın.", OndaTourPlacement.Bottom));
    _tur.Steps.Add(new OndaTourStep(_tablo, "Müşteri listesi",
        "Satıra çift tıklayarak kartı açın.", OndaTourPlacement.Top) { Padding = 4 });
    _tur.Steps.Add(new OndaTourStep(_disaAktar, "Dışa aktarma", "Görünen listeyi tek tıkla dışa aktarın."));

    _tur.Finished += (_, e) =>
    {
        if (e.Completed) OndaToast.Success("Tur tamamlandı.");
    };
}

// yalnız ilk açılışta göster
protected override void OnShown(EventArgs e)
{
    base.OnShown(e);
    _tur.ShowOnce(this, "musteriler-turu");
}

// "Yardım > Turu yeniden başlat" düğmesi
void TuruTekrarla() => _tur.Start(this);
```

### Önemli özellikler
`OndaTour`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Steps` | `List<OndaTourStep>` | boş | Adımlar. Tur çalışırken değiştirmeyin. |
| `ShowProgress` | `bool` | `true` | Balonda nokta göstergesi ve "2 / 5" metni. |
| `AllowSkip` | `bool` | `true` | "Turu atla" bağlantısı (son adımda gösterilmez). |
| `CloseOnOverlayClick` | `bool` | `false` | Karartmaya (delik ve balon dışına) tıklayınca tur kapanır. |
| `AllowTargetInteraction` | `bool` | `false` | Delik tıklamayı vurgulanan kontrole geçirir (ör. kullanıcıya düğmeye basmasını söylemek için). |
| `DimOpacity` | `float` | `0.55` | Karartmanın koyuluğu (0 – 0,95). |
| `NextText`, `BackText`, `FinishText`, `SkipText` | `string?` | `null` | Düğme metinleri; boşsa `OndaStrings` ("İleri", "Geri", "Bitir", "Turu atla"). |
| `IsRunning` | `bool` | — | Tur gösteriliyor mu. |
| `CurrentIndex` | `int` | — | Gösterilen adımın sırası; çalışmıyorsa `-1`. |
| `Start(Form owner)` | metot | | Turu ilk adımdan başlatır. Çalışıyorsa önce kapatılır; adım yoksa bir şey yapmaz. |
| `Next()`, `Back()`, `GoTo(int)`, `Stop()` | metot | | Sonraki, önceki, verilen adım, kapat. Son adımda `Next()` turu "tamamlandı" diye bitirir. |
| `ShowOnce(Form owner, string key)` | `bool` | | Anahtar için tur daha önce bitmediyse başlatır ve `true` döner. |
| `WasShown(string key)` | statik `bool` | | Anahtar için tur daha önce tamamlandı ya da atlandı mı. |
| `Reset(string key)` | statik | | Anahtarın kaydını siler; `ShowOnce` turu yeniden gösterir. |

`OndaTourStep`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Target` | `Control?` | `null` | Vurgulanacak kontrol. `null` ya da görünmezse balon formun ortasında, deliksiz karartmayla gösterilir. |
| `Title`, `Text` | `string` | `""` | Balonun başlığı ve açıklaması. |
| `Placement` | `OndaTourPlacement` | `Auto` | `Auto`, `Top`, `Bottom`, `Left`, `Right`. Sığmazsa karşı yön, o da sığmazsa en uygun yön seçilir. |
| `Padding` | `int` | `6` | Hedefin çevresindeki vurgu boşluğu (mantıksal piksel). |
| `Icon` | `string` | `""` | Başlığın yanındaki Segoe Fluent Icons karakteri; boşsa simge yok. |
| `BeforeShow` | `Action?` | `null` | Adım gösterilmeden hemen önce çalışır (ör. ilgili sekmeyi açmak). Hedef bundan sonra ölçülür. |
| `Tag` | `object?` | `null` | Serbest nesne. |

Kurucu: `new OndaTourStep(target, title, text = "", placement = Auto)`.

### Olaylar
| Olay | Ne zaman |
|---|---|
| `StepChanged` | Adım değişince, ilk adım dahil. `e.Index`, `e.PreviousIndex` (ilkinde `-1`), `e.Step`. |
| `Finished` | Tur bitince. `e.Completed` (son adımda "Bitir"e basıldı), `e.Skipped` (atlandı ya da kapatıldı), `e.OwnerClosed` (sahip form kapandı), `e.LastIndex`. |

### Klavye
| Tuş | İşlev |
|---|---|
| `→` / `Enter` | Sonraki adım (son adımda turu bitirir). |
| `←` | Önceki adım. |
| `Esc` | Turu kapatır. |

`Ctrl` ya da `Alt` basılıyken tuşlar turu etkilemez. `AllowTargetInteraction` açıkken kullanıcı bir metin kutusuna yazıyorsa ok ve `Enter` tuşları kutuya kalır.

### İpuçları
- `ShowOnce` tur kullanıcı kararıyla biterse (bitir, atla, kapat) anahtarı `%LOCALAPPDATA%\Onda\tours.txt` dosyasına yazar. Sahip form turun ortasında kapanırsa anahtar yazılmaz, tur bir sonraki açılışta yine görünür.
- Hedef kontrol görünür ve yerleşmiş olmalıdır. Başka bir sekmedeki kontrolü vurgulayacaksanız o sekmeyi `BeforeShow` içinde açın.
- Anahtarı turun sürümüne göre adlandırın (`musteriler-turu-v2`); yeni özellik eklenince kullanıcılar turu yeniden görür.
- Tur `Component` olduğu için form kapanırken `Dispose` edin; çalışan tur kapatılır.

---

## OndaNotificationBell ve OndaNotificationCenter

Bildirim merkezi iki parçadan oluşur: `OndaNotificationCenter` bildirim verisini ve olaylarını tutar, `OndaNotificationBell` üst çubukta duran zil düğmesidir. Zil okunmamış sayısını rozetle gösterir, yeni bildirim gelince sallanır ve tıklanınca bildirim panelini açar. Panelde Tümü/Okunmamış sekmeleri, Bugün/Dün/Bu hafta/Daha önce grupları, satır üstü "okundu" ve "kaldır" düğmeleri bulunur. Kısa ömürlü ekran bildirimleri için [`OndaToast`](geri-bildirim.md#ondatoast) kullanılır; bu bileşen kalıcı bildirim listesidir.

![Bildirim paneli](images/notify-acik-open.png)

### Hızlı başlangıç
```csharp
using Onda;

readonly OndaNotificationCenter _merkez = new() { MaxItems = 60, ShowToastOnAdd = true };
readonly OndaNotificationBell _zil = new();

void BildirimleriKur()
{
    _zil.Center = _merkez;                       // zili merkeze bağlayın
    ustCubuk.Controls.Add(_zil);

    _merkez.Add(new OndaNotification("Yeni sipariş: SS-2026-001224",
        "Anadolu Metal Sanayi 48 kalem sipariş verdi.", OndaMessageKind.Info)
    {
        Sender = "Ayşe Kaya",
        ActionText = "Siparişi aç",
    });
    _merkez.Add(new OndaNotification("Ödeme gecikti",
        "FTR-2026-004102 faturasının vadesi 6 gün geçti.", OndaMessageKind.Error, DateTime.Now.AddHours(-3)));

    _merkez.ItemClick += (_, e) => KayitAc(e.Notification.Tag);
    _merkez.ActionClick += (_, e) => SiparisiAc(e.Notification.Tag);
}
```

### Önemli özellikler
`OndaNotificationCenter`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `OndaNotificationCollection` | boş | Bildirimler (panel zamana göre sıralar). |
| `MaxItems` | `int` | `100` | Listede tutulacak en çok bildirim (1 – 10.000). Aşılınca zamanı en eski olanlar atılır. |
| `ShowToastOnAdd` | `bool` | `false` | Yeni bildirim ayrıca köşede toast olarak da gösterilir. |
| `Now` | `DateTime` | sistem saati | Gruplama ve göreli zaman için "şimdi"; demo ve test için sabitlenebilir. |
| `UnreadCount` | `int` | — | Okunmamış sayısı. |
| `Add(n)`, `Remove(n)`, `Clear()` | metot | | Ekler, kaldırır (`bool` döner), hepsini siler. |
| `MarkRead(n, read = true)`, `MarkAllRead()` | metot | | Okundu ya da okunmadı yapar; `MarkAllRead` tek `Changed` olayı üretir. |

`OndaNotification`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Title` | `string` | `""` | Kalın başlık satırı. |
| `Text` | `string` | `""` | Ayrıntı; panelde en çok 2 satır. |
| `Kind` | `OndaMessageKind` | `Info` | Tür: ikon rengini ve varsayılan ikonu belirler. |
| `Time` | `DateTime` | oluşturma anı | Gruplama ve göreli zaman buradan gelir. |
| `IsRead` | `bool` | `false` | Okunmamış bildirim kalın başlık, nokta ve zil rozetiyle öne çıkar. |
| `Sender` | `string` | `""` | Doluysa satırda küçük avatar ve ad görünür. |
| `Icon` | `string` | `""` | Segoe Fluent ikon glifi; boşsa türe göre. |
| `ActionText` | `string` | `""` | Doluysa satırın altında bu metinle bir eylem düğmesi çıkar (ör. "Onayla"). |
| `Id` | `string` | yeni Guid | Bildirim kimliği. |
| `Tag` | `object?` | `null` | Uygulamanın ilişkilendirdiği nesne. |

Kurucu: `new OndaNotification(title, text = "", kind = Info, time = null)`.

`OndaNotificationBell`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Center` | `OndaNotificationCenter?` | `null` | Bağlı merkez; rozet ve panel buradan beslenir. Birden çok zil aynı merkeze bağlanabilir. |
| `PanelSize` | `Size` | `380, 480` | Panel boyutu (mantıksal piksel; ekrana sığmazsa küçülür). |
| `CloseOnItemClick` | `bool` | `true` | Bildirime tıklayınca panel kapanır. Eylem düğmesi paneli kapatmaz. |
| `IsOpen` | `bool` | — | Panel açık mı. |
| `BadgeText` | `string` | — | Rozet metni: 0 boş, 1–9 sayı, 10 ve üstü `9+`. |
| `ShowPanel()`, `HidePanel()`, `TogglePanel()` | metot | | Paneli açar, kapatır, değiştirir. Merkez bağlı değilse açmaz. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `OndaNotificationCenter.Added` | Yeni bildirim eklenince (zil bu olayla sallanır). |
| `OndaNotificationCenter.Changed` | Liste ya da bir bildirimin içeriği/okundu durumu değişince. |
| `OndaNotificationCenter.ItemClick` | Kullanıcı bir bildirime tıklayınca ya da `Enter`'a basınca; bildirim okundu olarak işaretlenmiştir. |
| `OndaNotificationCenter.ActionClick` | Kullanıcı eylem düğmesine basınca; bildirim okundu işaretlenmiştir. |
| `OndaNotificationBell.PanelOpened`, `PanelClosed` | Panel açılınca ve kapanınca. |

### Klavye
Zil odaktayken:

| Tuş | İşlev |
|---|---|
| `Enter` / `Boşluk` / `↓` | Paneli açar ve ilk bildirimi seçer. |
| `Esc` | Paneli kapatır. |

Panel açıkken:

| Tuş | İşlev |
|---|---|
| `↑` / `↓`, `PageUp` / `PageDown`, `Home` / `End` | Bildirimler arasında gezinir. |
| `→` / `←` | "Okunmamış" ve "Tümü" sekmeleri arasında geçer. |
| `Enter` | Seçili bildirimi tıklar (`ItemClick`). |
| `Boşluk` | Seçiliyi okundu/okunmadı yapar. |
| `Delete` | Seçiliyi kaldırır. |
| `Esc` | Paneli kapatır. |

### İpuçları
- Bildirimleri uygulamanın ortak bir `OndaNotificationCenter` nesnesinde tutun; ayrı sayfalardaki zilleri aynı merkeze bağlamak yeterlidir.
- `ItemClick` içinde `Tag`'e koyduğunuz kayıt nesnesiyle ilgili ekrana gidin; bildirim zaten okundu sayılmıştır.
- Çok sık bildirim üreten kaynaklarda `MaxItems` ile listeyi sınırlayın; `ShowToastOnAdd` her bildirimde ekranı kalabalıklaştırabilir.
- Panel metinleri (`NotifTitle`, `NotifMarkAllRead`, `NotifEmptyTitle` vb.) `OndaStrings` içindedir. Ekran okuyucuda zil, okunmamış sayısıyla birlikte okunur.

---

## OndaTrail

İşi bölünen kullanıcıyı son değiştirdiği yere geri götürür: doğru pencere, doğru kayıt, doğru alan. Telefon gelince başka bir müşterinin kartına bakan, sonra "nerede kalmıştım" diye arayan kullanıcı için.

![OndaTrail](images/trail-acik.png)

### Hızlı başlangıç

```csharp
// Program açılırken bir kez
OndaTrail.Enable();

// Kayıt türlerini tanıtın: ad, değişmeyen anahtar, listede görünen ad, kaydı açan işlev
OndaTrail.Register("Ürün", (Urun u) => u.Kod, title: u => u.Ad, open: kod => UrunForm.Ac(kod));
```

`Enable` tek başına yeter: açık pencerelerdeki alanlara dönülür. `Register` ile liste "Ürün Koli 40x30 · Fiyat" diye yazar, veri yenilense de aynı satır bulunur ve kapanmış pencere `open` ile yeniden açılır. `open` içinde `ShowDialog` kullanabilirsiniz; alan pencere görününce odaklanır.

`OndaEditForm<T>` hangi kaydı gösterdiğini kendisi bildirir. Kendi formunuzda siz söyleyin:

```csharp
OndaTrail.SetRecord(this, urun);        // form bu ürünü gösteriyor; kayıt değişince yeniden çağırın
OndaTrail.SetRecord(ayarlar, "Ayarlar"); // kaydı olmayan bölüme ad
OndaTrail.Ignore(txtArama);             // bu kutudaki değişiklikler hatırlanmasın
```

### Neler hatırlanır
- Kullanıcının Onda giriş alanlarında ve tablo hücrelerinde **elle** yaptığı değişiklikler. Koddan yüklenen ya da hesaplanan değerler sayılmaz.
- Aynı alan listede bir kez durur, yeniden değişince başa gelir.
- Parola alanları ve başlığı olmayan kutular (arama, süzme) hatırlanmaz.
- Geçmiş yalnız bellektedir; diske yazılmaz, program kapanınca silinir.

### Geri dönerken
| Durum | Ne olur |
|---|---|
| Pencere açık | Öne gelir; küçültülmüşse geri açılır. |
| `OndaShell` sayfası | Sayfa aynı parametreyle açılır, yüklenmesi beklenir. |
| Alan kapalı sekmede ya da açılır bölümde | `OndaTabs` ve `OndaAccordion` kendiliğinden açılır. |
| Sayfa geçişi size özel | `RevealRequested` olayı gelir; `e.Control`'ün bulunduğu sayfayı gösterin. |
| Pencere kapanmış | `Register`'daki `open` çağrılır. Verilmediyse yer listede görünmez. |
| Satır filtrede gizli | Filtreye dokunulmaz; "Filtreleri temizle" düğmeli bildirim çıkar. |
| Kayıt silinmiş ya da açılamıyor | Bildirim çıkar, yer listeden düşer. |
| Önde modal pencere var | Arkasındaki yerler soluk görünür, seçilemez. |
| `OndaEditForm`'da değişiklikten vazgeçildi | Yer kalır, değerler gösterilmez. Hiç kaydedilmemiş yeni kaydın yerleri düşer. |

### Önemli özellikler
| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Enable()`, `Disable()`, `IsEnabled` | kapalı | İzleme ve kısayol. `Disable` geçmişi de siler. |
| `Register<T, TKey>(ad, anahtar, title, open)` | — | Kayıt türünü tanıtır. |
| `SetRecord(kontrol, kayıt)`, `Ignore(kontrol)` | — | Formun kaydı; izlenmeyecek kontrol ve içindekiler. |
| `Shortcut` | `Ctrl+Shift+Backspace` | Değiştirici tuş içermeyen bir kısayolda (`F6`) liste açılmaz, her basış bir adım geri gider. |
| `GoBack()`, `ShowList()` | — | Aynı işlerin menü ya da düğme karşılığı. |
| `ShowValues` | `true` | Listede eski ve yeni değer. |
| `Capacity` | `20` | Hatırlanan en çok yer. |
| `Places`, `Clear()` | — | Dönülebilecek yerler; geçmişi silme (kullanıcı değişince). |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+Shift+Backspace` | Son değiştirilen yere gider; imleç oradaysa bir öncekine. |
| `Ctrl+Shift` basılı + `Backspace` / `↓` / `↑` | Listeyi açar, satır seçer. Bırakınca gider. |
| "Burada kal" satırı | Bırakınca hiçbir yere gidilmez. |
| `Enter`, `Esc` | `ShowList` ile açılan listede: gider, kapatır. |

### İpuçları
- `Ctrl+Shift` basılıyken `Esc` kullanılmaz: Windows o tuşlarla Görev Yöneticisi'ni açar. Vazgeçmek için "Burada kal" satırı ya da başka bir tuş yeter.
- `Enable`, `Register` ve geçmiş arayüz iş parçacığına özeldir. İkinci bir iş parçacığında pencere açıyorsanız orada da çağırın.
- Sunucu modundaki tabloların hücreleri izlenmez.
- Metinler `OndaStrings` içindedir (`TrailTitle`, `TrailStay`…). Ekran okuyucu seçili satırı okur.

## OndaFind

Tarayıcıdaki `Ctrl+F`'in masaüstü penceresi için olanı. Sekiz sekmeli bir müşteri kartında "vade neredeydi?" diye sekme sekme gezmek yerine `Ctrl+F`, `vade`, `Enter`.

![OndaFind](images/find-acik.png)

### Hızlı başlangıç

```csharp
// Program açılırken bir kez
OndaFind.Enable();

// Düğmeden ya da menüden
OndaFind.Show(this);
OndaFind.Show(this, "vade");
```

Yazdıkça bulunan alanlar ve hücreler parlar; kapalı sekmelerin ve açılır bölümlerin başlığında kaç sonuç olduğu görünür. Yazarken sekme değişmez: sekmeyi `Enter` açar.

### Nerelerde arar
- Alan başlıkları ve değerleri; onay kutusu, düğme, etiket ve rozet yazıları; `OndaSegmented` seçenekleri, `OndaTagBox` etiketleri, kart başlıkları.
- Tablo başlıkları ve hücreleri. Hücre ekranda yazdığı biçimiyle aranır (`1.250,00`).
- `OndaTabs` sekmeleri ve `OndaAccordion` bölümleri, kapalı olsalar da.
- Türkçe harfe ve büyük/küçük harfe duyarsızdır: `isik`, "IŞIK" yazısını bulur. Birden çok sözcük alanın adında ve değerinde birlikte aranır: `vade 45`, Vade alanındaki 45'i ve Vade kolonundaki 45'leri bulur.

### Nerelerde aramaz
| Yer | Neden |
|---|---|
| `Visible = false` yapılmış alan | Yetkisi olmadığı için gizlenmiş bir alan aramayla ortaya çıkmasın. |
| Parola değeri | Yalnız alanın başlığı bulunur. |
| Filtreyle elenmiş satırlar | Görünen liste aranır, filtreye dokunulmaz. |
| Sunucu kipindeki tablonun hücreleri | Arama bütün veriyi indirmesin; başlıklar aranır. |
| `OndaShell`'in açık olmayan sayfaları | Sayfalar için komut paleti (`Ctrl+K`) vardır. |
| `OndaCodeEditor`, `OndaRichTextEditor`, `OndaTreeView`, `OndaListView`, `OndaMentionBox` | Kod düzenleyicinin kendi araması vardır; ötekiler henüz aranmaz. |

Bir bölümü siz dışarıda bırakabilir ya da kendi sayfa geçişinizi tanıtabilirsiniz:

```csharp
OndaFind.Ignore(txtArama);      // bu kutuda arama
OndaFind.Include(pnlFinans);    // gizli ama aranabilir: sayfayı siz gösteriyorsunuz
OndaFind.RevealRequested += (_, e) => SayfayiGoster(e.Control);
```

### Önemli özellikler
| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Enable()`, `Disable()`, `IsEnabled` | kapalı | Kısayol. `Show` kapalıyken de çalışır. |
| `Shortcut` | `Ctrl+F` | Aramayı açan tuş. |
| `Show(kontrol, metin)` | — | Kontrolün penceresinde açar. Metin verilmezse seçili metin ya da son aranan yazılır. |
| `Close()` | — | `Esc` ile aynı. |
| `Ignore(kontrol)`, `Include(kontrol)` | — | Aranmayacak yer; gizliyken de aranacak yer. |
| `RevealRequested` | — | Sonuç, `Include` ile tanıtılan gizli bölümde: bölümü gösterin. |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+F` | Aramayı açar; açıksa kutuya döner. |
| `Enter`, `↓`, `F3` | Sonraki sonuç; sondan başa döner. |
| `Shift+Enter`, `↑`, `Shift+F3` | Önceki sonuç. |
| `Esc` | Kapatır. İmleç bulunan alanda ya da hücrede kalır; sonuç yoksa eski yerine döner. |

### İpuçları
- Filtre satırı olan tabloda `Ctrl+F` önce filtreye gider, ikinci basış aramayı açar.
- `Enable` programınızın kendi `Ctrl+F` tuşunun önüne geçer. O tuş başka bir iş yapıyorsa `Shortcut`'ı değiştirin.
- Arama imlecin bulunduğu yerden başlar. Çok sonuçta sayım 10.000'de durur.
- Büyük tablo parça parça taranır; yazarken pencere takılmaz.
- Metinler `OndaStrings` içindedir (`FindPlaceholder`, `FindNone`…). Ekran okuyucu her sonuçta alanın adını ve değerini okur.

## OndaLink

"1042 numaralı siparişi aç, Finans'a gir, vadeye bak" demek yerine bağlantı gönderilir. Karşı tarafın programı aynı kaydı aynı alanda açar.

![OndaLink](images/link-acik.png)

### Hızlı başlangıç

```csharp
// Kullanıcı giriş yaptıktan sonra bir kez
OndaLink.Enable("stoktakip");

// Kayıt türleri: ad, değişmeyen anahtar, kaydı açan işlev
OndaLink.Register("Sipariş", (Siparis s) => s.No, open: no => SiparisForm.Ac(no));

// Kendi formunuz hangi kaydı gösteriyor (OndaEditForm<T> bunu kendisi bildirir)
OndaLink.SetRecord(this, siparis);
```

Tanımlar `OndaTrail` ile ortaktır; birine yaptığınızı ötekinde yinelemeyin.

### Nasıl çalışır
1. Kullanıcı alanda ya da tablo hücresindeyken `Ctrl+Shift+L`'ye basar. Panoya şu metin gider:
   ```
   Sipariş 1042 · Vade
   stoktakip://Siparis/1042?field=Vade
   ```
2. Metni istediği yerden gönderir.
3. Karşı taraf mesajı kopyalayıp programına dönünce altta "Sipariş 1042 · Vade" şeridi çıkar. Program kapalıysa açılışta çıkar.
4. "Aç" ya da `Ctrl+Shift+O` kaydı açar, sekmeyi bulur ve alanı parlatır.

Kayıt zaten açıksa o pencereye gidilir. `open` vermediyseniz kayıt, açık bir listedeki satırında gösterilir.

Bağlantıya tıklamak programı açmaz; mesajlaşma programlarının çoğu bu adresleri tıklanabilir göstermez. Mesajı kopyalamak yeterlidir.

### Güvenlik ve gizlilik
- Bağlantı yalnız gösterir: değer değiştirmez, düğmeye basmaz.
- İçinde kaydın türü, anahtarı ve alanın adı vardır. Alanın değeri ve kaydın adı yoktur; parola alanının adı da yazılmaz.
- Anahtar dışarıdan gelir. Yetkiyi `open` içinde ya da `Opening` olayında denetleyin.
- `Visible = false` yapılmış alan bağlantıyla açılmaz.
- Pano yalnız program öne gelince ve içeriği değişmişse okunur; bağlantı değilse metin hemen bırakılır. `WatchClipboard = false` bunu kapatır.

```csharp
OndaLink.Scope = firma.Kod;   // 1042 başka firmada başka bir sipariştir: uyuşmazsa açılmaz, nedeni söylenir
OndaLink.Opening += (_, e) => e.Cancel = !yetki.Var(e.RecordType);
```

### Önemli özellikler
| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Enable(ad)`, `Disable()`, `IsEnabled` | kapalı | Kısayollar ve pano izleme. Oturum kapanınca `Disable` çağırın. |
| `Register<T, TKey>(ad, anahtar, title, open)` | — | Kayıt türünü tanıtır. Anahtar metin, sayı ya da `Guid` olabilir. |
| `Scope` | `null` | Açık olan firma, şube ya da yıl. |
| `Copy()`, `Copy(kayıt, alan)` | — | Panoya koyar: imlecin yerini ya da verilen kaydı. |
| `Create(kayıt, alan)` | — | Bağlantı metni; e-posta ya da bildirim için. |
| `Open(metin)`, `OpenClipboard()` | — | Hemen açar. |
| `Offer(metin)` | — | Açmadan şeritte önerir; program içi mesajlar için. |
| `Opening`, `RevealRequested` | — | Yetki denetimi; kendi sayfa geçişinizde alanın bölümünü gösterme. |
| `Shortcut`, `OpenShortcut` | `Ctrl+Shift+L`, `Ctrl+Shift+O` | Kopyalama ve açma tuşları. |
| `WatchClipboard` | `true` | Panodaki bağlantı kendiliğinden önerilsin mi. |

### İpuçları
- Giriş ekranı olan programda `Enable`'ı girişten sonra çağırın.
- Bağlantıdaki tür, sınıfın kod adıdır (`Siparis`). Sınıfın adını değiştirirseniz eski bağlantılar tanınmaz.
- Alan önce kontrolün `Name` değeriyle, sonra başlığıyla aranır. İki tarafın dili farklıysa kontrollere ad verin.
- Önde kalıcı (modal) bir pencere varken şerit bekler, pencere kapanınca çıkar.
- Şerit odağı almaz ve 20 saniye sonra gider; fare üstündeyken ya da kullanıcı başka programdayken süre durur.
- Metinler `OndaStrings` içindedir (`LinkOpen`, `LinkCopied`…).

---

## OndaSticky

"Öğleden önce arama" notu monitöre değil, telefon alanına yapışır. Kaydı kim açarsa o alanda görür.

![OndaSticky](images/sticky-acik.png)

### Hızlı başlangıç

```csharp
// Kullanıcı giriş yaptıktan sonra bir kez
OndaSticky.Enable(new OndaStickyFolder(@"\\sunucu\ortak\notlar"), () => oturum.AdSoyad);

// Kayıt türleri: ad ve değişmeyen anahtar
OndaSticky.Register("Cari", (Cari c) => c.Id);

// Kendi formunuz hangi kaydı gösteriyor (OndaEditForm<T> bunu kendisi bildirir)
OndaSticky.SetRecord(this, cari);
```

Tanımlar `OndaTrail` ve `OndaLink` ile ortaktır; birine yaptığınızı ötekinde yinelemeyin. Tablolar için ek bir şey gerekmez: satırı tanıtılmış türden olan her `OndaGrid` notları gösterir.

### Nasıl çalışır
- `Shift+F2` bulunulan alana ya da tablo hücresine not yazdırır. Not varsa onu açar.
- Notlu alanın ve hücrenin köşesi kıvrılır, içinde not olan sekmenin başlığında nokta çıkar.
- Fareyle üstüne gelince ya da alana girince not yanında açılır. Odağı almaz; yazmaya başlayınca kapanır.
- `Ctrl+Shift+F2` penceredeki sonraki nota gider, gerekirse sekmeyi açar.
- "Tamam" notu herkesten kaldırır, bildirimdeki "Geri al" geri getirir. Notu yalnız yazan düzenler.
- Süre seçilirse (yarın, 1 hafta, 1 ay) not o günden sonra görünmez.

### Notlar nerede durur
`OndaStickyFolder` her notu bir klasörde ayrı dosya olarak tutar. Ortak bir ağ klasörü verirseniz bütün bilgisayarlar aynı notları görür. Veritabanında tutmak için üç yöntem yazın:

```csharp
sealed class NotDeposu : IOndaStickyStore
{
    public IEnumerable<OndaStickyNote> Load() => db.Notlar.ToList();   // arka plan iş parçacığında çağrılır
    public void Save(OndaStickyNote not) => db.Yaz(not);               // Id aynıysa üstüne yazın
    public void Remove(OndaStickyNote not) => db.Sil(not.Id);
}
```

Notlar açılışta ve kullanıcı pencereye dönünce (en çok 10 saniyede bir) yeniden okunur. Başkasının notunu hemen göstermek için `OndaSticky.Refresh()` çağırın.

Süresi dolan not silinmez, yalnız görünmez; temizlik saklama yerinin işidir.

### Güvenlik ve gizlilik
- Notu, saklama yerini okuyabilen herkes okur. Klasörün yetkilerini buna göre verin.
- Notlar şifrelenmez; parola alanına not bırakılamaz.
- `Visible = false` yapılmış alanın ve gizli kolonun notu gösterilmez.
- Her firmanın notları ayrı yerde dursun: firma değişince `Enable`'ı o firmanın yeriyle yeniden çağırın.

### Önemli özellikler
| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Enable(yer, kullanıcı)`, `Disable()`, `IsEnabled` | kapalı | Oturum kapanınca `Disable` çağırın; saklanan notlara dokunmaz. |
| `Register<T, TKey>(ad, anahtar)` | — | Kayıt türünü tanıtır. Anahtar metin, sayı ya da `Guid` olabilir. |
| `SetRecord(form, kayıt)` | — | Form hangi kaydı gösteriyor; kayıt değişince yeniden çağırın. |
| `SetField(kontrol, ad)` | — | Alanın notlardaki adı; tablodaki kolonun `Field`'ı ile aynı yazın. |
| `Edit()`, `Edit(kontrol)`, `Next()` | — | Kısayolların menü ve düğme karşılığı. |
| `Add(kayıt, alan, metin, until)` | — | Koddan not bırakır. |
| `Notes(kayıt)` | — | Kaydın bugün görünen notları. |
| `Refresh()` | — | Notları yeniden okur. |
| `CanRemove` | `null` | Notu kimin kaldırabileceği; `null` ise herkes. |
| `ShowOnFocus` | `true` | Notlu alana girince not açılsın mı. |
| `Shortcut`, `NextShortcut` | `Shift+F2`, `Ctrl+Shift+F2` | Not yazma ve sonraki nota gitme tuşları. |

### İpuçları
- Alan sırayla şöyle bulunur: `SetField` adı, veri bağının alanı, kontrolün `Name` değeri, başlık. Tablodaki ve formdaki başlık aynıysa `SetField` gerekmez.
- Kaldırdığınız bir alanın notu kaybolmaz; formdaki ilk alanda, eski alanının adıyla durur.
- Nottaki kayıt türü, sınıfın kod adıdır (`Cari`). Sınıfın adını değiştirirseniz eski notlar tanınmaz.
- Henüz kaydedilmemiş kayda not bırakılamaz; kullanıcıya önce kaydetmesi söylenir.
- Bir not en çok 300 harftir.
- Metinler `OndaStrings` içindedir (`StickyDone`, `StickyAdd`…).

---

## OndaStamp

Kâğıttaki "ONAYLANDI" kaşesi ekrana gelir: kaydın üstüne basılır, kimin ne zaman bastığı üstünde yazar. Kaydı kim açarsa görür.

![OndaStamp](images/stamp-acik.png)

### Hızlı başlangıç

```csharp
// Kullanıcı giriş yaptıktan sonra bir kez
OndaStamp.Enable(new OndaStampFolder(@"\\sunucu\ortak\kaseler"), () => oturum.AdSoyad);

// Kaşeler: ad, renk ve kimin basabileceği
OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success, canUse: _ => oturum.MudurMu);
OndaStamp.Define("ÖDENDİ", OndaMessageKind.Info);

// Kayıt türleri: ad ve değişmeyen anahtar
OndaStamp.Register("Talep", (Talep t) => t.No);

// Kendi formunuz hangi kaydı gösteriyor (OndaEditForm<T> bunu kendisi bildirir)
OndaStamp.SetRecord(this, talep);

// Tabloda kaşelerin görüneceği kolon
OndaStamp.ShowIn(grid, "Kase");
```

`Register` ve `SetRecord` tanımları `OndaTrail`, `OndaLink` ve `OndaSticky` ile ortaktır; birine yaptığınızı ötekinde yinelemeyin.

### Nasıl çalışır
- `Ctrl+Shift+D` kaydın kaşe menüsünü açar. Kaşe okla ya da `1`-`9` tuşlarıyla seçilir.
- Seçilen kaşe fareye yapışır; tıklanan yere basılır. Klavyeyle oklar taşır, `Enter` basar, `Esc` vazgeçer.
- Kaşe altındaki alanları engellemez: tıklama ve yazı alana gider. Fare üstüne gelince ya da altındaki alana yazarken solar.
- Kaşe formla birlikte taşınır, kayar ve form daralınca küçülür. Yeri forma göre oranla saklanır.
- Tabloda en yeni kaşe küçük görünür, başkaları varsa sayısı yanında yazar. Üstüne gelince hepsi okunur. Seçili satıra basarken yer seçilmez.
- Kaşeyi yalnız basan kaldırabilir; menüden kaldırılır. Basma da kaldırma da bildirimdeki "Geri al" ile geri alınır.
- Aynı kişi bir kayda aynı kaşeyi ikinci kez basamaz, başka biri basabilir.

### Engellemek ve kaydı değiştirmek

```csharp
OndaStamp.Stamping += (s, e) =>
{
    if (e.Record is Talep { Tutar: > 60000 } && e.Stamp.Name == "ONAYLANDI") e.Cancel("60.000 ₺ üstünü genel müdür onaylar.");
};
OndaStamp.Stamped += (s, e) => { if (e.Record is Talep t && e.Stamp.Name == "ONAYLANDI") db.Onayla(t.No); };
OndaStamp.Removed += (s, e) => { if (e.Record is Talep t && e.Stamp.Name == "ONAYLANDI") db.OnayiKaldir(t.No); };
```

Bu olaylar duruktur (static): formda bağladığınızı form kapanırken çözün. Koddan `Add` ve `Remove` çağırınca çalışmazlar.

### Kaşeler nerede durur
`OndaStampFolder` her kaşeyi bir klasörde ayrı dosya olarak tutar. Veritabanında tutmak için üç yöntem yazın:

```csharp
sealed class KaseDeposu : IOndaStampStore
{
    public IEnumerable<OndaStampMark> Load() => db.Kaseler.ToList();   // arka plan iş parçacığında çağrılır
    public void Save(OndaStampMark kase) => db.Yaz(kase);              // Id aynıysa üstüne yazın
    public void Remove(OndaStampMark kase) => db.Sil(kase.Id);
}
```

Saklanamayan kaşe basılmış görünmez, kullanıcıya söylenir. Kaşeler açılışta ve kullanıcı pencereye dönünce (en çok 10 saniyede bir) yeniden okunur.

### Kaşe imza değildir
- Kaşe elektronik imza yerine geçmez ve hukuki kanıt değildir.
- `OndaStampFolder` klasörüne yazabilen biri, başkasının adıyla kaşe dosyası oluşturabilir ya da silebilir. **Para, sözleşme ve benzeri önemli onayları veritabanında tutun** ve yetkiyi orada da denetleyin.
- `canUse` ve `CanRemove` yalnız ekrandaki menüyü belirler; saklama yerini korumaz.
- Kaşe kaydı kilitlemez. Onaydan sonra değişmesin istiyorsanız alanları siz kapatın.

### Önemli özellikler
| Üye | Varsayılan | Açıklama |
|---|---|---|
| `Enable(yer, kullanıcı)`, `Disable()`, `IsEnabled` | kapalı | Oturum kapanınca `Disable` çağırın; saklanan kaşelere dokunmaz. |
| `Define(ad, tür, canUse)` | — | Kaşeyi tanıtır. Ad en çok 24 harf; renk türden gelir. |
| `Register<T, TKey>(ad, anahtar)` | — | Kayıt türünü tanıtır. |
| `SetRecord(form, kayıt)` | — | Form hangi kaydı gösteriyor; kayıt değişince yeniden çağırın. |
| `ShowIn(grid, kolon)` | — | Kaşeleri bu kolonda gösterir. Kolonun kayıtta karşılığı olması gerekmez. |
| `Show()`, `Show(kontrol)` | — | Kısayolun menü ve düğme karşılığı. |
| `Add(kayıt, ad)`, `Remove(kaşe)` | — | Koddan basar ve kaldırır; izin sormaz. |
| `Marks(kayıt)` | — | Kaydın kaşeleri, yenisi önde. |
| `Stamping`, `Stamped`, `Removed` | — | Basılmadan önce, basılınca, kaldırılınca. |
| `CanRemove` | `null` | Kaşeyi kimin kaldırabileceği; `null` ise yalnız basan. |
| `Refresh()` | — | Kaşeleri yeniden okur. |
| `Shortcut` | `Ctrl+Shift+D` | Kaşe menüsünün tuşu. |

### İpuçları
- Yalnız bir kartın kaydı varsa `SetRecord`'a formu değil o kartı verin; kaşe kartın içinde kalır.
- Kaşenin adını sonradan değiştirirseniz eskiler eski adıyla ve gri görünür.
- Henüz kaydedilmemiş kayda kaşe basılamaz; kullanıcıya önce kaydetmesi söylenir.
- Kaşeler şimdilik baskıda ve `OndaPostcard` resminde çıkmaz.
- Metinler `OndaStrings` içindedir (`StampMenuFormat`, `StampDoneFormat`…).

---

[← Kılavuz ana sayfası](README.md)
