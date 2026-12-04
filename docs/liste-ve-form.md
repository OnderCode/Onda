# Hazır liste ve kayıt formu

Bir kayıt listesi (müşteri, ürün, cari) için tekrar eden iş hep aynıdır: arama kutusu, Yeni / Düzenle / Sil düğmeleri, tablo ve bir düzenleme penceresi. `OndaListView` ve `OndaEditForm<T>` bu iskeleti hazır verir; siz yalnız kolonları, alanları ve kaydetme kodunu yazarsınız. `OndaValidate` ise form genelinde doğrulama yapar.

İçindekiler:

- [OndaListView](#ondalistview)
- [OndaEditForm](#ondaeditform)
- [OndaValidate](#ondavalidate)

## OndaListView

Başlık, arama kutusu, Yeni / Düzenle / Sil (ve Pro'da Excel) düğmeleri ile altında bir [OndaGrid](tablo.md) içeren hazır liste ekranıdır. Çift tık ve `Enter` düzenleme olayını çağırır; silmeden önce onay sorulur. Kolonlar `Grid` özelliğinden tanımlanır.

![OndaListView ve OndaEditForm](images/crud-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var list = new OndaListView { Dock = DockStyle.Fill, Title = "Ürünler", ExcelFileName = "Urunler" };
var g = list.Grid;
g.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
g.Columns.Add(new OndaGridColumn("Name", "Ürün adı", 300) { Fill = true });
g.Columns.Add(new OndaGridColumn("Category", "Kategori", 130, OndaColumnKind.Badge));
g.Columns.Add(new OndaGridColumn("Price", "Birim fiyat", 140, OndaColumnKind.Money));
g.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number));

list.DataSource = products;                              // List<Product>
list.NewRequested += (_, _) => CreateProduct();
list.EditRequested += (_, e) => EditProduct((Product)e.Item);
list.DeleteRequested += (_, e) => products.Remove((Product)e.Item);   // onaydan sonra gelir
Controls.Add(list);
```

`DeleteRequested` olayı kaydı kaynaktan siler; ardından liste kendiliğinden `RefreshData()` yapar ve seçimi yakın bir satıra taşır. Yeni ve düzenle sonrasında listeyi yenilemek sizin işinizdir: `list.Grid.RefreshData(); list.SelectedItem = kayit;`

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Grid` | `OndaGrid` | - | Alttaki tablo; kolonları buradan tanımlayın. |
| `DataSource` | `object?` | `null` | Tablonun veri kaynağı kısayolu. |
| `SelectedItem` | `object?` | `null` | Seçili kayıt. |
| `Title` | `string` | `""` | Başlık; boşsa başlık satırı gösterilmez. |
| `SearchPlaceholder` | `string` | `OndaStrings.SearchPlaceholder` | Arama kutusu ipucu. |
| `ConfirmDelete` | `bool` | `true` | Silmeden önce onay sorar. |
| `DeleteMessage` | `string` | `OndaStrings.DeleteConfirm` | Silme onayı metni. |
| `DeleteTitle` | `string` | `OndaStrings.DeleteConfirmTitle` | Silme onayı başlığı. |
| `ExcelFileName` | `string` | `OndaStrings.ListFileName` ("Liste") | Excel dosyasının varsayılan adı (yalnız Pro). |
| `NewButton`, `EditButton`, `DeleteButton`, `SearchBox` | - | - | Metin ve davranış ayarı için iç kontrollere erişim. |

Yöntemler: `PerformNew()`, `PerformEdit()`, `PerformDelete()`. Kod tarafından düğmeye basılmış gibi olay çağırır; `PerformEdit` ve `PerformDelete` seçim yoksa bir şey yapmaz.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `NewRequested` | "Yeni" düğmesine ya da `Ctrl+N`'ye basılınca. |
| `EditRequested` | Çift tık, `Enter` ya da "Düzenle" ile; `OndaRowEventArgs` içinde `Item` ve `Index` gelir. |
| `DeleteRequested` | "Sil" ya da `Delete` ile, onay verildikten sonra. Kaydı kaynaktan kaldırmak olayı dinleyenin işidir. |

### Klavye

| Tuş | İşlev |
|---|---|
| `Ctrl+N` | Yeni kayıt. |
| `Enter` / çift tık | Seçili kaydı düzenle. |
| `Delete` | Seçili kaydı sil (tablo `AllowEdit` kapalıyken). |
| `Ctrl+E` | Excel'e aktar (yalnız Pro). |

### Excel (Onda Pro ile)

Onda Pro derlemesinde dördüncü bir "Excel" düğmesi görünür. Tablonun görünen satırlarını (filtre ve arama dahil) `.xlsx` olarak kaydeder ve başarı bildirimi gösterir. Açık çekirdek sürümde düğme gizlidir ve yerleşimde yer almaz.

### İpuçları

- `ConfirmDelete = false` yaparsanız silme onaysız çalışır; geri alınamayan işlemlerde onayı açık bırakın.
- `Title` boş bırakıldığında arama kutusu düğmelerle aynı satıra yerleşir; dar formlarda bu yerleşim yer kazandırır.
- Tablonun diğer özelliklerine (`AllowRowReorder`, `FrozenColumnCount`, `RowTint`) `list.Grid` üzerinden ulaşırsınız; ayrıntı için [Tablo](tablo.md) sayfasına bakın.
- Yerleşik düğme metinleri ve onay yazısı `OndaStrings` ile topluca çevrilir.

## OndaEditForm

`OndaEditForm<T>`, tek bir kaydı düzenleyen hazır pencere (`OndaForm`'dan türer): alanlar nesne özelliklerine `Bind` ile bağlanır, değişiklik izlenir, Kaydet'te doğrulanır ve değerler nesneye yazılır. Vazgeç'te nesneye dokunulmaz. Kayıt yeni değilse düzenlenen nesneye Kaydet'e kadar hiçbir şey yazılmadığı için, kullanıcı iptal ederse listede kısmi değişiklik kalmaz.

### Hızlı başlangıç

```csharp
using Onda;

bool EditProduct(Product p, bool isNew) =>
    OndaEditForm<Product>.Edit(FindForm(), p, isNew ? "Yeni ürün" : $"Ürün kartı  •  {p.Code}", f =>
    {
        var category = new OndaComboBox { Label = "Kategori", Required = true };
        foreach (var c in categories) category.Items.Add(c);

        f.AddRow(f.Bind(new OndaTextBox { Label = "Ürün adı", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
        f.AddRow(
            f.Bind(new OndaTextBox { Label = "Ürün kodu", ReadOnly = true }, x => x.Code, (x, v) => x.Code = v ?? ""),
            f.Bind(category, x => x.Category, (x, v) => x.Category = v ?? ""));
        f.AddRow(
            f.Bind(new OndaTextBox { Label = "Birim fiyat", Kind = OndaInputKind.Money, Required = true }, x => (decimal?)x.Price, (x, v) => x.Price = v ?? 0),
            f.Bind(new OndaTextBox { Label = "Stok", Kind = OndaInputKind.Integer, Suffix = "adet" }, x => (decimal?)x.Stock, (x, v) => x.Stock = (int)(v ?? 0)));
        f.AddRow(f.Bind(new OndaSwitch { Text = "Satışta" }, x => x.Active, (x, v) => x.Active = v));
    }, isNew);
```

`Edit(owner, item, title, build, isNew)` pencereyi kurup modal gösterir; Kaydet'e basıldıysa `true` döner. `build` içinde `Bind` ve `AddRow` çağrılır. Daha fazla denetim istiyorsanız `new OndaEditForm<T>(item, isNew)` ile kurup `ShowDialog` çağırabilirsiniz.

### Alan bağlama (Bind)

`Bind` kontrolü döndürür, böylece doğrudan `AddRow(...)` içinde kullanılır. Her kontrol türü için bir aşırı yükleme vardır:

| Kontrol | Okuma / yazma türü | Not |
|---|---|---|
| `OndaTextBox` | `Func<T, string?>` / `Action<T, string?>` | Yazılan değer `CleanText`'tir (maske ve ayraçlardan arındırılmış). |
| `OndaTextBox` (sayısal) | `Func<T, decimal?>` / `Action<T, decimal?>` | `Money`, `Decimal`, `Integer` türleri için; boş ya da geçersiz metin `null` olur. |
| `OndaDatePicker` | `DateTime?` | |
| `OndaCheckBox`, `OndaSwitch`, `OndaRadio` | `bool` | |
| `OndaComboBox`, `OndaLookup` | Seçili nesne (`SelectedItem`) | Değer türü bir sınıf olmalı. |

Bağlama anında değer nesneden okunur ve "ilk değer" olarak saklanır. Sayısal alan için özellik `int` ise okurken `(decimal?)x.Stock`, yazarken `(int)(v ?? 0)` dönüşümü yazın (yukarıdaki örnekte olduğu gibi).

### Satır düzeni

`AddRow(params Control[])` kontrolleri bir satıra eşit genişlikte yerleştirir. Pencere yüksekliği satırlara göre kendiliğinden ayarlanır (`AutoHeight`, varsayılan açık, ekran yüksekliğini aşmaz). `AddRow`'a verdiğiniz kontrol yalnızca `Bind`'lı olmak zorunda değildir: salt gösterim için bağsız kontrol de eklenebilir.

### Kirli izleme ve kaydedilmemiş değişiklik uyarısı

- `IsDirty`: bir alan bağlandığı andaki ilk değerinden farklıysa `true`.
- Başlığın sonuna değişiklik varken "•" eklenir.
- Kullanıcı değişiklik varken Vazgeç'e, kapatma düğmesine ya da `Esc`'ye basarsa `UnsavedMessage` ile onay sorulur (varsayılan "Kaydedilmemiş değişiklikler var. Çıkılsın mı?"). Evet derse pencere kapanır, nesneye hiçbir şey yazılmaz.
- `Reload()` alanları nesnenin güncel değerlerinden yeniden yükler ve kirli durumunu sıfırlar.

### Doğrulama ve kaydetme

Kaydet (`Ctrl+S`) şu sırayı izler:

1. `OndaValidate.All(this)` ile bütün alanlar doğrulanır; hatalı alan varsa hata bildirimi çıkar, ilk hatalı alana odaklanılır ve pencere açık kalır.
2. `Saving` olayı gelir. `e.Cancel = true` ile kaydı durdurabilirsiniz (örn. sunucuya yazarken hata olursa).
3. Alan değerleri nesneye yazılır ve pencere `DialogResult.OK` ile kapanır.

```csharp
using var f = new OndaEditForm<Customer>(customer, isNew: true) { Title = "Yeni müşteri" };
f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
f.AddRow(f.Bind(new OndaTextBox { Label = "VKN", Kind = OndaInputKind.Vkn }, x => x.TaxNo, (x, v) => x.TaxNo = v ?? ""));
f.Saving += (_, e) =>
{
    if (repository.Exists(customer.TaxNo)) { OndaToast.Warning("Bu VKN kayıtlı."); e.Cancel = true; }
};
if (f.ShowDialog(this) == DialogResult.OK)
    repository.Save(customer);
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Item` | `T` | - | Düzenlenen nesne; Kaydet'e kadar alanlar buna yazılmaz. |
| `IsNew` | `bool` | kurucudan | Yeni kayıt işareti (başlık/metinler için; mantığı değiştirmez). |
| `Title` | `string` | `""` | Pencere başlığı; değişiklik varken sonuna "•" eklenir. |
| `IsDirty` | `bool` | - | Bir alan ilk değerinden farklı mı. |
| `AutoHeight` | `bool` | `true` | Yüksekliği satırlara uydurur. |
| `UnsavedMessage` | `string` | `OndaStrings.UnsavedChanges` | Çıkış onayı metni. |
| `SaveButton` | `OndaButton` | - | Kaydet düğmesi (metin/kısayol ayarı için). |
| `DiscardButton` | `OndaButton` | - | Vazgeç düğmesi. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `Saving` | Doğrulama geçtikten sonra, değerler nesneye yazılmadan önce; `CancelEventArgs.Cancel` ile durdurulabilir. |

### Klavye

| Tuş | İşlev |
|---|---|
| `Ctrl+S` | Kaydet. |
| `Esc` | Kapat (değişiklik varsa onay sorar). |
| `Enter` | Sonraki alana geçer (`OndaInputBase.EnterMovesNext`, varsayılan açık). |

### İpuçları

- Düzenleme penceresi pencere boyutunu kilitler (`Resizable = false`); çok alanlı kartlarda `AddRow` ile iki sütuna bölün.
- Pencere açılırken odak, `ReadOnly` olmayan ilk giriş alanına verilir; kod gibi salt okunur alanlar bu yüzden atlanır.
- Nesneyi doğrudan değiştirmek yerine Kaydet'te yazdığı için, `List<T>` içindeki aynı nesneyi göstermek güvenlidir. Sonrasında listeyi `RefreshData()` ile yenilemeyi unutmayın.
- `Edit` yöntemi `using` ile pencereyi yok eder; elle kurarsanız `using var f = new ...` yazın.

## OndaFormLayout

`OndaFormLayout`, etiket + alan çiftlerini elle hizalamadan düzgün bir form ekranı kurar. Alanlar `Columns` kolona soldan sağa, yukarıdan aşağıya dizilir; genişlik `MinColumnWidth`'e (varsayılan 260) yetmezse kolon sayısı kendiliğinden azalır. Etiketler varsayılan olarak alanın solundadır ve aynı kolondaki bütün etiketler en uzun etiketin genişliğindedir (üst sınır `MaxLabelWidth`; sığmayan etiket üç nokta ile kısalır, üzerine gelince tam metin görünür). İçerik taşarsa panel dikey kaydırılır.

```csharp
var form = new OndaFormLayout { Columns = 2, Dock = DockStyle.Fill };

form.AddGroup("Kimlik");
form.AddField("Ad", new OndaTextBox(), required: true);
form.AddField("Soyad", new OndaTextBox(), required: true);
form.AddField("T.C. Kimlik No", new OndaTextBox { Kind = OndaInputKind.Tckn }, required: true, hint: "11 hane");
form.AddField("Doğum tarihi", new OndaDatePicker());

form.AddGroup("İletişim").Collapsible = true;
form.AddField("Telefon", new OndaTextBox { Kind = OndaInputKind.Phone });
form.AddField("E-posta", new OndaTextBox { Kind = OndaInputKind.Email });
form.AddField("Adres", new OndaTextBox(), span: 2);          // iki kolona yayılır

form.EndGroup();
form.AddSeparator();
form.AddButtons(new OndaButton { Text = "Kaydet" }, new OndaButton { Text = "Vazgeç", Kind = OndaButtonKind.Secondary });

if (!form.ValidateAll()) return;                               // hataları doldurur, ilk hatalıya odaklanır
```

Ekleme yöntemleri:

| Yöntem | Açıklama |
|---|---|
| `AddField(etiket, editör, span, required, hint)` | Etiketli alan. `span` kadar kolona yayılır; `required` etikete kırmızı `*` çizer ve editör bir giriş kontrolüyse onu da zorunlu yapar; `hint` alanın altına küçük soluk yazı koyar. `OndaFormItem` döner. |
| `AddGroup(başlık)` | Başlıklı, tam genişlikli grup (ince çizgi + başlık). Sonraki alanlar bu gruba girer; `EndGroup()` ya da yeni grup bunu bitirir. `Collapsible` açıksa başlığa tıklayınca grubun alanları daralır (`Collapsed`). |
| `AddSeparator()`, `AddSpacer()` | Tam genişlikli ince çizgi / boş aralık. |
| `AddRow(...)` | Kontrolleri tam genişlikli bir satıra eşit bölüşerek koyar. |
| `AddButtons(...)` | Kontrolleri (Kaydet/Vazgeç gibi) kendi genişliklerinde sağa yaslı koyar. |

`OndaFormItem` üzerinde `Visible` (false: alan yer kaplamaz, düzen yeniden akar), `Error` (alanın altında hata renginde yazılır; boş atayınca kalkar), `Hint`, `Span`, `Required` ve `Label` değiştirilebilir. Satır yüksekliğini en uzun alan belirler; yüksek bir alan (ör. çok satırlı not kutusu) satırı büyütür, yanındaki alanlar üste hizalanır.

`LabelPosition = OndaLabelPosition.Top` ile etiketler alanın üstüne geçer. Etikete tıklamak alana odak verir; sekme sırası ekleme sırasına göre kendiliğinden ayarlanır. `ContentPadding` iç kenar boşluğudur.

Notlar:

- Editör olarak verilen `OndaTextBox`, `OndaDatePicker`, `OndaLookup` gibi giriş kontrollerinin kendi `Label` değeri boşaltılır (etiketi yerleşim çizer). İpucu ve hata iletisi bu kontrollerin kendi alt satırında görünür; başka kontrollerde (ör. `OndaSwitch`) yerleşim alanın altına kendisi yazar.
- `ValidateAll()`, `OndaInputBase` türevleri ile `OndaMentionBox` editörlerini doğrular, hatalı olanların `Error` değerini doldurur, daralmış bir gruptaki ilk hatalı alan için grubu açar ve ona odaklanır. Hepsi geçerliyse `true` döner.

## OndaValidate

`OndaValidate`, hem Türkiye'ye özgü doğrulamaları (TCKN, VKN, IBAN, telefon, e-posta) hem de form genelinde doğrulamayı sunan statik sınıftır. Kuralların kendisi arayüzden bağımsız `OndaRules` içindedir (`Onda.Core`); `OndaValidate` bunlara aynı adlarla devreder.

### Form çapında doğrulama

`OndaValidate.All(root)`, kapsayıcının içindeki bütün Onda giriş alanlarını (`OndaInputBase` türevleri) doğrular. Devre dışı alanlar atlanır, gizli sekmelerdeki alanlar da denetlenir. Hatalı alanlarda hata metni gösterilir, boş zorunlu alan sallanır ve ilk hatalı alana odaklanılır. Tümü geçerliyse `true` döner.

```csharp
saveButton.Click += (_, _) =>
{
    if (!OndaValidate.All(this)) return;      // ilk hatalı alana odaklanır
    Save();
};

// İlk hatalı alanı kendiniz kullanmak isterseniz
if (!OndaValidate.All(panel, out OndaInputBase? first))
    OndaToast.Warning($"Eksik alan: {first?.Label}");
```

Her alan şunlara göre doğrulanır: `Required = true` ise boş olamaz; `OndaTextBox.Kind` değeri (`Tckn`, `Vkn`, `Iban`, `Phone`, `Email`, `Integer`, `Decimal`, `Money`) türe özgü kontrolü yapar; ek kural için alanın `ValidateValue` olayında `e.Error` atayın (boş bırakılan geçerli sayılır).

```csharp
var iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban, Required = true };

var code = new OndaTextBox { Label = "Cari kodu", Required = true };
code.ValidateValue += (_, e) =>
{
    if (!e.Value.StartsWith("C-")) e.Error = "Kod C- ile başlamalı.";
};

code.SetError("Bu kod kullanımda.");   // hatayı elle göstermek için (örn. sunucu yanıtı)
```

### Tekil doğrulama yöntemleri

Alan dışında, bir metni doğrulamak isterseniz:

| Yöntem | Açıklama |
|---|---|
| `Tckn(s)` | T.C. Kimlik No: 11 hane, 10. ve 11. hane algoritması. |
| `Vkn(s)` | Vergi Kimlik No: 10 hane, GİB algoritması. |
| `Iban(s)` | ISO 13616 mod-97 kontrolü (TR için 26 karakter). |
| `Phone(s)` | Telefon; `PhoneDigits(s)` başındaki 0 / 90'ı atıp 10 haneye indirir. |
| `Email(s)` | E-posta biçimi. |
| `FormatIban(s)`, `FormatPhone(s)`, `CompactIban(s)`, `Digits(s)` | Biçimleme yardımcıları. |
| `Descendants<T>(root)` | Kapsayıcıdaki `T` türündeki bütün alt kontrolleri sıralar. |

```csharp
if (!OndaValidate.Tckn(txtTckn.Text)) OndaToast.Warning("Geçersiz T.C. kimlik numarası.");
string temiz = OndaValidate.CompactIban("TR33 0006 1005 1978 6457 8413 26");
```

### İpuçları

- `OndaValidate.All` yalnız `OndaInputBase` türevlerini (OndaTextBox, OndaComboBox...) bilir; standart WinForms kontrolleri taranmaz.
- Kayıt formunda ayrıca çağırmanız gerekmez: `OndaEditForm<T>` Kaydet'te zaten `OndaValidate.All(this)` çağırır.
- Hata metinleri `OndaStrings.Current` içindedir; dil değişince doğrulama mesajları da değişir.

[← Kılavuz ana sayfası](README.md)
