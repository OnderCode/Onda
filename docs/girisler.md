# Giriş alanları

Onda'nın giriş bileşenleri aynı görünümü ve davranışı paylaşır: başlık, zorunlu işareti, ipucu satırı, hata mesajı, odak halkası ve Enter ile sonraki alana geçiş. Bu bölüm metin, sayı, tarih, saat, seçim ve etiket girişlerini; anahtar, onay kutusu, radio, segment, puan ve dosya bırakma alanını; ayrıca arayüzden bağımsız doğrulama kurallarını (`OndaRules`) anlatır.

İçindekiler:

- [OndaInputBase: ortak davranışlar](#ondainputbase-ortak-davranışlar)
- [OndaTextBox](#ondatextbox)
- [OndaLookup](#ondalookup)
- [OndaComboBox](#ondacombobox)
- [OndaDatePicker](#ondadatepicker)
- [OndaDateRangePicker](#ondadaterangepicker)
- [OndaTimePicker](#ondatimepicker)
- [OndaNumericUpDown](#ondanumericupdown)
- [OndaTagBox ve OndaTag](#ondatagbox-ve-ondatag)
- [OndaSwitch, OndaCheckBox, OndaRadio](#ondaswitch-ondacheckbox-ve-ondaradio)
- [OndaSegmented](#ondasegmented)
- [OndaRating](#ondarating)
- [OndaFileDrop](#ondafiledrop)
- [OndaRules (Onda.Core)](#ondarules-ondacore)
- [OndaAddressPicker, OndaAddress ve OndaTurkey](#ondaaddresspicker-ondaaddress-ve-ondaturkey)
- [OndaSignaturePad](#ondasignaturepad)
- [OndaMentionBox](#ondamentionbox)
- [OndaColorPicker](#ondacolorpicker)

![Giriş alanları ve seçimler](images/comp-acik.png)

---

## OndaInputBase: ortak davranışlar

`OndaTextBox`, `OndaLookup`, `OndaComboBox`, `OndaDatePicker`, `OndaDateRangePicker`, `OndaTimePicker` ve `OndaNumericUpDown` aynı soyut tabandan (`OndaInputBase`) türer. Aşağıdaki özellik ve davranışlar hepsinde aynıdır. Metin kutusu `OndaTextBox`'ta ayrıca anlatılan türlere göre davranır.

### Hızlı başlangıç

```csharp
using Onda;

var unvan = new OndaTextBox
{
    Label = "Ünvan",
    Required = true,
    Icon = "",
    Placeholder = "Firma ünvanı",
    HelperText = "Faturada görünen ad",
    ShowClearButton = true,
};

// Kaydet düğmesinde: bütün alanları doğrula, ilk hatalı alana odaklan
saveButton.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;
    // kaydet...
};
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Label` | `string` | `""` | Kutunun üstündeki başlık. |
| `Placeholder` | `string` | `""` | Kutu boşken görünen silik yazı. |
| `HelperText` | `string` | `""` | Kutunun altındaki açıklama; hata varsa onun yerine hata görünür. |
| `HelpLine` | `OndaHelpLine` | `Auto` | Açıklama/hata satırı için yer. `Auto`: `HelperText` doluysa ya da alan `OndaFormLayout` içindeyse ayrılır; yoksa kontrol yalnız kutu kadardır ve hata kutunun sağında ikonla (üstüne gelince mesaj) görünür. `Always`: her zaman ayrılır. `Never`: hiç ayrılmaz. |
| `Required` | `bool` | `false` | Başlığa kırmızı `*` ekler. Boş bırakılırsa doğrulama "Bu alan zorunludur." hatası verir. |
| `Suffix` | `string` | `""` | Kutunun sağındaki sabit yazı (`₺`, `kg`, `gün`). |
| `Icon` | `string` | `""` | Kutunun solundaki ikon glifi. |
| `Compact` | `bool` | `false` | Başlık ve ipucu satırı olmadan ince görünüm (araç çubukları için). |
| `ShowClearButton` | `bool` | `false` | Yazı varken sağda temizle (x) düğmesi gösterir. |
| `EnterMovesNext` | `bool` | `true` | Enter tuşu sonraki alana geçirir. |
| `ReadOnly` | `bool` | `false` | Salt okunur; kutu gri çizilir. |
| `MaxLength` | `int` | `32767` | En çok karakter sayısı. |
| `Text` | `string` | `""` | Kutudaki metin. |
| `ErrorText`, `HasError` | `string`, `bool` | | Geçerli hata durumu (salt okunur). |

### Metotlar ve olaylar

| Üye | Ne zaman / ne yapar |
|---|---|
| `ValidateInput()` | Alanı doğrular, hatayı gösterir. Geçerliyse `true` döner. Alan odaktan çıkınca da otomatik çalışır. |
| `SetError(string?)` | Hata mesajını elle gösterir (örneğin sunucudan gelen hata). `null` hatayı siler. |
| `Shake()` | Kutuyu kısa süre yatay sallar. Zorunlu alan boş bırakılıp `ValidateInput()` çağrıldığında kendiliğinden çalışır. Animasyonlar kapalıysa (`OndaMotion.On`) hiçbir şey yapmaz. |
| `Clear()` | Metni ve hatayı temizler. |
| `FocusInput()` | Odaklanır ve metni seçer. |
| `ValidateValue` olayı | Türe özgü kontrol geçtikten sonra özel kural eklemek için. `e.Error`'a mesaj yazın; boş bırakırsanız alan geçerli sayılır. |
| `TextChanged` olayı | Metin değiştiğinde. Değişiklik varken görünen hata silinir. |

Özel doğrulama örneği:

```csharp
var kod = new OndaTextBox { Label = "Cari kodu", Required = true };
kod.ValidateValue += (_, e) =>
{
    if (!e.Value.StartsWith("120."))
        e.Error = "Cari kodu 120. ile başlamalı.";
};
```

Toplu doğrulama `OndaValidate` sınıfındadır:

| Üye | Açıklama |
|---|---|
| `OndaValidate.All(Control root)` | Kapsayıcıdaki bütün Onda giriş alanlarını (gizli sekmeler dahil) doğrular, ilk hatalı alana odaklanır. Devre dışı alanlar atlanır. |
| `OndaValidate.All(Control root, out OndaInputBase? firstInvalid)` | Aynısı; ilk hatalı alanı da döndürür (örneğin o alanın sekmesini açmak için). |
| `OndaValidate.Tckn / Vkn / Iban / Phone / Email` | `OndaRules` içindeki aynı kurallara yönlendiren kısa yollar. |

### İpuçları

- Hata mesajı alan odaktan çıkınca ve `ValidateInput()` çağrılınca görünür; yazarken görünmez. Yazmaya başlayınca eski hata silinir.
- Boş alan, `Required` kapalıysa hata vermez; türe özgü kontrol (örneğin TCKN) yalnızca dolu alanda çalışır.
- Yükseklik `Label`, `HelperText`, `HelpLine` ve `Compact` ayarlarına göre otomatik hesaplanır; `Height` atamanız yok sayılır, yalnızca `Width` ve konum verin.
- Kutu DPI değişimine uyar; tema değişince renkler kendiliğinden güncellenir.

---

## OndaTextBox

Türe göre tuş süzgeci, otomatik biçimlendirme ve doğrulama yapan giriş kutusu. `Kind` ile metin, parola, sayı, tutar, T.C. kimlik no, vergi no, IBAN, telefon ve e-posta alanları tek bileşenle kurulur.

### Hızlı başlangıç

```csharp
using Onda;

var tc = new OndaTextBox
{
    Label = "T.C. kimlik no", Kind = OndaInputKind.Tckn,
    HelperText = "11 hane, algoritmayla doğrulanır",
};
var iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban };
var tutar = new OndaTextBox { Label = "Kredi limiti", Kind = OndaInputKind.Money, Required = true };
var vade = new OndaTextBox { Label = "Vade", Kind = OndaInputKind.Integer, Suffix = "gün" };
var eposta = new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email };

tutar.Number = 125000m;               // odak çıkınca "125.000,00" görünür
decimal limit = tutar.Number ?? 0m;   // geçersizse null
string ibanKayit = iban.CleanText;    // boşluksuz, büyük harf: TR33...
```

### OndaInputKind türleri

| Tür | Tuş süzgeci | Odak çıkınca | Doğrulama |
|---|---|---|---|
| `Text` | Yok | Baştaki/sondaki boşluk kırpılır | Yok |
| `Password` | Yok | Dokunulmaz | Yok. Sağda göz düğmesi parolayı göster/gizle yapar. |
| `Integer` | Rakam ve başta `-` | Kırpılır | `long` olarak okunabilmeli: "Tam sayı girin." |
| `Decimal` | Rakam, tek ondalık ayırıcı, başta `-` | Kırpılır | Sayı olmalı: "Geçerli bir sayı girin." |
| `Money` | `Decimal` gibi; sağa hizalı, `Suffix` boşsa `₺` | `N2` biçimi (binlik ayırıcı, 2 hane) | `Decimal` gibi |
| `Tckn` | Rakam, en çok 11 karakter | Kırpılır | 11 hane, ilk hane 0 değil, kontrol basamakları |
| `Vkn` | Rakam, en çok 10 karakter | Kırpılır | 10 hane, GİB algoritması |
| `Iban` | Harf, rakam, boşluk (büyük harfe çevrilir), en çok 42 karakter | 4'lü gruplara bölünür | ISO 13616 mod-97; TR için 26 karakter |
| `Phone` | Rakam, boşluk, `(`, `)`, `+`, `-`, en çok 20 karakter | `0 (532) 123 45 67` biçimi (geçerliyse) | 10 hane, alan kodu 2-5 ile başlar |
| `Email` | Yok | Küçük harfe çevrilir | `ad@alanadi.uzanti` kalıbı |

Ondalık türlerde nokta ve virgül tuşları sistemin ondalık ayırıcısına çevrilir (nümerik tuş takımındaki nokta dahil). Geçersiz bir tuşa basılırsa sistem sesi çalar ve karakter girilmez. `Money` alanına odaklanınca binlik ayırıcılar kaldırılır, düzenlemesi kolay olur.

### Önemli özellikler

`OndaInputBase` özelliklerine ek olarak:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Kind` | `OndaInputKind` | `Text` | Giriş türü. Türe göre `Placeholder` (IBAN, telefon) ve `Icon` (telefon, e-posta) boşsa otomatik doldurulur. |
| `Number` | `decimal?` | | Sayısal türlerde değer; geçersizse `null`. Atayınca `Money` için `N2`, diğerleri için kültüre göre yazılır. |
| `CleanText` | `string` | | Kaydetmeye hazır değer: IBAN boşluksuz, telefon 10 hane, maskelide sabitsiz ham karakterler, diğerleri kırpılmış metin. |
| `Multiline` | `bool` | `false` | Çok satırlı metin (yalnız `Text` türünde). Bkz. [Çok satırlı metin](#çok-satırlı-metin). |
| `MinLines` | `int` | `3` | Çok satırlı kipte tercih edilen satır sayısı (başlangıç yüksekliği). |
| `ShowCounter` | `bool` | `false` | `MaxLength` verilmişse sağ altta `12/200` sayacı. |
| `Mask` | `string` | `""` | Giriş maskesi (yalnız `Text` türünde). Bkz. [Maske](#maske). |
| `MaskCompleted` | `bool` | | Maske etkinse zorunlu yerler dolu mu (maske yoksa `true`). |

### Çok satırlı metin

`Multiline = true` ile kutu açıklama/not alanına dönüşür: metin üstten başlar, uzun satırlar sarılır, gerektiğinde dikey kaydırma çubuğu çıkar (koyu temada koyu renkli). Yükseklik `MinLines` (varsayılan 3) satıra göre başlar, sonra `Height` ile serbestçe değiştirilebilir. Ek olarak `ShowCounter = true` ve `MaxLength` verilirse sağ altta `12/200` gibi sayaç görünür.

```csharp
var not = new OndaTextBox
{
    Label = "Açıklama", Multiline = true, MinLines = 4,
    MaxLength = 200, ShowCounter = true, Placeholder = "Kısa bir not yazın…",
};
```

`Multiline` yalnızca `Kind = Text` iken etkilidir; `Tckn`, `Iban`, `Money` gibi türlerde yok sayılır (`IsMultiline` gerçek durumu verir). Enter yeni satır ekler, Ctrl+Enter formun `AcceptButton` düğmesini tıklar.

### Maske

`Mask` ile belirli bir kalıpta yazdırılır (yalnızca `Kind = Text`). Yazarken sabit karakterler kendiliğinden eklenir, kalıba uymayan tuş yutulur, Backspace ve Delete sabitlerin üzerinden atlar, yapıştırılan metin kalıba süzülür.

| Karakter | Anlamı |
|---|---|
| `0` | Rakam (zorunlu) |
| `9` | Rakam (isteğe bağlı) |
| `L` | Harf, Türkçe harfler dahil; büyük harfe çevrilir (`i` → `İ`) |
| `A` | Harf veya rakam; harf büyütülür |
| `\` | Sonraki karakteri sabit yapar (`\0` gerçek bir 0 yazar) |
| diğerleri | Sabit karakter (boşluk, `-`, `/`, `(`, `)` ...) |

```csharp
var posta = new OndaTextBox { Label = "Posta kodu", Mask = "00000" };
var fatura = new OndaTextBox { Label = "Fatura no", Mask = "LLL-0000000" };
var tarih = new OndaTextBox { Label = "Tarih", Mask = "00.00.0000" };

tarih.Text = "12032024";      // "12.03.2024"
string ham = tarih.CleanText; // "12032024" (sabitler çıkarılır)
bool tamam = tarih.MaskCompleted; // zorunlu yerlerin hepsi dolu mu
```

Maske doluyken odak çıkınca ya da `ValidateInput()` çağrılınca, zorunlu yerler eksikse "Alanı eksiksiz doldurun." hatası gösterilir (`OndaStrings.MaskIncomplete`). Boş alan, `Required` değilse hata vermez. Maske mantığı arayüzden bağımsız `OndaMask` sınıfındadır (`Onda.Core`): `Apply`, `Strip`, `IsComplete`, `Replace`, `Backspace`; sunucu tarafında ya da başka arayüzlerde aynen kullanılabilir.

### Klavye

| Tuş | İşlev |
|---|---|
| Enter | Sonraki alana geçer (`EnterMovesNext` açıkken). Çok satırlı kutuda yeni satır ekler. |
| Ctrl+Enter | Çok satırlı kutuda formun `AcceptButton` düğmesini tıklar. |
| Göz düğmesi (parola) | Parolayı gösterir/gizler. |

### İpuçları

- Veritabanına her zaman `CleanText` ya da `Number` ile yazın; ekrandaki `Text` biçimlendirilmiş olabilir.
- `Integer` ve `Decimal` için en küçük/en büyük sınır yoktur. Sınır gerekiyorsa [`OndaNumericUpDown`](#ondanumericupdown) kullanın ya da `ValidateValue` olayına kural ekleyin.
- Hata metinleri `OndaStrings` içindedir; dili `OndaStrings.English()` ile ya da tek tek metni değiştirerek ayarlayabilirsiniz.
- Doğrulama kuralları arayüzden bağımsız olarak [`OndaRules`](#ondarules-ondacore) içindedir; sunucu tarafında aynı kuralı çalıştırabilirsiniz.

---

## OndaLookup

Aramalı, çok kolonlu açılır seçim kutusu. Yazdıkça bütün kolonlarda arar; ok tuşları ve Enter ile seçilir. Müşteri, ürün, cari, temsilci gibi uzun listeler için uygundur. Açılan liste arka planda bir `OndaGrid` kullanır.

### Hızlı başlangıç

```csharp
using Onda;

var sehir = new OndaLookup
{
    Label = "Şehir",
    DataSource = new List<string> { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya" },
    Placeholder = "Yazın: iz, ant…",
};

var temsilci = new OndaLookup
{
    Label = "Satış temsilcisi", Required = true,
    DisplayMember = "Name", ValueMember = "Code",
    PopupWidth = 560,
    HelperText = "Kod, ad veya bölgeyle arayın",
};
temsilci.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
temsilci.Columns.Add(new OndaGridColumn("Name", "Ad soyad", 170));
temsilci.Columns.Add(new OndaGridColumn("Region", "Bölge", 130));
temsilci.Columns.Add(new OndaGridColumn("Target", "Aylık hedef", 160, OndaColumnKind.Money));
temsilci.DataSource = temsilciler;   // List<Temsilci>

temsilci.SelectedValueChanged += (_, _) => Console.WriteLine(temsilci.SelectedValue);
```

### Önemli özellikler

`OndaInputBase` özelliklerine ek olarak:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DataSource` | `object?` | `null` | `List<T>`, dizi, `DataTable` vb. |
| `DisplayMember` | `string` | `""` | Kutuda görünecek özellik. Boşsa nesnenin `ToString()` değeri. |
| `ValueMember` | `string` | `""` | `SelectedValue` için okunacak özellik (örneğin `Id`). |
| `Columns` | `List<OndaGridColumn>` | boş | Açılır listede gösterilecek kolonlar. Boşsa yalnızca `DisplayMember` gösterilir. Birden fazla kolon varsa başlık satırı görünür. |
| `MaxVisibleRows` | `int` | `8` | Listede en çok görünen satır sayısı. |
| `PopupWidth` | `int` | `0` | Liste genişliği (mantıksal piksel); 0 otomatik. |
| `SelectedItem` | `object?` | `null` | Seçili nesne. Atamak seçimi değiştirir ve olayı tetikler. |
| `SelectedValue` | `object?` | `null` | `ValueMember` değeri (`ValueMember` boşsa nesnenin kendisi). Atayınca kaynakta eşleşen satır seçilir. |

`DisplayOf(object? item)` metodu bir nesnenin kutuda görünecek metnini verir.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `SelectedValueChanged` | Seçim değiştiğinde (kodla ya da kullanıcıyla). |

### Klavye

| Tuş | İşlev |
|---|---|
| Yazı yazmak | Listeyi açar ve bütün kolonlarda arar. |
| ↓ / Alt+↓ / F4 | Listeyi açar. |
| ↑ / ↓ | Satır seçer. |
| PageUp / PageDown | Bir sayfa atlar. |
| Enter | Vurgulu satırı seçer ve sonraki alana geçer. |
| Esc | Listeyi kapatır. |
| Tab | Vurgulu satırı alıp çıkar. |

### İpuçları

- Odaktan çıkarken yazılan metin bir kayıtla tam eşleşiyorsa o seçilir; eşleşme yoksa önceki seçime dönülür. Metni silip çıkmak seçimi kaldırır.
- `Required` alanında "seçim yok" boş sayılır.
- Kolon genişlikleri mantıksal pikseldir; DPI'a göre kendiliğinden ölçeklenir.
- Çok büyük listelerde `DataSource` olarak bellekteki bir koleksiyon verin; her yazışta arama bellekte yapılır.

---

## OndaComboBox

Yazılamayan, yalnızca seçilen açılır liste. `OndaLookup`'tan türediği için `DataSource`, `SelectedItem`, `SelectedValue` ve `SelectedValueChanged` aynıdır; kısa sabit listeler için `Items` yeterlidir.

### Hızlı başlangıç

```csharp
using Onda;

var grup = new OndaComboBox { Label = "Müşteri grubu", Required = true };
foreach (var g in new[] { "Perakende", "Toptan", "Bayi", "Kurumsal" })
    grup.Items.Add(g);
grup.SelectedItem = "Kurumsal";

grup.SelectedValueChanged += (_, _) =>
    Console.WriteLine($"Seçilen grup: {grup.SelectedItem}");
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `List<object>` | boş | Liste elemanları. Varsayılan `DataSource` bu listedir. |

Diğer üyeler için [OndaLookup](#ondalookup) ve [OndaInputBase](#ondainputbase-ortak-davranışlar) bölümlerine bakın.

### Klavye

| Tuş | İşlev |
|---|---|
| Harf | O harfle başlayan ilk elemana atlar. |
| ↓ / Alt+↓ / F4 | Listeyi açar. |
| Enter | Seçer ve sonraki alana geçer. |

### İpuçları

- Kutuya tıklamak listeyi açar/kapatır; imleç el işaretidir.
- Liste büyükse yazarak aramak istiyorsanız `OndaLookup` kullanın.

---

## OndaDatePicker

Türkçe takvimli tarih kutusu. Yazarak hızlı giriş (`5`, `5.3`, `05032026`, `b`), oklarla gün değiştirme ve açılır takvim sunar. Takvim pazartesiyle başlar.

### Hızlı başlangıç

```csharp
using Onda;

var kayit = new OndaDatePicker
{
    Label = "Kayıt tarihi",
    Required = true,
    MinDate = new DateTime(2020, 1, 1),
    MaxDate = DateTime.Today,
    HelperText = "İpucu: \"5\" yazın, bu ayın 5'i olur",
};
kayit.Value = DateTime.Today;

kayit.ValueChanged += (_, _) =>
    Console.WriteLine(kayit.Value?.ToString("dd.MM.yyyy"));
```

### Hızlı yazım kuralları

`OndaDatePicker.Parse(string)` statik metodu aynı kuralları kodda da kullanmanızı sağlar; çözülemezse `null` döner.

| Yazılan | Anlamı |
|---|---|
| `5` | Bu ayın 5'i (1-2 hane) |
| `0503` | 5 Mart, bu yıl (4 hane: gün + ay) |
| `050326` | 05.03.2026 (6 hane, yıl 2000 + yy) |
| `05032026` | 05.03.2026 (8 hane) |
| `5.3` veya `5/3` veya `5-3` | 5 Mart, bu yıl |
| `5.3.26` | 05.03.2026 |
| `b` (ya da `t`) | Bugün |

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `DateTime?` | `null` | Seçili tarih (saat 00:00). `MinDate`/`MaxDate` dışındaki değer sınıra çekilir. |
| `MinDate` | `DateTime?` | `null` | En erken tarih. |
| `MaxDate` | `DateTime?` | `null` | En geç tarih. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `ValueChanged` | `Value` değiştiğinde. |

### Klavye

| Tuş | İşlev |
|---|---|
| ↑ / ↓ | Takvim kapalıyken günü bir artırır / azaltır. |
| Alt+↓ / F4 | Takvimi açar. |
| ← → ↑ ↓ (takvim açıkken) | Gün / hafta seçer. |
| PageUp / PageDown | Önceki / sonraki ay. |
| Home / End | Ayın ilk / son günü. |
| Enter | Seçer, sonraki alana geçer. |
| Esc | Takvimi kapatır. |

### İpuçları

- Takvimde fare tekerleği ay değiştirir; alttaki "Bugün" satırı bugünü seçer.
- Kutuda yalnızca rakam, `.`, `/`, `-`, `b`, `t` karakterleri kabul edilir.
- Sınır dışı bir tarihi elle yazarsanız alan odaktan çıkınca "Tarih ... veya sonrası olmalı." hatası görünür.

---

## OndaDateRangePicker

Rapor ekranları için dönem seçici. Kutuda `01.11.2026 – 30.11.2026` biçiminde görünür. Açılır pencerede solda hazır aralıklar, sağda yan yana iki aylık takvim vardır.

![OndaDateRangePicker](images/range-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var donem = new OndaDateRangePicker
{
    Label = "Dönem",
    MinDate = DateTime.Today.AddYears(-2),
    MaxDate = DateTime.Today.AddMonths(1),
};
donem.SetPreset(OndaDateRangePreset.ThisMonth);

donem.RangeChanged += (_, _) =>
{
    if (donem.Start is not { } bas || donem.End is not { } bit) return;
    var satirlar = satislar.Where(x => x.Tarih >= bas && x.Tarih < bit.AddDays(1));
    // listeyi yenile...
};

// Hazır aralığı kendiniz hesaplamak için:
var (basla, bitir) = OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, DateTime.Today);
```

### Hazır aralıklar (`OndaDateRangePreset`)

`Today`, `Yesterday`, `ThisWeek`, `LastWeek`, `ThisMonth`, `LastMonth`, `Last7Days`, `Last30Days`, `ThisQuarter`, `ThisYear`, `LastYear` ve `Custom` (elle seçilmiş aralık).

- Hafta pazartesi başlar. Ay, çeyrek ve yıl bütün olarak alınır (bugün 15'i olsa da `ThisMonth` ayın son gününe kadardır).
- `Last7Days` bugün dahil son 7 günü, `Last30Days` son 30 günü verir.

### Önemli özellikler ve metotlar

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Start` | `DateTime?` | `null` | Başlangıç günü. |
| `End` | `DateTime?` | `null` | Bitiş günü (dahil). |
| `MinDate`, `MaxDate` | `DateTime?` | `null` | Sınırlar; seçim bu aralığa kırpılır. |
| `ShowPresets` | `bool` | `true` | Solda hazır aralıklar listesi gösterilsin mi. |
| `Preset` | `OndaDateRangePreset?` | | Seçili hazır aralık; elle seçildiyse `Custom`, aralık yoksa `null` (salt okunur). |
| `SetRange(start, end)` | metot | | İkisini birlikte ayarlar. Ters verilirse yer değiştirir; biri boşsa tek günlük aralık olur; sınırlara kırpılır. |
| `SetPreset(preset)` | metot | | Hazır aralığı bugüne göre uygular. `Custom` bir şey yapmaz. |
| `Compute(preset, today)` | statik | | Hazır aralığın başlangıç ve bitişini hesaplar. `Custom` için `ArgumentOutOfRangeException` atar. |
| `Detect(start, end, today)` | statik | | Aralık bir hazır aralıkla aynıysa onu, değilse `null` döner. |
| `ParseRange(text)` | statik | | Aralık yazısını çözer; çözülemezse `null`. |
| `PresetText(preset)` | statik | | Hazır aralığın listede görünen adı. |
| `ApplyText`, `PresetsLabel`, `CalendarLabel`, `StartLabel`, `EndLabel`, `InvalidRangeText` | `string` | `OndaStrings` | Açılır penceredeki ve hata mesajındaki metinler. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `RangeChanged` | Aralık değişince (seçimle, yazıyla ya da kodla). |

### Klavye

| Tuş | İşlev |
|---|---|
| Alt+↓ / F4 | Pencereyi açar. |
| Ok tuşları, PageUp/PageDown, Home/End (açıkken) | Takvimde gün değiştirir. |
| Enter (açıkken) | Odaktaki günü başlangıç, sonra bitiş olarak seçer; seçim tamamlandıktan sonra Enter aralığı uygular. |
| Ctrl+↑ / Ctrl+↓ (açıkken) | Hazır aralıklar listesinde gezinir. |
| Esc | Vazgeçer. |

### İpuçları

- Yazarak girebilirsiniz: `1.11-30.11` (bu yıl), `1.11.2026-30.11.2026`. Ayırıcı `–`, ` - ` ya da `-` olabilir. Tek tarih tek günlük aralık olur.
- Bitiş günü dahildir. Veritabanı sorgusunda `tarih < End.AddDays(1)` kullanmak saatli alanlarda doğru sonucu verir.
- Hazır aralıklar listesinde bir öğeye çift tıklamak aralığı hemen uygular.
- Hazır aralıklar aralığın tamamen `MinDate`/`MaxDate` dışında kaldığı durumda uygulanmaz.

---

## OndaTimePicker

Saat girişi. Hızlı yazım (`9`, `930`, `9:5`, `21.15`), imlecin bulunduğu kısmı oklarla değiştirme ve açılır saat listesi sunar.

![OndaTimePicker, OndaNumericUpDown](images/numtime-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var baslangic = new OndaTimePicker { Label = "Başlangıç saati", ListStep = 30, MinuteStep = 5 };
var bitis = new OndaTimePicker
{
    Label = "Bitiş saati",
    MinTime = new TimeSpan(6, 0, 0),
    MaxTime = new TimeSpan(23, 0, 0),
};
baslangic.Value = new TimeSpan(8, 30, 0);

baslangic.ValueChanged += (_, _) =>
{
    if (baslangic.Value is { } s && bitis.Value is { } e)
        Console.WriteLine($"Süre: {(e - s).TotalHours:0.#} saat");
};
```

### Hızlı yazım kuralları

`OndaTimePicker.TryParse(string, out TimeSpan)` bu kuralları kodda da kullanır. Saat 0-23, dakika ve saniye 0-59 olmalıdır.

| Yazılan | Anlamı |
|---|---|
| `9` | 09:00 |
| `930` | 09:30 |
| `0930` | 09:30 |
| `9:5` | 09:05 |
| `21.15` | 21:15 |
| `14:30:15` | 14:30:15 |

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `TimeSpan?` | `null` | Seçili saat (gün içi süre). |
| `MinTime` | `TimeSpan` | `00:00:00` | En erken saat. |
| `MaxTime` | `TimeSpan` | `23:59:59` | En geç saat. |
| `MinuteStep` | `int` | `5` | ↑/↓ ile dakika adımı (1-60). |
| `ListStep` | `int` | `30` | Açılır saat listesinin aralığı, dakika (1-720). |
| `ShowSeconds` | `bool` | `false` | Saniye kısmı da gösterilir. |
| `InvalidTimeText`, `TimeRangeFormat`, `NoMatchText` | `string` | `OndaStrings` | Hata ve boş liste metinleri. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `ValueChanged` | Değer değişince: odak çıkınca, Enter, liste ya da ↑/↓ ile. Yazarken tetiklenmez. |

### Klavye

| Tuş | İşlev |
|---|---|
| ↑ / ↓ | İmlecin bulunduğu kısmı (saat ±1, dakika ±`MinuteStep`, saniye ±1) değiştirir. Boşken ilk basış şimdiki saati yazar. |
| Alt+↓ / F4 | Saat listesini açar. |
| Enter | Yazılan saati uygular, sonraki alana geçer. |
| Esc | Listeyi kapatır. |

### İpuçları

- Tam gün aralığında (varsayılan) ↑ gece yarısını sarar: 23:55 → 00:00. `MinTime`/`MaxTime` kısıtlıysa sınırda durur.
- Gece yarısını geçen vardiyada bitiş başlangıçtan küçük olabilir; farkı hesaplarken `span <= TimeSpan.Zero` ise 24 saat ekleyin.
- Liste yazdıkça süzülür: `9:3` yazınca 09:30 öne çıkar.

---

## OndaNumericUpDown

Sayı girişi. Sağda ▲▼ düğmeleri vardır; basılı tutunca hızlanır. Tutar, adet, süre gibi sınırlı sayılar için uygundur.

### Hızlı başlangıç

```csharp
using Onda;

var mola = new OndaNumericUpDown
{
    Label = "Mola", Suffix = "dk", Minimum = 0, Maximum = 120, Increment = 15,
};
var ucret = new OndaNumericUpDown
{
    Label = "Saatlik ücret", Suffix = "₺",
    DecimalPlaces = 2, Minimum = 0, Maximum = 10000, Increment = 5,
};
mola.Value = 45;
ucret.Value = 185.5m;

ucret.ValueChanged += (_, _) =>
    Console.WriteLine($"Yeni ücret: {ucret.Value:N2}");
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `decimal?` | `0` | Değer. `AllowEmpty` kapalıyken `null` atanırsa `Minimum` olur. |
| `Minimum` | `decimal` | `0` | En küçük değer. |
| `Maximum` | `decimal` | `1000000` | En büyük değer. |
| `Increment` | `decimal` | `1` | Ok tuşu ve düğme adımı. |
| `DecimalPlaces` | `int` | `0` | Ondalık hane sayısı (0-10). |
| `ThousandsSeparator` | `bool` | `true` | Odakta değilken binlik ayırıcı gösterir (1.250,50). |
| `AllowEmpty` | `bool` | `false` | Açıksa alan boş bırakılabilir (`Value` null). |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `ValueChanged` | Değer değişince. Yazarken geçerli ve aralık içi bir sayıya ulaşılınca da tetiklenir; sınıra sıkıştırma odak çıkınca yapılır. |

### Klavye ve fare

| Tuş | İşlev |
|---|---|
| ↑ / ↓ | `Increment` kadar artırır / azaltır. |
| PageUp / PageDown | `Increment` × 10. |
| Home / End | `Minimum` / `Maximum`. |
| Fare tekerleği | Odaktayken `Increment` kadar değiştirir. |
| ▲▼ düğmeleri | Tıklayınca bir adım; basılı tutunca hızlanarak tekrarlar. |
| Enter | Yazılanı uygular, sonraki alana geçer. |

### İpuçları

- Eksi işareti yalnızca `Minimum` sıfırdan küçükse yazılabilir.
- Ondalık hane sayısını aşan rakam girilmez; ondalık ayırıcı nokta ya da virgülle yazılabilir.
- Odak çıkınca değer `DecimalPlaces`'e yuvarlanır ve `Minimum`/`Maximum` arasına sıkıştırılır.
- Salt okunur ya da devre dışı iken düğmeler çalışmaz.

---

## OndaTagBox ve OndaTag

Etiket ve çip girişi. Çipler satır satır sarılır, yazdıkça öneri listesi açılır, Enter ya da virgül yeni etiket oluşturur, çipler sürüklenerek yeniden sıralanır. Müşteri grubu, ürün özelliği, e-posta alıcısı gibi çoklu değerler için kullanılır.

![OndaTagBox](images/tagbox-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

// Renkli öneriler ve başlangıç etiketleri
var gruplar = new OndaTagBox { MaxLines = 3, AutoColor = true };
string[] ad = { "VIP", "Toptan", "Perakende", "Bayi", "Kurumsal", "İzmir", "İstanbul" };
for (int i = 0; i < ad.Length; i++)
    gruplar.Suggestions.Add(new OndaTag(ad[i], OndaTag.PaletteColor(i)));
gruplar.Items.Add("VIP", OndaTag.PaletteColor(0));
gruplar.Items.Add("İzmir", OndaTag.PaletteColor(5));

// En çok 6 özellik, yalnızca listeden seçim
var ozellik = new OndaTagBox { MaxTags = 6, AllowCustom = false, Placeholder = "Özellik ekle…" };
ozellik.AddSuggestions(new[] { "Paslanmaz", "Galvaniz", "304 kalite", "TSE belgeli" });
ozellik.SetTags(new[] { "Paslanmaz", "304 kalite" });

// E-posta alıcıları: geçersiz adres kırmızı çıkar
var alicilar = new OndaTagBox { Placeholder = "Alıcı ekle…" };
alicilar.TagValidator = OndaRules.Email;
alicilar.SetTags(new[] { "muhasebe@egeyapi.example", "satinalma@egeyapi" });
alicilar.TagsChanged += (_, _) =>
{
    bool tamam = !alicilar.HasInvalidTags;
    gonderButonu.Enabled = tamam && alicilar.Items.Count > 0;
};
```

### OndaTag

| Üye | Tür | Açıklama |
|---|---|---|
| `new OndaTag(text, color = default)` | kurucu | Etiket oluşturur. Renk verilmezse nokta çizilmez. |
| `Text` | `string` | Görünen metin. |
| `Color` | `Color` | Renk noktası ve çip tonu. |
| `HasColor` | `bool` | Renk verilmiş mi. |
| `Tag` | `object?` | Kendi verinizi (örneğin cari kodu) taşımak için. |
| `OndaTag.Palette` | `IReadOnlyList<Color>` | Hazır 8 kategori rengi (açık ve koyu temada okunur). |
| `OndaTag.PaletteColor(int index)` | metot | Palette sırayla (döngüyle) renk verir. |

### Önemli özellikler ve metotlar

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `OndaTagCollection` | boş | Etiket nesneleri. `Items.Add(text, color)` ya da `Items.Add(tag)` animasyonla ekler. |
| `Tags` | `IList<string>` | | Etiket metinlerinin canlı görünümü. `Add` `AddTag` kurallarına uyar. |
| `Suggestions` | `List<OndaTag>` | boş | Yazarken önerilecek etiketler (renkleri çipe geçer). |
| `Placeholder` | `string` | `Etiket ekle…` | Boşken görünen yazı. |
| `ReadOnly` | `bool` | `false` | Çipler silinemez ve sürüklenemez, yazı girilemez. |
| `AllowCustom` | `bool` | `true` | Listede olmayan metin de yeni etiket olabilir ("“xyz” oluştur" satırı). Kapalıysa yalnızca önerilerden seçilir. |
| `AutoColor` | `bool` | `false` | Yeni etiketlere metinden türetilen sabit palet rengi verir. |
| `MaxTags` | `int` | `0` | En çok etiket sayısı (0 sınırsız). Dolunca ipucu gösterilir. |
| `MaxLines` | `int` | `4` | Kutu bu satıra kadar büyür, sonrası kaydırılır (1-20). |
| `AllowReorder` | `bool` | `true` | Çipleri sürükleyerek sıralamaya izin verir. |
| `MaxSuggestionRows` | `int` | `7` | Öneri listesinde en çok görünen satır (1-20). |
| `TagValidator` | `Func<string,bool>?` | `null` | `false` dönen çipler kırmızı kenarlıkla çizilir. |
| `HasInvalidTags` | `bool` | | Reddedilen çip var mı (salt okunur). |
| `InputText` | `string` | `""` | Henüz çipe dönmemiş yazı. |
| `AddTag(text, color)` | `bool` | | Etiket ekler. Boşsa, yineleniyorsa (çip kısa süre yanıp söner), `MaxTags` doluysa ya da `TagAdding` iptal ederse eklenmez. |
| `RemoveTag(text)` | `bool` | | Metni eşleşen etiketi kaldırır. |
| `SetTags(IEnumerable<string>)` | metot | | Bütün etiketleri değiştirir; yineleyenler atlanır. |
| `AddSuggestions(IEnumerable<string>)` | metot | | Düz metin önerileri ekler. |
| `ClearTags()` | metot | | Hepsini siler. |
| `FocusInput()` | metot | | Yazı alanına odaklanır. |
| `CreateText`, `NoMatchText`, `MaxReachedText`, `RemoveText`, `ListName`, `InputName` | `string` | `OndaStrings` | Arayüz ve erişilebilirlik metinleri. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `TagsChanged` | Etiket eklendiğinde, silindiğinde ya da sırası değiştiğinde. |
| `TagAdding` | Etiket eklenmeden önce. `OndaTagAddingEventArgs` iptal edilebilir (`Cancel`); `Text` ve `Color` değiştirilebilir. |

`TagAdding` ile metni düzeltme örneği:

```csharp
alicilar.TagAdding += (_, e) =>
{
    e.Text = e.Text.ToLowerInvariant();
    if (e.Text.EndsWith("@spam.example")) e.Cancel = true;
};
```

### Klavye

| Tuş | İşlev |
|---|---|
| Enter | Öneri listesindeki satırı seçer; liste yoksa yazılanı etikete çevirir. |
| `,` `;` | Yazılanı etikete çevirir. Yapıştırılan metin de bu ayraçlarla ve satır sonlarıyla parçalanır. |
| ↓ | Öneri listesini açar / aşağı iner. |
| ↑, PageUp, PageDown | Öneri listesinde gezinir. |
| Backspace (kutu boşken) | Son çipi seçer; tekrar basınca siler. |
| ← / → | Çipler arasında gezinir. |
| Delete | Seçili çipi siler. |
| Ctrl+Shift+← / → | Seçili çipi sola / sağa taşır. |
| Esc | Listeyi kapatır, sürüklemeyi iptal eder, çip seçimini kaldırır. |

### İpuçları

- Kutudan çıkınca yazılmış ama çipe dönmemiş metin otomatik etikete çevrilir.
- Aynı metin (büyük/küçük harf ve Türkçe karakter farkı gözetilmeden) iki kez eklenemez.
- `TagValidator` yalnızca çizimi etkiler; geçersiz çipler yine eklenir. Kaydetmeden önce `HasInvalidTags` ile denetleyin.
- Kutunun yüksekliği içeriğe göre otomatik hesaplanır; yalnızca genişlik ve konum verin, yükseklik değişince alttaki alanları yeniden dizin (`TagsChanged`).

---

## OndaSwitch, OndaCheckBox ve OndaRadio

Aynı tabandan (`OndaCheckableControl`) türeyen üç seçim kontrolü: animasyonlu açma/kapama anahtarı, yuvarlak köşeli onay kutusu ve tek seçimli seçenek düğmesi.

### Hızlı başlangıç

```csharp
using Onda;

var aktif = new OndaSwitch { Text = "Aktif müşteri", Checked = true };
var efatura = new OndaSwitch { Text = "E-fatura mükellefi" };

var sms = new OndaCheckBox { Text = "SMS ile bilgilendirme", Checked = true };
var posta = new OndaCheckBox { Text = "E-posta ile bilgilendirme" };

// Aynı kapsayıcıdaki ve aynı GroupName'deki radiolardan yalnızca biri seçili olur
var tl = new OndaRadio { Text = "TL", GroupName = "pb", Checked = true };
var usd = new OndaRadio { Text = "USD", GroupName = "pb" };
var eur = new OndaRadio { Text = "EUR", GroupName = "pb" };

aktif.CheckedChanged += (_, _) => durumEtiketi.Text = aktif.Checked ? "Aktif" : "Pasif";
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Checked` | `bool` | `false` | İşaretli mi. Anahtarda açık/kapalı. |
| `Text` | `string` | `""` | Göstergenin sağındaki yazı. |
| `GroupName` | `string` | `""` | Yalnızca `OndaRadio`: aynı kapsayıcıdaki aynı adlı radiolar birbirini temizler. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `CheckedChanged` | `Checked` değiştiğinde (tıklama, Space ya da kod). |

### Klavye

| Tuş | İşlev |
|---|---|
| Space | Ters çevirir (`OndaRadio` seçer). |
| Tab | Sonraki kontrole geçer. |

### İpuçları

- Radiolar yalnızca aynı `Parent` altında gruplanır; farklı kartlarda aynı `GroupName` birbirini etkilemez.
- `OndaRadio` tıklanınca yalnızca seçer; seçimi kaldırmak için gruptaki başka bir radyoyu seçin.
- Anahtar anında etki eden ayarlar için (bildirimler gibi), onay kutusu formla birlikte kaydedilen seçenekler için uygundur.
- Odak halkası yalnızca klavyeyle odaklanınca görünür.

---

## OndaSegmented

Kayan göstergeli segment seçici. İki-beş seçenekli görünüm ve süzgeç seçimleri için uygundur (Tümü | Aktif | Pasif). Seçim arasında gösterge yumuşakça kayar.

### Hızlı başlangıç

```csharp
using Onda;

var donem = new OndaSegmented
{
    Items = new[] { "Günlük", "Haftalık", "Aylık" },
    SelectedIndex = 1,
};
donem.SelectedIndexChanged += (_, _) =>
    Console.WriteLine($"Seçilen: {donem.SelectedText}");
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `string[]` | `{ "Bir", "İki", "Üç" }` | Segment başlıkları. |
| `SelectedIndex` | `int` | `0` | Seçili segment. Aralık dışındaki değer sınıra çekilir. |
| `SelectedText` | `string?` | | Seçili segmentin metni (salt okunur). |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `SelectedIndexChanged` | Seçim değiştiğinde. |

### Klavye

| Tuş | İşlev |
|---|---|
| ← / → | Önceki / sonraki segment. |

### İpuçları

- Bütün segmentler eşit genişliktedir; uzun başlıklar için kontrolü genişletin.
- Çok sayıda seçenek ya da sayfa içeriği değiştiren sekmeler için `OndaTabs` daha uygundur.

---

## OndaRating

Yıldız puanlama. Yarım yıldız, üzerine gelince önizleme, klavyeyle puan verme ve salt okunur gösterim sunar. Tedarikçi değerlendirme, memnuniyet puanı gibi alanlarda kullanılır.

![OndaRating](images/prims-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var puan = new OndaRating
{
    Value = 4.5f,
    AllowHalf = true,
    ShowValue = true,
    AccessibleName = "Tedarikçi puanı",
};
puan.ValueChanged += (_, _) => Console.WriteLine($"Puan: {puan.Value}");

// Yalnızca gösterim
var ozet = new OndaRating { Value = 4.5f, AllowHalf = true, ReadOnly = true, StarSize = 16, ShowValue = true };
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `float` | `0` | Puan (0 ile `MaxStars` arası). Yarım yıldız kapalıysa tam sayıya yuvarlanır. |
| `MaxStars` | `int` | `5` | Yıldız sayısı (3-10). |
| `AllowHalf` | `bool` | `false` | 0,5'lik puanlara izin verir. |
| `ReadOnly` | `bool` | `false` | Yalnız gösterim: tıklama, hover ve odak yok. |
| `AllowClear` | `bool` | `true` | Seçili puana yeniden tıklayınca puan sıfırlanır. |
| `StarSize` | `int` | `22` | Yıldız boyutu (mantıksal piksel, 10-64). |
| `ShowValue` | `bool` | `false` | Yıldızların sağında sayısal puanı ("4,5") gösterir. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `ValueChanged` | Puan değiştiğinde. |

### Klavye

| Tuş | İşlev |
|---|---|
| → / ↑ | Puanı bir adım artırır (yarım yıldız açıksa 0,5). |
| ← / ↓ | Bir adım azaltır. |
| Home / End | 0 / en yüksek puan. |
| 0-9 (ana tuşlar ve nümerik tuş takımı) | Puanı doğrudan ayarlar. |

### İpuçları

- Kontrolün boyutu yıldız sayısı, `StarSize` ve `ShowValue` ayarlarından hesaplanır; `Size` atamak gerekmez.
- Yarım yıldızda yıldızın sol yarısı 0,5, sağ yarısı tam puan verir.
- Puan metni her zaman Türkçe ondalık ayırıcıyla (`4,5`) yazılır.

---

## OndaFileDrop

Sürükle-bırak dosya alanı: kesikli kenarlı bırakma bölgesi ve altında eklenen dosyaların listesi. Alana tıklamak ya da Enter/Space dosya seçme penceresini açar. Dosya türü, boyut ve adet kuralları yerleşiktir.

![OndaFileDrop](images/docs-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var belgeler = new OndaFileDrop
{
    AllowedExtensions = new[] { "pdf", "jpg", "png", "xlsx" },
    MaxFileSize = 10L * 1024 * 1024,   // dosya başına 10 MB
    MaxFiles = 5,
    Multiple = true,
    Height = 230,
};

belgeler.FileRejected += (_, e) =>
    OndaToast.Warning($"{e.Name}: {e.Message}", "Dosya eklenmedi");

kaydetButonu.Click += (_, _) =>
{
    foreach (string yol in belgeler.Files)
        BelgeDeposu.Ekle(musteriKodu, yol);
    belgeler.Clear();
};
```

### Önemli özellikler ve metotlar

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Files` | `IReadOnlyList<string>` | boş | Eklenen dosyaların tam yolları. |
| `AllowedExtensions` | `string[]` | boş | İzin verilen uzantılar (`".pdf"`, `"pdf"` ya da `"*.pdf"`); boşsa hepsi. |
| `MaxFileSize` | `long` | 10 MB | Dosya başına en büyük boyut (bayt); 0 sınırsız. |
| `MaxFiles` | `int` | `0` | En çok dosya sayısı; 0 sınırsız. |
| `Multiple` | `bool` | `true` | `false` ise yeni dosya eskisinin yerine geçer. |
| `AddFiles(IEnumerable<string>)` | metot | | Dosyaları doğrulayarak ekler. Klasörler ve bulunamayanlar reddedilir. |
| `RemoveFile(string path)` | `bool` | | Listeden bir dosyayı kaldırır. |
| `Clear()` | metot | | Hepsini kaldırır. |
| `BrowseFiles()` | metot | | Dosya seçme penceresini açar. |
| `DropText`, `PickText`, `MaxSizeText`, `DialogTitle`, `RemoveText`, `TypeRejectedText`, `TooLargeText`, `TooManyText`, `FolderRejectedText`, `NotFoundText` | `string` | `OndaStrings` | Arayüz ve hata metinleri (`TooLargeText` ve `TooManyText` içinde `{0}` sınırı gösterir). |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `FilesChanged` | Eklenen dosyalar değişince (ekleme, kaldırma, temizleme). |
| `FileRejected` | Dosya eklenmeyince. `OndaFileRejectedEventArgs`: `Name`, `Reason` (`Type`, `Size`, `Count`, `Folder`, `NotFound`), `Message`. |

### Klavye

| Tuş | İşlev |
|---|---|
| Enter / Space | Dosya seçme penceresini açar. |

### İpuçları

- Sürüklerken dosya kurallara uymuyorsa alan kırmızıya döner ve sebebi gösterilir; bırakılırsa `FileRejected` yine tetiklenir.
- Aynı yol ikinci kez eklenmez (sessizce atlanır).
- Kontrol dosyaları yalnızca listeler; yüklemeyi/kopyalamayı sizin kodunuz yapar.
- Dosya listesi alanın yüksekliğine göre kaydırılır; çok dosya bekliyorsanız `Height` değerini artırın.

---

## OndaRules (Onda.Core)

Türkiye'ye özgü doğrulama ve normalleştirme kuralları arayüzden bağımsızdır; `Onda.Core` paketindeki statik `OndaRules` sınıfında bulunur. `OndaTextBox` bu kuralları kullanır; aynı kurallar sunucu tarafında, Blazor formlarında ya da konsol uygulamalarında da çalışır. WinForms'taki `OndaValidate` aynı metotlara yönlendiren kısa yollar sunar.

### Hızlı başlangıç

```csharp
using Onda;

bool tcTamam = OndaRules.Tckn("10000000146");
bool vknTamam = OndaRules.Vkn(cari.VergiNo);   // 10 hane, GİB algoritması
bool ibanTamam = OndaRules.Iban("TR33 0006 1005 1978 6457 8413 26");

string telefon = OndaRules.FormatPhone("5321234567");   // 0 (532) 123 45 67
string sade = OndaRules.PhoneDigits("+90 532 123 45 67"); // 5321234567
string iban = OndaRules.FormatIban("tr330006100519786457841326"); // TR33 0006 1005 1978 6457 8413 26

if (!OndaRules.Email(model.Eposta))
    hatalar.Add("Geçerli bir e-posta adresi girin.");
```

### Metotlar

| Metot | Açıklama |
|---|---|
| `Digits(string?)` | Yalnız rakamları bırakır. |
| `Tckn(string?)` | T.C. kimlik no: 11 hane, ilk hane 0 olamaz, 10. ve 11. hane kontrol algoritması. |
| `Vkn(string?)` | Vergi kimlik no: 10 hane, GİB kontrol algoritması. |
| `CompactIban(string?)` | IBAN'ı boşluksuz ve büyük harfli yapar. |
| `Iban(string?)` | ISO 13616 mod-97 kontrolü; TR ile başlıyorsa 26 karakter olmalı. |
| `FormatIban(string?)` | IBAN'ı dörder karakterlik gruplara böler. |
| `PhoneDigits(string?)` | Telefonu 10 haneye indirger (başındaki `0` ya da `90` atılır). |
| `Phone(string?)` | Türkiye telefonu: 10 hane, alan kodu 2-5 ile başlar. |
| `FormatPhone(string?)` | `0 (532) 123 45 67` biçimi; geçersizse girdiye dokunmaz. |
| `Email(string?)` | `ad@alanadi.uzanti` kalıbı (uzantı en az 2 karakter). |

### İpuçları

- `null` ya da boş metin her kontrolde `false` döner; boş alanı geçerli saymak istiyorsanız önce kendiniz denetleyin.
- Doğrulama yalnızca biçim ve kontrol basamağını sınar; kişinin ya da şirketin gerçekten var olduğunu kanıtlamaz.
- Hata metinlerini ayrıca `OndaStrings` içinde bulursunuz (`InvalidTckn`, `InvalidVkn`, `InvalidIban`, `InvalidPhone`, `InvalidEmail`); varsayılan dil Türkçedir, `OndaStrings.English()` ile İngilizceye geçer.

---

## OndaAddressPicker, OndaAddress ve OndaTurkey

Türkiye adresi girişi: il (aramalı), ilçe (ile göre dolar), mahalle/semt, adres satırı ve posta kodu tek kontrolde. Seçili ilin ilçeleri otomatik gelir; posta kodu seçili ille uyuşmalıdır. `OndaAddress` adresi taşıyan veri sınıfı, `OndaTurkey` (Onda.Core) arayüzden bağımsız 81 il, 973 ilçe ve posta kodu kurallarıdır.

![OndaAddressPicker](images/address-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var sevk = new OndaAddressPicker
{
    Required = true,                           // il ve ilçe boş bırakılamaz
    AddressLayout = OndaAddressLayout.Compact, // il|ilçe, mahalle|posta kodu
    Width = 480,
};
sevk.Value = new OndaAddress
{
    Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay",
    AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420",
};

// isteğe bağlı: mahalle önerileri
sevk.NeighborhoodProvider = (il, ilce) => MahalleDeposu.Getir(il, ilce);

sevk.AddressChanged += (_, _) => onizleme.Text = sevk.Value.ToString();

kaydetButonu.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;       // il, ilçe ve posta kodu denetlenir
    cari.Adres = sevk.Value;
};
```

### Önemli özellikler
`OndaAddressPicker`:

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `OndaAddress` | boş adres | Bütün alanlar tek nesne olarak. Atanınca alanlar topluca güncellenir, `AddressChanged` bir kez tetiklenir. |
| `Province` | `string` | `""` | İl adı. Listede olmayan değer il alanını boşaltır; il değişince ilçe temizlenir. |
| `District` | `string` | `""` | İlçe adı. Seçili ilin ilçesi değilse yok sayılır. |
| `Neighborhood` | `string` | `""` | Mahalle ya da semt (serbest metin). |
| `AddressLine` | `string` | `""` | Cadde, sokak, bina ve daire no (en çok 200 karakter). |
| `PostalCode` | `string` | `""` | 5 haneli posta kodu. |
| `ProvinceCode` | `int?` | — | Seçili ilin plaka kodu; il yoksa `null` (salt okunur). |
| `Required` | `bool` | `false` | İl ve ilçe zorunlu olur. |
| `ReadOnly` | `bool` | `false` | Alanlar değiştirilemez. |
| `ShowNeighborhood` | `bool` | `true` | Mahalle alanı görünsün mü. |
| `ShowPostalCode` | `bool` | `true` | Posta kodu alanı görünsün mü. |
| `AddressLayout` | `OndaAddressLayout` | `Stacked` | `Stacked`: tek sütun. `Compact`: il\|ilçe, mahalle\|posta kodu, altta adres satırı. `Inline`: il ve ilçe yan yana, diğerleri altta. Dar alanda iki sütunlu düzenler tek sütuna düşer. |
| `NeighborhoodProvider` | `Func<string, string, IEnumerable<string>>?` | `null` | (il, ilçe) verilince mahalle önerilerini döndürür. Alana odaklanınca çağrılır; listede olmayan yazı da kabul edilir. |

Kontrolün yüksekliğini düzen belirler; genişliği verin, yükseklik kendiliğinden ayarlanır.

`OndaAddress` (sınıf):

| Üye | Açıklama |
|---|---|
| `Province`, `District`, `Neighborhood`, `AddressLine`, `PostalCode` | `string`, varsayılan `""`. |
| `IsEmpty` | Bütün alanlar boş mu. |
| `ProvinceCode` | İl adından plaka kodu; bulunamazsa `null`. |
| `ToString()` | Tek satır adres: `Atatürk Bulvarı No: 12, Kızılay Mah., Çankaya / Ankara 06420`. Boş parçalar atlanır; mahalle adı zaten "Mah." ya da "Mahallesi" ile bitiyorsa ek eklenmez. |

`OndaTurkey` (statik, Onda.Core):

| Üye | Açıklama |
|---|---|
| `Provinces` | 81 il (`OndaProvince`: `Code`, `Name`), plaka sırasıyla. |
| `DistrictCount` | Toplam ilçe sayısı (973). |
| `Districts(int provinceCode)` / `Districts(string provinceName)` | İlin ilçeleri, Türkçe alfabe sırasıyla; bulunamazsa boş liste. |
| `FindProvince(string?)` | Adından il bulur. Harf ve büyük/küçük harf duyarsızdır (`istanbul`, `ISTANBUL`); `Afyon`, `Maraş`, `Antep`, `Urfa`, `İçel` gibi kısa adlar da tanınır. Bulunamazsa `null`. |
| `FindDistrict(int provinceCode, string?)` | İlçeyi harf duyarsız bulur ve doğru yazımını döndürür; yoksa `null`. |
| `IsValidPostalCode(string?, int? provinceCode = null)` | 5 hane ve ilk iki hane 01–81 mi; il verilirse ilkiyle uyuşmalı. |
| `ProvinceFromPostalCode(string?)` | İlk iki haneden ili verir. |

```csharp
var il = OndaTurkey.FindProvince("izmir");           // İzmir, Code = 35
var ilceler = OndaTurkey.Districts(il!.Code);
bool tamam = OndaTurkey.IsValidPostalCode("35220", il.Code);
```

### Olaylar
| Olay | Ne zaman |
|---|---|
| `AddressChanged` | Herhangi bir alan değişince. |

### İpuçları
- İl listesinde yazarak arayın (`izm`, `istanbul`). İl boşken 5 haneli posta kodu girilirse il kendiliğinden seçilir.
- Posta kodu seçili ille uyuşmuyorsa hata gösterilir ("Bu posta kodu … iline ait değil"). İl değişince dolu posta kodu yeniden denetlenir.
- İç alanlar Onda giriş alanları olduğundan `OndaValidate.All(...)` hepsini doğrular. `Required` yalnız il ve ilçeyi zorunlu yapar; adres satırı ve mahalle için kendi kuralınızı ekleyin.
- Alan başlıkları ve hata metinleri `OndaStrings` içindedir (`AddressProvince`, `AddressDistrict`, `AddressPostalInvalid`, `AddressPostalMismatchFormat` vb.); `OndaStrings.English()` ile İngilizceye geçer.

---

## OndaSignaturePad

Teslim fişi, servis formu ve sözleşme onayı için imza alanı. Fare ya da kalem hareketi yumuşatılır, çizgi hıza göre kalınlaşır (hızlı: ince, yavaş: kalın). İmza PNG, SVG ya da veritabanına yazılabilir kompakt metin olarak alınır.

![OndaSignaturePad](images/signature-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var imza = new OndaSignaturePad
{
    Required = true,
    Height = 176,
    Caption = "Mehmet Demir • 01.12.2026",
};
imza.SignatureChanged += (_, _) => onayButonu.Enabled = !imza.IsEmpty;

onayButonu.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;       // boşsa "Lütfen imzalayın."

    string kayit = imza.ToData();              // veritabanına yazın
    imza.SavePng(@"C:\Teslimler\FTR-001-imza.png");   // saydam, kırpılmış PNG
};

// kayıtlı imzayı salt okunur göstermek için
var gosterim = new OndaSignaturePad { ReadOnly = true };
gosterim.LoadData(teslim.ImzaVerisi);   // daha önce ToData() ile kaydedilen metin
```

### Önemli özellikler
| Özellik / metot | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Required` | `bool` | `false` | Boş bırakılamaz; `ValidateInput()` ve `OndaValidate.All` boşsa hata gösterir. |
| `ReadOnly` | `bool` | `false` | Çizilemez, düğmeler gizlenir (kayıtlı imzayı göstermek için). `OndaValidate.All` salt okunur alanı atlar. |
| `Caption` | `string` | `""` | Çizginin altındaki alt yazı. |
| `Hint` | `string` | `""` | Boşken ortada görünen ipucu; boşsa `OndaStrings.SignatureHint` ("Buraya imzalayın"). |
| `PenColor` | `Color` | boş | Kalem rengi; boşsa temanın metin rengi. |
| `ExportPenColor` | `Color` | koyu lacivert | PNG ve SVG çıktısındaki renk, temadan bağımsız. |
| `MinPenWidth` / `MaxPenWidth` | `float` | `1.1` / `3.4` | En ince ve en kalın kalem (mantıksal piksel). |
| `IsEmpty`, `CanUndo` | `bool` | — | Hiç vuruş yok mu; geri alınacak bir şey var mı. |
| `Strokes` | `IReadOnlyList<OndaSignatureStroke>` | — | Vuruşlar. Her vuruş `Points` (`OndaInkPoint`: `X`, `Y`, `T` ms) taşır; koordinatlar mantıksaldır. |
| `HasError`, `ErrorText` | — | — | Gösterilen hata durumu. |
| `Clear()` | metot | | İmzayı siler; hemen ardından `Undo()` geri getirir. |
| `Undo()` | `bool` | | Son vuruşu ya da az önce yapılan temizlemeyi geri alır. |
| `ValidateInput()` | `bool` | | Zorunluysa ve boşsa hata gösterir. |
| `SetError(string?)` | metot | | Hatayı elle gösterir; boş metin kaldırır. |
| `ToImage(width, height, transparent = true, trim = true)` | `Bitmap` | | İmzayı bitmap yapar. `trim` imzayı kırpıp kenar boşluğuyla ortalar. Bitmap'i çağıran yok eder. |
| `SavePng(path, width = 600, height = 240)` | metot | | Saydam, kırpılmış PNG kaydeder. |
| `ToSvg()` | `string` | | Hıza göre değişen kalınlığı koruyan SVG. |
| `ToData()` / `LoadData(string?)` | `string` / metot | | Kompakt metin (`OSG1.` ile başlar; imza boşsa boş metin). Boş metin yüklemek imzayı siler; bozuk veride `FormatException`. |
| `LoadStrokes(strokes, width, height)` | metot | | Vuruşları dışarıdan yükler (imza tableti gibi). Koordinatlar `width` × `height` mantıksal alanına göredir; imza kontrole orantılı sığdırılır. |

Dış kaynaktan vuruş yüklemek:

```csharp
var noktalar = new[] { new OndaInkPoint(10, 40, 0), new OndaInkPoint(60, 20, 80), new OndaInkPoint(120, 50, 160) };
imza.LoadStrokes(new[] { new OndaSignatureStroke(noktalar) }, 300, 120);
```

### Olaylar
| Olay | Ne zaman |
|---|---|
| `SignatureChanged` | İmza değişince (vuruş bitti, geri alındı, temizlendi, veri yüklendi). |
| `StrokeCompleted` | Bir vuruş bitince (`e.Stroke`). |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+Z` | Geri alır. |
| `Delete` / `Backspace` | İmzayı siler. |

### İpuçları
- Sağ üstteki "Geri al" ve "Temizle" düğmeleri imza varken çıkar; ilk imza boşken görünmez.
- Veritabanına PNG yerine `ToData()` metnini yazarsanız imza her DPI ve boyutta orantılı yeniden çizilir; PNG ve SVG'yi yalnız belgeye yerleştirmek için üretin.
- Çıktı rengi temadan bağımsızdır (`ExportPenColor`); koyu temada çizilen imza belgede koyu lacivert çıkar.
- Zorunlu imza için `Required = true` verip kaydederken `OndaValidate.All(this)` çağırın; imza yoksa alan kırmızıya döner ve odak ona gider. Yeni vuruş hatayı temizler.

---

[← Kılavuz ana sayfası](README.md)

---

## OndaMentionBox

Kayıtların altındaki yorum akışı için etiketlemeli metin kutusu. `@` yazınca kişi, `#` yazınca kayıt önerileri açılır; seçilen etiket bir çipe dönüşür ve Backspace ile tek hamlede silinir. Metin, etiketleri koruyan bir biçimde (markup) saklanır; böylece etiketlenen kişiye bildirim gönderebilir, kayda bağlantı verebilirsiniz.

![OndaMentionBox](images/mention-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var yorum = new OndaMentionBox { Placeholder = "Yorum yazın, @ ile kişi etiketleyin", MaxLength = 400 };
yorum.AddSource('@', personeller.Select(p => new OndaMentionItem(p.Id, p.AdSoyad, p.Unvan)));
yorum.AddSource('#', aranan => siparisServisi.Ara(aranan, 8)          // yazdıkça sorgulanan kaynak
    .Select(s => new OndaMentionItem(s.Id, s.No, s.Musteri)));

yorum.Submit += (_, e) =>      // Ctrl+Enter ya da Gönder düğmesi
{
    db.Yorumlar.Add(new Yorum { Metin = e.Markup, Duz = e.PlainText });
    foreach (var m in e.Mentions.Where(m => m.Trigger == '@'))
        bildirim.Gonder(m.Id, $"{oturum.Ad} sizi bir yorumda etiketledi");
    yorum.Clear();
};

// kayıtlı yorumu düzenlemek için
yorum.FromMarkup(kayit.Metin);   // "@[Mehmet Aydın](u:u17) fatura #[FTR-2026-004218](r:FTR-004218) için…"
```

### Önemli özellikler
| Özellik / metot | Açıklama |
|---|---|
| `AddSource(trigger, items)` / `AddSource(trigger, search)` | Bir tetik karakteri için sabit liste ya da yazılan metne göre öneri döndüren işlev. Türkçe duyarsız arar ("ibrahim" → İbrahim). |
| `ToMarkup()` / `FromMarkup(text)` | Etiketleri koruyan saklama biçimi. |
| `PlainText`, `Mentions` | Düz metin ve etiket listesi (`Trigger`, `Id`, `Display`). |
| `Placeholder`, `MaxLength`, `ShowCounter` | Boşken görünen ipucu, karakter sınırı ve sayaç. |
| `ShowSendButton`, `SendText` | Gönder düğmesi ve metni. |
| `SuggestionRows` | Öneri listesinde görünen satır (3–10). |
| `Required`, `ReadOnly` | `OndaValidate.All` ile doğrulanır. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `Submit` | Ctrl+Enter ya da Gönder. `e.Markup`, `e.PlainText`, `e.Mentions`. |
| `MentionAdded` | Bir etiket eklenince. |

### Klavye
| Tuş | İşlev |
|---|---|
| `@`, `#` | Önerileri açar |
| ↑ ↓, Enter / Tab, Esc | Önerilerde gezinir, seçer, kapatır |
| Enter | Yeni satır |
| Ctrl+Enter | Gönderir |
| Backspace | Çipi bütün olarak siler |
| Ctrl+Z / Ctrl+Y | Geri al / yinele |

---

## OndaColorPicker

Renk giriş alanı: kutuda renk örneği ve hex kodu görünür, kodu doğrudan yazabilirsiniz (`#2563EB`, `2563EB`, `#26E`). Açılır panelde doygunluk/parlaklık karesi, ton ve saydamlık çubukları, hex/RGB/HSL girişleri, hazır palet, son kullanılan renkler ve ekrandan renk alan damlalık vardır. Etiket renkleri, kategori renkleri ve tema ayarları için.

![OndaColorPicker](images/color-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var renk = new OndaColorPicker
{
    Label = "Etiket rengi",
    Value = Color.FromArgb(37, 99, 235),
    HelperText = "Kutuya #hex yazabilir ya da paneli açabilirsiniz.",
};
renk.ValueChanged += (_, _) => onizleme.BackColor = renk.Value;

var zemin = new OndaColorPicker { Label = "Arka plan", AllowAlpha = true };   // saydamlık çubuğu
var kurumsal = new OndaColorPicker { Label = "Kurumsal renk" };
kurumsal.CustomColors = new[] { Color.FromArgb(0, 82, 147), Color.FromArgb(230, 0, 18), Color.FromArgb(255, 184, 28) };
```

### Önemli özellikler
| Özellik / metot | Açıklama |
|---|---|
| `Value` | Seçili renk. |
| `AllowAlpha` | Saydamlık çubuğu ve 8 haneli hex (`#RRGGBBAA`). |
| `CustomColors` | Panelde hazır paletin üstünde gösterilen kendi renkleriniz. |
| `OndaColorPicker.RecentColors`, `ClearRecentColors()` | Uygulama genelinde son seçilen renkler. |
| `ValueChanged` | Renk değişince. |

Diğer giriş alanları gibi `Label`, `HelperText`, `Required` ve doğrulama davranışı [OndaInputBase](#ondainputbase-ortak-davranışlar) ile aynıdır. Geçersiz hex yazılırsa alan hata gösterir.

