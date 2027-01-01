# Onda ve diğer WinForms kütüphaneleri

WinForms için iki tür kütüphane vardır: **büyük ticari paketler** (DevExpress, Telerik, Syncfusion) ve **görünüm kütüphaneleri** (Bunifu, Guna UI2, AntdUI, MaterialSkin, Krypton…). Onda bu ikisinin arasında, farklı bir yerde durur: veri girişi ve iş ekranları için tasarlanmış, modern web uygulamalarının etkileşimini masaüstüne taşıyan, tek DLL'lik ve bağımlılıksız bir bileşen çatısı.

Bu sayfa hangi durumda hangisinin daha uygun olduğunu dürüstçe anlatır. Onda her şeyi yapmaya çalışmaz; neyi iyi yaptığını ve neyi yapmadığını bilmeniz doğru seçimi kolaylaştırır.

- [Kısa özet](#kısa-özet)
- [Genel karşılaştırma](#genel-karşılaştırma)
- [Onda'nın öne çıktığı yerler](#ondanın-öne-çıktığı-yerler)
- [Büyük paketlerin önde olduğu yerler](#büyük-paketlerin-önde-olduğu-yerler)
- [Görünüm kütüphanelerinden farkı](#görünüm-kütüphanelerinden-farkı)
- [Hangi durumda hangisi?](#hangi-durumda-hangisi)
- [Geçiş: kavram eşlemesi](#geçiş-kavram-eşlemesi)

> Diğer ürünler hakkındaki bilgiler 2027 Ocak itibarıyla genel bilgilerdir. Lisans koşulları ve fiyatlar değişebilir; karar vermeden önce üreticinin güncel sayfasına bakın.

## Kısa özet

| Sorunuz | Kısa yanıt |
|---|---|
| Tablo, arama, filtre, doğrulama, ana-detay, CRUD gibi iş ekranlarını modern görünümle ve ücretsiz yapmak istiyorum. | **Onda** |
| Bunlara ek olarak takvim, kanban, pivot, sürüklenebilir pano, Gantt ya da rapor tasarımcısı gerekiyor. | **Onda Pro** |
| Ribbon, hesap tablosu, harita, PDF görüntüleyici, yüzlerce hazır kontrol ve kurumsal destek ekibi gerekiyor. | DevExpress, Telerik ya da Syncfusion gibi büyük bir paket |
| Yalnız düğmeleri ve kutuları güzelleştirmek istiyorum, veri ekranım yok. | Bir görünüm kütüphanesi de iş görür; Onda da bu işi yapar |

## Genel karşılaştırma

| | **Onda** | **Onda Pro** | Büyük ticari paketler<br>(DevExpress, Telerik, Syncfusion) | Ticari görünüm kütüphaneleri<br>(Bunifu, Guna UI2) | Açık kaynak tema kütüphaneleri<br>(AntdUI, Krypton, MaterialSkin) |
|---|---|---|---|---|---|
| Lisans | MIT | Ayrı koşullar | Ticari (Syncfusion'da koşullu ücretsiz topluluk lisansı var) | Ticari | Açık kaynak (AntdUI Apache-2.0, Krypton BSD-3) |
| Maliyet modeli | Ücretsiz | Onda Pro koşulları | Geliştirici başına yıllık abonelik | Geliştirici başına lisans | Ücretsiz |
| Kaynak kodu | Zip'te yok; yalnız derlenmiş DLL | Kapalı | Kaynak erişimi genellikle üst pakette | Kapalı | Açık |
| Lisans anahtarı / etkinleştirme | Yok | Yok | Ürüne göre değişir | Ürüne göre değişir | Yok |
| Dağıtım | 1 DLL (~1,4 MB) + `Onda.Core` (~0,4 MB) | Aynı iki DLL, Pro sürümü | Çok sayıda DLL (onlarca MB) | 1–birkaç DLL | 1–birkaç DLL |
| Hedef çatılar | .NET Framework 4.8, .NET 8, .NET 10 | Aynı | Geniş | Ürüne göre | AntdUI ve Krypton güncel .NET'i destekler; eskilerde .NET Framework |
| Etkin geliştirme | Evet | Evet | Evet | Evet | Projeye göre değişir; bazıları yıllardır güncellenmiyor |
| Veri tablosu (filtre, düzenleme, toplam, ana-detay) | Var | + gruplama, Excel | Çok kapsamlı | Temel ya da yok | AntdUI'nin kendi tablosu var; diğerlerinde DataGridView'e tema |
| Takvim, kanban, pivot, Gantt, pano | — | Var | Var (geniş) | Yok | Yok |
| Yazdırma ve önizleme | Var | Var | Var | Yok | Değişir |
| Rapor tasarımcısı | — | Var (fatura, liste; tek düzey gruplama, barkod ve grafik yok) | Çok kapsamlı | Yok | Yok |
| Zengin metin | Temel | Temel | Çok kapsamlı | Yok | Değişir |
| Ribbon | — | — | Var | Yok | Krypton'da var |
| Hesap tablosu, harita, PDF görüntüleyici | — | — | Var | Yok | Yok |
| Kullanıcı topluluğu | Çok küçük, yeni | Çok küçük, yeni | Çok büyük | Orta | AntdUI ve Krypton yüz binlerce indirmeye ulaştı |
| Türkiye'ye özel giriş ve doğrulama (TCKN, VKN, IBAN, telefon) | Hazır | Hazır | Maske ile elle | Yok | Yok |
| Türkçe duyarsız arama (ı/İ, aksan) | Hazır, her yerde | Hazır | Ayara ve kültüre bağlı | Yok | Yok |
| Varsayılan arayüz dili | Türkçe (İngilizce hazır, değiştirilebilir) | Aynı | İngilizce (yerelleştirme paketleri var) | İngilizce | İngilizce |
| Koyu tema | Tek satır, açık bütün pencerelere anında | Aynı | Var (zengin tema/skin) | Var | Değişir |
| Yüksek DPI (Per-Monitor V2) | Var | Var | Var | Değişir | Değişir |
| Blazor'da aynı tasarım dili | Var (`Onda.Web`) | — | Ayrı ürün | Yok | Yok |
| Visual Studio tasarımcı desteği | Orta (akıllı etiketler, sınıftan kolon ve form üretme) | Orta | Çok gelişmiş | Gelişmiş | Temel |

## Onda'nın öne çıktığı yerler

### 1. Web uygulaması gibi hissettiren etkileşim, her bileşende

Bugün kullanıcılar Linear, Notion, Trello gibi web uygulamalarına alışkın. Onda bu hissi masaüstüne getirir ve bunu ayrı bir eklenti olarak değil, bileşenlerin kendisinde yapar:

- **Sürükle-bırak her yerde aynı dilde:** tablo satırları, sekmeler, ağaç düğümleri, etiket çipleri, açılır bölümler, kanban kartları ve pano kutucukları. Tutulan öğe opak bir gölgeyle kalkar, komşular kayarak yer açar, bırakınca yerine oturur, `Esc` iptal eder. Her birinin klavye karşılığı vardır.
- **Komut paleti (`Ctrl+K`):** sayfalar, eylemler ve kayıtlar tek kutuda, Türkçe duyarsız ve vurgulu arama.
- **Bildirim ve geri al:** sağdan kayan, üzerine gelince duran, kaydırılarak kapatılan, "Geri al" düğmeli bildirimler.
- **Yükleme ve boş durumlar:** parıldayan iskelet satırları (`OndaGrid.IsLoading`, `OndaSkeleton`) ve ikonlu, düğmeli boş durum ekranları (`OndaEmptyState`).
- **İnce hareketler:** yaylanan anahtarlar, çizilerek beliren onay işaretleri, yumuşak odak halkası, karartmalı diyaloglar. Windows'ta görsel efektler kapalıysa hepsi kendiliğinden kapanır (`OndaTheme.Animations`).

### 2. Türkiye'de iş yazılımı için hazır

- `OndaTextBox` türleri: **TCKN, VKN, IBAN, telefon, e-posta, para, ondalık**. Tuş süzme, biçimlendirme ve sağlama basamağı denetimi kutunun içindedir; `CleanText` kaydetmeye hazır sade değeri verir (boşluksuz IBAN, 10 haneli telefon).
- **Türkçe duyarsız arama:** "isik" yazınca "IŞIK", "ışık", "Işık" bulunur; tabloda, ağaçta, lookup'ta, komut paletinde, etiket önerilerinde aynı kural geçerlidir.
- Para, tarih ve sayı biçimleri Türkçe varsayılanlarla gelir; bütün arayüz metinleri tek sınıftan (`OndaStrings`) değiştirilir.

### 3. Küçük, bağımlılıksız, lisans derdi yok

- Çekirdek tek DLL (~1,4 MB) ve küçük bir `Onda.Core` (~0,4 MB). Kurulum programına, çalışma zamanı paketine, lisans sunucusuna gerek yoktur.
- Lisans anahtarı ya da etkinleştirme adımı yoktur; derleme sunucusunda, müşteri bilgisayarında ya da kapalı ağda aynı şekilde çalışır.
- Çekirdek MIT lisanslıdır: ticari programda da ücretsiz kullanılır, müşterinize dağıtılır. Koşullar zip'teki `LICENSE.txt` dosyasındadır.

### 4. Eski ve yeni .NET'te aynı API

Aynı kod .NET Framework 4.8, .NET 8 ve .NET 10'da derlenir. Eski bir .NET Framework uygulamasını ekran ekran modernleştirip daha sonra .NET 10'a taşıyabilirsiniz; bileşen kodunu yeniden yazmanız gerekmez.

### 5. Kod öncelikli, okunur API

Bileşenler kodla kurulmak için tasarlanmıştır: kısa özellik adları, olay tabanlı akış, mantıklı varsayılanlar. Örneğin hazır bir listele/düzenle ekranı:

```csharp
var liste = new OndaListView { Dock = DockStyle.Fill };
// kolonları ve veri kaynağını verin; arama, Yeni/Düzenle/Sil ve Excel düğmeleri hazırdır
```

Ayrıntı: [Liste ve form](liste-ve-form.md).

### 6. Masaüstü ve web aynı görünümde

`Onda.Web`, aynı tasarım dilini Blazor'a (Server, WebAssembly, MAUI Hybrid) taşır. Bir ürünün masaüstü ve web yüzü kullanıcıya aynı uygulama gibi görünür.

### 7. Sağlamlık

- 2.100'den fazla otomatik test, her değişiklikte .NET Framework 4.8 ve .NET 10'da koşar.
- Public API kilitlidir (`PublicApiAnalyzers`): bir sürümden diğerine kodunuzu kıracak değişiklik bilinçsizce giremez.
- Ekran okuyucular için doğru roller ve adlar, tam klavye kullanımı.

### 8. İş ekranları için hazır küçük bileşenler

Onda'nın çekirdeğinde, ek paket ya da lisans gerektirmeden gelen ve iş yazılımlarında sık ihtiyaç duyulan bileşenler:

- **Ürün turu (`OndaTour`):** karartma, vurgu deliği ve oklu balonla ekran tanıtımı; `ShowOnce` ile yalnız ilk açılışta gösterim. [Kabuk ve gezinme](kabuk-ve-gezinme.md#ondatour)
- **Bildirim merkezi (`OndaNotificationBell`, `OndaNotificationCenter`):** rozetli zil, okundu/okunmadı, gruplanmış panel, eylem düğmeli bildirimler. [Kabuk ve gezinme](kabuk-ve-gezinme.md#ondanotificationbell-ve-ondanotificationcenter)
- **Türkiye adres girişi (`OndaAddressPicker`, `OndaTurkey`):** 81 il, 973 ilçe, posta kodu denetimi; arayüzden bağımsız veri `Onda.Core`'dadır. [Giriş alanları](girisler.md#ondaaddresspicker-ondaaddress-ve-ondaturkey)
- **İmza alanı (`OndaSignaturePad`):** hıza göre kalınlaşan kalem; PNG, SVG ve veritabanı metni olarak dışa aktarma. [Giriş alanları](girisler.md#ondasignaturepad)
- **Takvim ısı haritası (`OndaCalendarHeatmap`):** yıllık ve aylık yoğunluk takvimi, aralık seçimi. [Geri bildirim](geri-bildirim.md#ondacalendarheatmap)
- **Yazdırma ve önizleme (`OndaPrintDocument`, `OndaPrintPreview`):** tablodan ya da elle kurulan belgeden A4 önizleme, yazıcı ve PDF çıktısı. [Yazdırma ve önizleme](yazdirma.md)
- **Pencerenin tamamında arama (`OndaFind`)**, **son değiştirilen alana dönme (`OndaTrail`)**, **kayıt bağlantısı (`OndaLink`)**, **alana yapışkan not (`OndaSticky`)** ve **kayda kaşe (`OndaStamp`)**: birkaç satırla bütün programa eklenir. [Kabuk ve gezinme](kabuk-ve-gezinme.md#ondatrail)

Bu bileşenlerin başka paketlerdeki karşılıkları burada karşılaştırılmaz; kendi ihtiyacınıza göre üreticilerin güncel ürün sayfalarına bakın.

## Büyük paketlerin önde olduğu yerler

Doğru seçim için bunları da açıkça söylemek gerekir. DevExpress, Telerik ve Syncfusion gibi paketler:

- **Çok daha geniştir:** yüzlerce kontrol; kapsamlı rapor motoru, Ribbon, hesap tablosu, PDF görüntüleyici, harita, diyagram, ölçü göstergeleri. Onda'da bunlar yoktur; Onda Pro'nun rapor tasarımcısı fatura, irsaliye ve liste raporları içindir: tek düzeyde gruplar, barkod, grafik ve alt rapor basamaz.
- **Visual Studio tasarımcısıyla derin bütünleşiktir:** görsel düzen editörleri, sihirbazlar, şablon galerileri. Onda'da akıllı etiketler, sınıftan kolon ve form üretme vardır ([Visual Studio tasarımcısı](tasarimci.md)), ama Onda yine de kod öncelikli bir kütüphanedir.
- **Yılların olgunluğunu taşır:** çok sayıda uç durum, büyük kurumlarda kanıtlanmış performans, geniş topluluk, hazır örnek ve forum içeriği.
- **Kalabalık bir kullanıcı kitlesi vardır:** takıldığınız sorunu büyük olasılıkla biri daha önce sormuştur. Onda yenidir ve tek kişi geliştirir; bu, uzun ömürlü bir proje için hesaba katılması gereken bir risktir.
- **Kurumsal destek sunar:** destek ekibi, hizmet seviyesi taahhüdü, uzun süreli sürüm desteği.

Uygulamanız bunlardan birine gerçekten ihtiyaç duyuyorsa büyük bir paket doğru tercihtir. Onda ile birlikte kullanmak da mümkündür: örneğin raporlar için ayrı bir rapor aracı, ekranlar için Onda.

## Görünüm kütüphanelerinden farkı

Bunifu, Guna UI2, MaterialSkin ve benzerleri temelde **görünümü** değiştirir: yuvarlak düğmeler, gradyan paneller, şık metin kutuları. Bu kütüphanelerle güzel bir giriş ekranı yapılır, ama bir ERP ekranının asıl yükü olan şeyler yine size kalır:

| İş ekranının ihtiyacı | Görünüm kütüphaneleri | Onda |
|---|---|---|
| Binlerce satırı akıcı gösteren, filtre satırlı, toplamlı tablo | Genellikle standart DataGridView'e tema | `OndaGrid` (sanal çizim, ifadeli filtre, toplam, düzenleme) |
| Ana-detay (fatura → kalemler) | Yok | `OndaGrid.DetailSource` |
| Çok kolonlu aranabilir seçim (cari, stok) | Yok | `OndaLookup` |
| Form çapında doğrulama, ilk hatalı alana odak | Yok | `OndaValidate.All(this)` |
| Hazır listele/ekle/düzenle/sil ekranı | Yok | `OndaListView` + `OndaEditForm<T>` |
| Kaydedilmemiş değişiklik uyarısı | Yok | `OndaEditForm<T>` |
| Tarih aralığı ve hazır dönemler (bu ay, son 30 gün, bu çeyrek) | Yok | `OndaDateRangePicker` |
| Tek satırla bütün uygulamada koyu tema | Kısmen | `OndaTheme.Apply(...)` |

Kısacası görünüm kütüphaneleri "güzel kontrol" verir; Onda "güzel ve hazır iş ekranı" verir.

### AntdUI ve Krypton

Ücretsiz seçenekler içinde Onda'ya en yakın ikisi bunlardır ve yukarıdaki tablodaki her satır onlar için geçerli değildir:

- **AntdUI** (Apache-2.0): Ant Design görünümlü, kendi çizen, çok sayıda kontrolü ve kendi tablosu olan etkin bir proje. Kullanıcı sayısı Onda'dan kat kat fazladır. Ant Design görünümünü istiyorsanız ve Türkçe kurallara (TCKN, VKN, IBAN, ı/İ araması) ihtiyacınız yoksa iyi bir seçimdir.
- **Krypton** (BSD-3): standart kontrollerin yerine geçen, yıllardır süren olgun bir paket; Ribbon, yerleştirilebilir paneller ve Office temaları vardır. Klasik Office görünümü istiyorsanız Krypton öndedir.
- **Onda** bu ikisinden iş ekranı tarafıyla ayrılır: hazır liste ve kayıt formu, form çapında doğrulama, ana-detay, geri alma, pencerede arama, kayda not ve kaşe, Türkiye'ye özel alanlar.

## Hangi durumda hangisi?

| Senaryo | Öneri |
|---|---|
| Küçük ve orta ölçekli ERP, ön muhasebe, stok, CRM, servis takibi | Onda; takvim/kanban/pivot gerekiyorsa Onda Pro |
| Eski bir .NET Framework uygulamasını adım adım modernleştirmek | Onda (aynı API ile .NET 4.8 → .NET 10) |
| Kapalı ağda, lisans sunucusuna erişimi olmayan kurulumlar | Onda (etkinleştirme yok) |
| Masaüstü ve web yüzü aynı görünmesi gereken ürün | Onda + Onda.Web |
| Fatura, irsaliye, teklif şablonunu son kullanıcı değiştirecek | Onda Pro (`OndaReportDesigner`) |
| Yoğun raporlama: iç içe gruplar, grafikli ve barkodlu raporlar | Büyük bir paket (ya da Onda + ayrı rapor aracı) |
| Office benzeri Ribbon arayüz şart | Büyük bir paket ya da Krypton |
| Hesap tablosu, harita, PDF görüntüleyici gömülecek | Büyük bir paket |
| Büyük topluluk, çok örnek ve forum yanıtı önemli | Büyük bir paket, AntdUI ya da Krypton |
| Yalnız birkaç ekranın görünümü değişecek, veri yoğunluğu yok | Onda ya da bir görünüm kütüphanesi |

## Geçiş: kavram eşlemesi

Başka bir paketten ya da standart WinForms'tan geliyorsanız karşılıklar şöyledir:

| Standart WinForms | Büyük paketlerdeki karşılığı (örnek) | Onda |
|---|---|---|
| `Form` | Paketin kendi form sınıfı | `OndaForm` |
| `DataGridView` | Grid kontrolü (GridControl vb.) | `OndaGrid` |
| `TextBox` + `MaskedTextBox` | TextEdit / maskeli giriş | `OndaTextBox` (`Kind` ile TCKN, VKN, IBAN…) |
| `ComboBox` | LookUpEdit / ComboBoxEdit | `OndaLookup`, `OndaComboBox` |
| `DateTimePicker` | DateEdit | `OndaDatePicker`, `OndaDateRangePicker`, `OndaTimePicker` |
| `NumericUpDown` | SpinEdit | `OndaNumericUpDown` |
| `CheckBox`, `RadioButton` | CheckEdit | `OndaCheckBox`, `OndaRadio`, `OndaSwitch`, `OndaSegmented` |
| `TabControl` | Sekme kontrolü | `OndaTabs` |
| `TreeView` | TreeList | `OndaTreeView` |
| `ToolStrip`, `MenuStrip` | Bar manager / Ribbon | `OndaToolbar`, `OndaContextMenu` (Ribbon yok) |
| `SplitContainer` | SplitContainerControl | `OndaSplitContainer` |
| `MessageBox` | Paketin mesaj kutusu | `OndaMessageBox` |
| — | Alert / toast bileşeni | `OndaToast` |
| — | Accordion / navigation pane | `OndaAccordion`, `OndaSideMenu` |
| — | Scheduler | `OndaScheduler` (Pro) |
| — | Pivot grid | `OndaPivotGrid` (Pro) |
| — | Gantt | `OndaGantt` (Pro) |
| — | Dashboard / tile panosu | `OndaDashboard` (Pro) |
| — | Rapor tasarımcısı | `OndaReportDesigner` (Pro; fatura ve liste raporları) |
| `RichTextBox` | RichEdit | `OndaRichTextEditor` (temel biçimler) |

[← Kılavuz ana sayfası](README.md)
