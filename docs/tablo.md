# Tablo (OndaGrid)

`OndaGrid`, ERP ekranlarının ana bileşenidir: binlerce satırı akıcı kaydıran, filtre satırı, çok kelimeli Türkçe duyarsız arama, sıralama, satır içi düzenleme, toplamlar, ana-detay ve sürükle-bırak sıralama sunan tablo kontrolüdür. Kolonlar `OndaGridColumn` ile tanımlanır.

İçindekiler:

- [Veri bağlama](#veri-bağlama)
- [Kolonlar ve kolon türleri](#kolonlar-ve-kolon-türleri)
- [Biçimleme: Format, Formatter, BadgeColor, ProgressColor](#biçimleme)
- [Genişlik ve Fill](#genişlik-ve-fill)
- [Filtre satırı ve ifadeler](#filtre-satırı-ve-ifadeler)
- [Arama ve vurgulama](#arama-ve-vurgulama)
- [Sıralama](#sıralama)
- [Satır içi düzenleme](#satır-içi-düzenleme)
- [Toplamlar](#toplamlar)
- [Sabit kolonlar ve kolon sürükleme](#sabit-kolonlar-ve-kolon-sürükleme)
- [Bant başlıkları ve birleşik hücreler](#bant-başlıkları-ve-birleşik-hücreler)
- [Tablo geçmişi (OndaRewind)](#tablo-geçmişi-ondarewind)
- [Hızlı bakış (OndaPeek)](#hızlı-bakış-ondapeek)
- [Resim olarak paylaşma (OndaPostcard)](#resim-olarak-paylaşma-ondapostcard)
- [Ana-detay](#ana-detay)
- [Satır sürükleme](#satır-sürükleme)
- [Yükleme iskeleti ve boş metin](#yükleme-iskeleti-ve-boş-metin)
- [Seçim ve olaylar](#seçim-ve-olaylar)
- [Klavye](#klavye)
- [Onda Pro ile: gruplama ve Excel](#onda-pro-ile-gruplama-ve-excel)

## OndaGrid

Müşteri, ürün, fatura gibi kayıt listelerini göstermek ve düzenlemek için kullanılır. Tek başına kullanabilir ya da hazır CRUD ekranı için [OndaListView](liste-ve-form.md) içinde bulabilirsiniz.

![OndaGrid](images/cust-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var grid = new OndaGrid { Dock = DockStyle.Fill };
grid.Columns.Add(new OndaGridColumn("Code", "Kod", 100));
grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 300) { Fill = true });
grid.Columns.Add(new OndaGridColumn("City", "Şehir", 120));
grid.Columns.Add(new OndaGridColumn("Group", "Grup", 110, OndaColumnKind.Badge));
grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 150, OndaColumnKind.Money) { ShowTotal = true });
grid.Columns.Add(new OndaGridColumn("Created", "Kayıt tarihi", 120, OndaColumnKind.Date));

grid.DataSource = customers;                 // List<Customer>
grid.RowActivated += (_, e) => Edit((Customer)e.Item);
searchBox.TextChanged += (_, _) => grid.SearchText = searchBox.Text;
Controls.Add(grid);
```

`OndaGridColumn(field, caption, width, kind)` kurucusunda `field`, bağlanan özellik (veya `DataTable` kolon) adıdır.

## Veri bağlama

`DataSource` şu kaynakları kabul eder:

| Kaynak | Not |
|---|---|
| `List<T>`, `IEnumerable<T>` | Özellikler `T` türünden okunur. |
| `BindingList<T>` | `IListSource` / liste olarak okunur. |
| `DataTable`, `DataSet` | `DataTable` için `DefaultView`; `DataSet` için ilk tablo. |
| `DataView` ve `ITypedList` uygulayan kaynaklar | Kolonlar `ITypedList` üzerinden bulunur. |
| Basit türlerin listesi (`List<string>`, `List<int>`) | `Field` boş bırakılırsa satırın kendisi gösterilir. |

```csharp
grid.DataSource = products;                      // List<Product>
grid.DataSource = new BindingList<Product>(products);
grid.DataSource = dataTable;                     // DataTable
grid.Columns.Add(new OndaGridColumn("", "Değer", 200));
grid.DataSource = new List<string> { "A", "B" }; // Field boş: satırın kendisi
```

Kayıt ekleyip sildikten sonra `RefreshData()` çağırın. Liste nesnesi aynı kalıp içeriği değiştiyse tabloyu yeniler; seçim ve filtreler korunur. `DataSource` yeniden atanırsa açık ana-detay satırları kapanır.

`AutoGenerateColumns` (varsayılan `true`): hiç kolon eklemediyseniz, basit türlü (sayı, metin, tarih, `bool`, enum, `Guid`, `TimeSpan`) özelliklerden kolonlar kendiliğinden üretilir. Üretilen türler: `bool` için `Check`, `DateTime` için `Date`, sayılar için `Number`, kalanı `Text`. Para kolonu gibi özel türler için kolonları siz tanımlayın.

Kolonlar bağlanırken `Field` adı özelliklerde büyük/küçük harf duyarsız aranır. Bulunamayan alanın hücresi boş görünür.

## Kolonlar ve kolon türleri

`OndaColumnKind` değerleri:

| Tür | Gösterim | Hizalama |
|---|---|---|
| `Text` | Düz metin | Sol |
| `Number` | Binlik ayraçlı sayı. Ondalıklı türlerde `#,0.##`, tam sayılarda `N0` | Sağ |
| `Money` | `N2` + boşluk + `CurrencySymbol` (varsayılan `₺`) | Sağ |
| `Date` | `dd.MM.yyyy`; saat varsa `dd.MM.yyyy HH:mm` | Sol |
| `Check` | Onay kutusu | Orta |
| `Badge` | Değere göre renkli rozet | Sol |
| `Progress` | İlerleme çubuğu ve yüzde | Sol |

`Align` ile hizalamayı değiştirebilirsiniz.

### Önemli özellikler (OndaGridColumn)

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Field` | `string` | `""` | Bağlanan özellik adı. Boşsa satırın kendisi. |
| `Caption` | `string` | `""` | Başlık yazısı. |
| `Width` | `int` | `120` | Mantıksal genişlik (DPI'a göre ölçeklenir). `Fill` ise en küçük genişlik. |
| `MinWidth` | `int` | `48` | Fareyle daraltırken alt sınır. |
| `Fill` | `bool` | `false` | Artan genişliği doldurur. |
| `Kind` | `OndaColumnKind` | `Text` | Kolon türü. |
| `Format` | `string?` | `null` | .NET biçim dizesi (`N2`, `dd.MM.yyyy`, `P0`). |
| `Formatter` | `Func<object?, string>?` | `null` | Hücre metnini tamamen özelleştirir. |
| `Align` | `HorizontalAlignment?` | `null` | Türe göre varsayılan hizalama. |
| `Visible` | `bool` | `true` | Kolonu gizler. |
| `Band` | `string` | `""` | Yan yana aynı bandı taşıyan kolonların üstündeki ortak başlık. |
| `MergeCells` | `bool` | `false` | Alt alta aynı metni taşıyan hücreleri tek hücre gibi gösterir. |
| `ShowTotal` | `bool` | `false` | Alt çubukta toplamı gösterir. |
| `Sortable` | `bool` | `true` | Başlığa tıklayarak sıralama. |
| `Filterable` | `bool` | `true` | Filtre satırında kutu. |
| `ReadOnly` | `bool` | `false` | `AllowEdit` açıkken bu kolon kilitli kalır. |
| `FilterText` | `string` | `""` | Filtre satırındaki metin; kodla da atanabilir. |
| `BadgeColor` | `Func<object?, Color>?` | `null` | `Badge` kolonunda değere göre renk. |
| `ProgressMax` | `double` | `100` | `Progress` kolonunda en büyük değer. |
| `ProgressColor` | `Func<double, Color>?` | `null` | `Progress` kolonunda orana (0..1) göre renk. |

## Biçimleme

Metin şu sırayla üretilir: `Formatter` varsa o; değer boşsa boş metin; `Format` varsa onunla; yoksa türün varsayılanı. Sayılar ve tarihler `CultureInfo.CurrentCulture` ile yazılır.

```csharp
grid.Columns.Add(new OndaGridColumn("Total", "Tutar", 140, OndaColumnKind.Money));
grid.Columns.Add(new OndaGridColumn("Rate", "İndirim", 100, OndaColumnKind.Number) { Format = "P0" });
grid.Columns.Add(new OndaGridColumn("Date", "Vade", 120, OndaColumnKind.Date) { Format = "dd MMM yyyy" });
grid.Columns.Add(new OndaGridColumn("Weight", "Ağırlık", 110) { Formatter = v => v is decimal d ? $"{d:0.0} kg" : "" });

// Rozet ve ilerleme renkleri
grid.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge)
{
    BadgeColor = v => (v as string) switch
    {
        "Riskli" => OndaTheme.Colors.Danger,
        "Pasif" => OndaTheme.Colors.Warning,
        _ => OndaTheme.Colors.Success,
    },
});
grid.Columns.Add(new OndaGridColumn("Risk", "Risk", 150, OndaColumnKind.Progress)
{
    ProgressMax = 1,
    ProgressColor = r => r >= 0.85 ? OndaTheme.Colors.Danger : r >= 0.6 ? OndaTheme.Colors.Warning : OndaTheme.Colors.Success,
});
```

Not: `ProgressColor` ham değeri değil, `ProgressMax`'a oranlanmış 0..1 değerini alır. `Progress` kolonunda sayısal filtre ve sıralama çalışır.

Satır arka planı için `RowTint` kullanın: `grid.RowTint = it => ((Customer)it).Status == "Riskli" ? ColorX.Alpha(OndaTheme.Colors.Danger, 14) : null;`

## Genişlik ve Fill

`Width` mantıksal piksel cinsindendir ve Per-Monitor DPI'a göre ölçeklenir. `Fill = true` olan kolon, diğer kolonlar çıkarıldıktan sonra kalan boşluğu doldurur; birden çok `Fill` kolonu boşluğu eşit paylaşır. Bu durumda `Width` kolonun en küçük genişliğidir: pencere daralınca kolon bunun altına inmez, yatay kaydırma çıkar.

```csharp
grid.Columns.Add(new OndaGridColumn("Code", "Kod", 100));
grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 220) { Fill = true });   // en az 220, fazlasını alır
grid.Columns.Add(new OndaGridColumn("Note", "Not", 160) { Fill = true });     // boşluğu Ünvan ile paylaşır
grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 140, OndaColumnKind.Money));
```

Kullanıcı başlık kenarından sürükleyerek genişliği değiştirebilir; kenara çift tıklamak kolonu içeriğe uydurur (`AutoFit(col)` kodla da çağrılabilir).

## Filtre satırı ve ifadeler

Başlığın altındaki filtre satırı (`ShowFilterRow`, varsayılan açık) her kolon için bir kutu sunar. Kutuya tıklayıp yazmanız yeterlidir; `Ctrl+F` ilk filtrelenebilir kolona geçer, `Tab` / `Shift+Tab` kolonlar arasında gezer, `Esc` kutuyu temizler.

- Metin kolonlarında yazılan, hücre metninde Türkçe harf duyarsız (`ı/İ/i/I`, `ş/s`, `ğ/g`...) "içerir" olarak aranır.
- Sayısal kolonlarda (`Number`, `Money`, `Progress`) karşılaştırma ifadeleri çalışır: `>1000`, `>=500`, `<50`, `<=10`, `=0`, `<>0`. Sayı geçerli kültürün biçimiyle okunur (tr-TR'de `1.250,50`). İfade bu kalıba uymazsa metin araması yapılır.
- Kolonlardaki filtreler birlikte uygulanır (hepsi sağlanmalı).

```csharp
// Kodla filtre koymak
grid.Columns.First(c => c.Field == "Balance").FilterText = ">1000";
grid.ApplyView();

grid.ClearFilters();   // bütün filtreleri ve aramayı temizler
```

`ShowFilterRow = false` ile filtre satırı gizlenir (örn. sürükle-bırak listelerde). Bir kolonda `Filterable = false` ile kutu kaldırılır.

## Arama ve vurgulama

`SearchText`, görünen bütün kolonlarda arar. Boşlukla ayrılan her kelime, satırın bir kolonunda geçmelidir; kelimeler farklı kolonlarda olabilir ("kaya istanbul" Kaya Ltd. ve İstanbul şehrini bulur). Arama Türkçe karakterleri sadeleştirir: `istanbul`, `İSTANBUL` ve `Istanbul` aynı sonucu verir. Eşleşen yazılar hücrede vurgulanır.

```csharp
searchBox.TextChanged += (_, _) => grid.SearchText = searchBox.Text;
```

`OndaGrid.Fold(string)` aynı sadeleştirmeyi kendi kodunuzda kullanmak için açıktır.

## Sıralama

Başlığa tıklamak sırayla artan, azalan ve sıralamasız durumlarını gezer. Sıralama kararlıdır (eşit değerlerin sırası korunur) ve sayısal/tarih kolonlarda gerçek değere göre yapılır.

```csharp
grid.Sort(grid.Columns[5], descending: true);   // Bakiye azalan
grid.Sort(null);                                 // sıralamayı kaldır
```

Kolonda `Sortable = false` ile sıralama kapatılır.

## Satır içi düzenleme

`AllowEdit = true` iken tablo hücreleri doğrudan düzenler. Düzenleme `F2`, `Enter`, çift tık veya doğrudan yazmaya başlayınca açılır; `Check` kolonları tek tıkla (ya da `Boşluk` ile) değişir. Kolon düzenlenemez olur: `ReadOnly = true` ise ya da bağlı özelliğin `set` erişimcisi yoksa.

![Düzenleme ve gruplama](images/prod-acik.png)

```csharp
var grid = new OndaGrid { AllowEdit = true, FrozenColumnCount = 1 };
grid.Columns.Add(new OndaGridColumn("Code", "Kod", 90) { ReadOnly = true });
grid.Columns.Add(new OndaGridColumn("Name", "Ürün adı", 290));
grid.Columns.Add(new OndaGridColumn("Price", "Birim fiyat", 140, OndaColumnKind.Money));
grid.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number) { ShowTotal = true });
grid.Columns.Add(new OndaGridColumn("Active", "Satışta", 80, OndaColumnKind.Check));

grid.CellValidating += (_, e) =>
{
    if (e.Column.Field == "Price" && e.NewValue is decimal d && d <= 0)
    {
        e.Cancel = true;
        e.Error = "Fiyat sıfırdan büyük olmalı.";
    }
};
grid.CellValueChanged += (_, _) => saveButton.Enabled = grid.HasChanges;
grid.DataSource = products;

saveButton.Click += (_, _) =>
{
    Save(products);          // kendi kaydetme kodunuz
    grid.AcceptChanges();    // değişiklik işaretlerini temizler
};
```

### Doğrulama

Yazılan metin önce kolonun türüne çevrilir (sayı, tarih, `bool`, enum). Çevrilemezse hücre hata durumunda kalır ve kullanıcı düzeltene kadar düzenleme kapanmaz. Çevrilen değer `CellValidating` olayına gelir; `e.Cancel = true` ve `e.Error` ile reddedin, hata metni uyarı olarak gösterilir. `e.NewValue` ayarlanabilir: değeri değiştirip kabul edebilirsiniz (örn. yuvarlama). Değer yazılırken özellik hata verirse (setter istisnası) kullanıcıya hata bildirimi çıkar ve değer yazılmaz.

### Değişiklik izleme

Değiştirilen hücrelerin köşesi işaretlenir ve alt çubukta "N değişiklik" yazar. Kodla:

- `HasChanges`, `ChangeCount`: kaydedilmemiş hücre değişikliği var mı, kaç tane.
- `AcceptChanges()`: işaretleri temizler. Kaydettikten sonra çağırın.
- `CellValueChanged`: değer yazıldıktan sonra. `OldValue` ve `NewValue` gelir.

Tablo değişiklikleri doğrudan nesneye yazar ve yalnız işaretler; bir "vazgeç" (geri alma) düğmesi yoktur. Vazgeçmek için kaynak veriyi veritabanından yeniden yükleyip `DataSource` atayın ya da `RefreshData()` çağırın. Kaynaktan silinen satırların işaretleri otomatik temizlenir.

`BeginEdit()`, `CommitEdit()` ve `CancelEdit()` düzenlemeyi kodla yönetir. Düzenleme sırasında sıralama/filtre değişirse düzenleme iptal edilir; satır seçimi değişirse mevcut düzenleme kaydedilir.

## Toplamlar

`ShowTotal = true` olan kolonların toplamı alt çubukta gösterilir; toplam filtre ve aramadan geçen satırlar üzerinden hesaplanır. Alt çubuk aynı zamanda satır sayısını (`ShowFooter`, varsayılan açık) ve bekleyen değişiklik sayısını gösterir. Toplamı kodda `grid.Sum(column)` ile alırsınız.

```csharp
grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 150, OndaColumnKind.Money) { ShowTotal = true });
double total = grid.Sum(grid.Columns[^1]);
```

Not: `grid.Columns[^1]` indeks sonu sözdizimi için .NET 8 ve üzeri gerekir; .NET Framework 4.8'de `Columns[Columns.Count - 1]` yazın.

## Sabit kolonlar ve kolon sürükleme

`FrozenColumnCount = N`, soldaki ilk N görünür kolonu yatay kaydırmada yerinde tutar (kod, ünvan gibi tanıtıcı kolonlar için). Sabit kolonlar toplamda tablonun yarısından fazlasını kaplarsa fazlası sabitlenmez.

`AllowColumnReorder` (varsayılan `true`) kullanıcının başlığı sürükleyerek kolon sırasını değiştirmesine izin verir; bittiğinde `ColumnsReordered` olayı gelir. Sırayı kaydetmek isterseniz bu olayda `grid.Columns` sırasını (`Field` adlarıyla) saklayabilirsiniz.

```csharp
grid.FrozenColumnCount = 2;
grid.ColumnsReordered += (_, _) => SaveLayout(grid.Columns.Select(c => c.Field));
```

## Bant başlıkları ve birleşik hücreler

`Band`, yan yana duran kolonların üstüne ortak bir başlık koyar. `MergeCells`, alt alta aynı metni taşıyan hücreleri tek hücre gibi çizer.

```csharp
grid.Columns.Add(new OndaGridColumn("Bolge", "Bölge", 130) { MergeCells = true });
grid.Columns.Add(new OndaGridColumn("Il", "İl", 130) { MergeCells = true });
grid.Columns.Add(new OndaGridColumn("OcakAdet", "Adet", 90, OndaColumnKind.Number) { Band = "Ocak" });
grid.Columns.Add(new OndaGridColumn("OcakTutar", "Tutar", 130, OndaColumnKind.Money) { Band = "Ocak" });
```

- Bandı olmayan kolonun başlığı iki satırı da kaplar. Bant tıklanınca sıralama yapılmaz; kolonların kendi başlıkları her zamanki gibi çalışır.
- Araya başka bir kolon sürüklenirse ya da sabit kolon sınırı bandın içinden geçerse bant iki parça çizilir.
- Birleşme yalnız görünümdür: seçim, düzenleme ve veri satır satır kalır. Soldaki birleşik kolonun sınırı aşılmaz (iki ayrı ildeki "Merkez" birleşmez).
- Birleşik hücre için veriyi o kolona göre sıralayın; yalnız alt alta gelen satırlar birleşir.
- Sunucu kipinde (`SetDataProvider`), `Check`/`Progress` kolonlarında ve ana-detay oku ya da sürükleme tutamağı taşıyan ilk kolonda hücreler birleşmez.
- Yazdırma ve Excel çıktısı bantları ve birleşik hücreleri içermez.

## Tablo geçmişi (OndaRewind)

`OndaRewind`, tablonun altına konan bir zaman çubuğudur. Çubuk geri çekilince tablo o andaki hâline döner: eski değerler görünür, sonradan silinen satırlar geri gelir, sonradan eklenenler kaybolur. Sıralama, filtre, arama ve toplamlar da o ana göre hesaplanır.

![OndaRewind](images/rewind-acik.png)

```csharp
var gecmis = new OndaChangeLog<Urun>(u => u.Id) { User = "Ayşe" };
gecmis.Load(db.UrunDegisiklikleri.Select(d =>
    new OndaChange(d.Zaman, d.UrunId, d.Alan, d.Eski, d.Yeni, d.Kullanici)));

var sarma = new OndaRewind { Grid = grid, Log = gecmis, Dock = DockStyle.Bottom };
```

`OndaChangeLog<T>` yalnız değişiklikleri tutar, listenin kopyasını çıkarmaz. Verilen işlev kaydın anahtarını döndürür; `OndaChange.Key` ile aynı türde olmalıdır (`int` anahtar için `int`).

| Kayıt | Nasıl eklenir |
|---|---|
| Değer değişti | `new OndaChange(zaman, anahtar, alan, eski, yeni, kullanıcı)` ya da `gecmis.RecordUpdate(kayıt, alan, eski, yeni)` |
| Kayıt eklendi | `OndaChange.Added(zaman, anahtar, kullanıcı)` ya da `gecmis.RecordAdded(kayıt)` |
| Kayıt silindi | `OndaChange.Removed(zaman, anahtar, kayıt, kullanıcı)` ya da `gecmis.RecordRemoved(kayıt)` |

- Veritabanında metin olarak saklanan eski ve yeni değerler kolonun türüne çevrilir (`"5.25"` → `decimal`, noktalı yazım).
- `RecordEdits = true` tabloda yapılan hücre düzenlemelerini günlüğe kendiliğinden yazar. Günlük bellektedir; veritabanına yazmak uygulamanın işidir.
- Geçmişteyken tablo salt okunurdur ve tabloya bağlı sağ tık menüsü açılmaz; yerine çubuğun menüsü gelir: **Bu değeri geri getir**, hücrenin önceki ve sonraki değişikliği, şimdiye dön.
- **Geri getirme** bugüne döner, değeri hücreye yazar ve `CellValueChanged` tetikler. `Restoring` olayıyla iptal edebilir ya da `Handled = true` verip değeri kendiniz yazabilirsiniz. Silinmiş bir kaydın tamamı geri getirilmez.
- Hesaplanan alanlar (`Tutar => Stok * Fiyat`) günlükte yoksa bugünkü değerini gösterir; geçmişte de doğru görünmesi gerekiyorsa o alanın değişikliğini de günlüğe yazın.
- Sunucu kipinde (`SetDataProvider`) çalışmaz: çubuk bunu yazar ve devre dışı kalır.

| Üye | Açıklama |
|---|---|
| `GoTo(zaman)` / `GoToNow()` | Verilen ana gider / şimdiye döner. |
| `GoToPrevious()` / `GoToNext()` | Bir değişiklik geri / ileri. |
| `GoToCellChange(kayıt, kolon, previous)` | Yalnız o hücrenin değişikliklerinde gezer. |
| `Restore(kayıt, kolon)` | Hücreyi gösterilen andaki değerine döndürür. |
| `IsRewound`, `Time`, `CurrentChange`, `PositionChanged` | Gösterilen an ve anlatılan değişiklik. |
| `RecordName` | Kaydın çubukta görünecek adı; verilmezse ilk metin kolonu. |

Çubuktayken `←` `→` bir değişiklik, `Ctrl+←` `Ctrl+→` bir gün, `PgUp` `PgDn` on değişiklik ilerler; `Home` en başa, `End` şimdiye gider. Tekerlek ve `+` `-` zaman aralığını yakınlaştırır.

## Hızlı bakış (OndaPeek)

`OndaPeek`, formu açmadan bir kayda bakmak içindir. Boşluk'a basılı tutunca seçili satırın kartı açılır, bırakınca kapanır.

![OndaPeek](images/peek-acik.png)

```csharp
var peek = new OndaPeek(grid);   // tek satır yeter: kart kolonlardan kurulur, gizli kolonlar da görünür
```

Kendi kartınızı kurmak için:

```csharp
peek.Card<Siparis>(s => s.Musteri)
    .Subtitle(s => s.No)
    .Badge(s => s.Gecikti ? "Gecikmiş" : null, OndaFormatTone.Danger)
    .Line("Bakiye", s => s.Bakiye, "#,0.00 ₺")
    .LineAsync("Son sipariş", (s, ct) => SonSiparisAsync(s.MusteriId, ct));

peek.OpenRequested += (s, e) => SiparisAc((Siparis)e.Item);
```

| Tuş | İşlev |
|---|---|
| `Boşluk` (basılı tut) | Kartı gösterir, bırakınca kapatır. |
| `Boşluk` (kısa basış) | Kartı açık bırakır; ikinci basış kapatır. |
| `Shift+Boşluk` | Boşluk'un onay kutusunu işaretlediği hücrede (`AllowEdit`) kartı açar. |
| `↑` `↓` `PgUp` `PgDn` | Kart açıkken kayıtlar arasında gezer. |
| `Enter` | Kartı kapatır ve `OpenRequested` olayını verir; dinleyen yoksa tabloda her zamanki işini yapar. |
| `Esc` | Kartı kapatır. |

- **Sonradan gelen değer:** `LineAsync` satırı gelene kadar iskelet gösterir. Hızlı gezinirken istek gönderilmez; başka kayda geçince eski istek iptal edilir. Verdiğiniz işlev `CancellationToken`'ı kullanmalıdır. Hata olursa satırda "Alınamadı" yazar.
- Boş değerler `—` olarak görünür. Uzun değer en çok üç satıra bölünür.
- Hazır kart en çok 12 satır gösterir, kalan kolonların sayısını yazar.
- Tablo geçmişteyken (`OndaRewind`) hazır kart o andaki değerleri gösterir. Kendi kartınız kaydın bugünkü hâlini okur ve bunu bir notla belirtir.
- Tablo ya da pencere odağı kaybedince kart kapanır.
- Hazır liste ekranında `new OndaPeek(listView.Grid)` yazın.

| Üye | Açıklama |
|---|---|
| `Show()` / `Close()` / `IsOpen` | Kartı koddan açar, kapatır; açık mı. |
| `CardWidth` | Kart genişliği (varsayılan 340 mantıksal piksel). |
| `Enabled` | Kapalıysa Boşluk kart açmaz. |
| `Card<T>(başlık)` | Kartın tanımı. Satır `T` türünde değilse hazır kart kullanılır. |

## Resim olarak paylaşma (OndaPostcard)

`OndaPostcard`, tabloda seçili kayıtları telefonda okunabilen bir resme çevirir. `Ctrl+Shift+C` önizlemeyi açar, `Enter` resmi panoya kopyalar; kullanıcı mesaja `Ctrl+V` ile yapıştırır. `Ctrl+C` eskisi gibi Excel için metin kopyalar.

![OndaPostcard](images/postcard-acik.png)

```csharp
grid.MultiSelect = true;
var kart = new OndaPostcard(grid) { Title = () => musteri.Unvan, Footer = "Örnek Ticaret" };
kart.NeverShow(nameof(Fatura.Maliyet), nameof(Fatura.Kar));   // resme hiçbir zaman girmez
kart.WarnWhenMixed(nameof(Fatura.Musteri));                   // iki müşterinin kaydı birlikte seçiliyse sorar
kart.Copying += (s, e) => e.Cancel = !yetki.Paylasabilir;     // yetki denetimi, kayıt tutma

kart.Show();                              // düğmeden açmak için
using Bitmap? resim = kart.Render();      // önizlemesiz: e-posta eki gibi
```

![Önizleme](images/postcard-onizleme.png)

| Tuş (önizlemede) | İşlev |
|---|---|
| `Enter` | Resmi kopyalar ve pencereyi kapatır. |
| `Ctrl+S` | PNG olarak kaydeder. |
| `F2` | Başlığı yerinde düzenler; başlığa tıklamak da olur. |
| `←` `→` ve `Boşluk` | Üstteki kolon düğmelerinde gezer; kolonu resimden çıkarır ya da geri koyar. |
| `Esc` | Kapatır. |

- **Kolon çıkarma:** üstteki düğmelere ya da resimdeki kolon başlığına tıklanır. Tablo değişmez; seçim bir sonraki açılışta sıfırlanır.
- **Yerleşim:** kolonlar sığarsa tablo çizilir, sığmazsa kayıtlar alt alta dizilir. Tek kayıt alan adı ve değer listesi olur.
- **Görünüm:** resim koyu temada da açık renklidir ve ekranın ölçeğinden etkilenmez. Koşullu biçim renkleri resme taşınmaz; satır rengi içeriye dönük bir işaret olabilir.
- **Toplam:** `ShowTotal` kolonlarında yalnız seçili kayıtların toplamı yazılır. `MaxRows` (40) aşılırsa kalanlar "+12 kayıt daha" diye belirtilir, toplam yine bütün seçimi kapsar. Uzun resim telefonda küçülebilir; az kayıt seçmek okunurluğu artırır.
- **`NeverShow`:** alan adı ya da başlık verilir. Kolon tabloda görünse bile kullanıcı açamaz; önizlemede kilitli durur. Tabloda zaten gizli olan kolonlar da resme girmez.
- **`WarnWhenMixed`:** alan kolon olabilir ya da satır nesnesinin özelliği. Bulunamayan ad hata verir, çünkü sessiz kalan bir uyarı fark edilmez.
- Tablo geçmişteyken (`OndaRewind`) bugünün tarihi yerine gösterilen an yazılır.
- Sunucu kipinde çoklu seçim olmadığı için tek kayıt paylaşılır.

| Üye | Açıklama |
|---|---|
| `Title` | Başlığı veren işlev; önizleme her açıldığında çağrılır. |
| `Footer` / `Logo` | Alttaki küçük yazı ve başlığın yanındaki logo. |
| `ShowDate` / `ShowTotals` / `MaxRows` | Tarih, toplam satırı, en çok kayıt (1–100). |
| `Shortcut` / `Enabled` | Önizlemeyi açan tuşlar (`Keys.None` kapatır); kısayol açık mı. |
| `Copying` | Kopyalamadan ve kaydetmeden önce; `Items`, `Columns`, `Title`, `ToFile`, `Cancel`. `Render()` tetiklemez. |

## Ana-detay

`DetailSource`, bir satır nesnesinden detay listesini verir. Atandığında her satırın soluna ▸/▾ oku gelir; açılan satırın altında iç bir `OndaGrid` çizilir. Detay kaynağı `DataSource`'un kabul ettiği her şey olabilir. `DetailGridSetup` her iç tabloyu yapılandırır (kolonlar, toplamlar); kolon eklemezseniz otomatik üretilir. Filtre ve sıralama açık detayları korur.

![Ana-detay](images/invoices-acik.png)

```csharp
grid.Columns.Add(new OndaGridColumn("No", "Fatura no", 150));
grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 280));
grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 150, OndaColumnKind.Money) { ShowTotal = true });

grid.DetailSource = o => linesByInvoice[(Invoice)o];
grid.DetailGridSetup = d =>
{
    d.Columns.Add(new OndaGridColumn("Product", "Ürün", 300));
    d.Columns.Add(new OndaGridColumn("Quantity", "Miktar", 90, OndaColumnKind.Number));
    d.Columns.Add(new OndaGridColumn("Total", "Tutar", 140, OndaColumnKind.Money) { ShowTotal = true });
};
grid.DataSource = invoices;

grid.DetailExpanded += (_, e) => log.Add($"{((Invoice)e.Item).No} açıldı");
```

| Üye | Açıklama |
|---|---|
| `DetailSource` | `Func<object, object?>`. `null`: ana-detay kapalı. Değişince açık detaylar kapanır. |
| `DetailGridSetup` | `Action<OndaGrid>`. İç tabloyu kurar; `DataSource` bundan sonra atanır. |
| `HasDetails` | Ana-detay açık mı. |
| `IsExpanded(item)` | Satırın detayı açık mı. |
| `ExpandRow(item)` / `CollapseRow(item)` / `ToggleRow(item)` | Detayı açar, kapatır, değiştirir. |
| `CollapseAllDetails()` | Açık bütün detayları kapatır. |
| `DetailExpanded`, `DetailCollapsed` | Detay açılınca / kapanınca (`OndaRowEventArgs`). |

İç tablo en çok 8 satır yüksekliğinde açılır; fazlası iç tabloda kaydırılır. Detay alanı seçilmez, klavye hareketi onu atlar.

## Satır sürükleme

`AllowRowReorder = true` ile satırlar fareyle (satırın solundaki tutamaç ya da satırın herhangi bir yeri) veya `Alt+↑/↓` ile yeniden sıralanabilir. Sıralama, filtre, arama (ve Pro'da gruplama) açıkken sürükleme kapalıdır; kullanıcı denerse `RowReorderBlockedText` gösterilir. Neden engelli olduğunu `RowReorderBlockedReason` ve `RowReorderBlocked` ile okursunuz.

![Satır sürükleme](images/rowdrag-acik.png)

```csharp
var grid = new OndaGrid { AllowRowReorder = true, ShowFilterRow = false };
grid.Columns.Add(new OndaGridColumn("No", "No", 70));
grid.Columns.Add(new OndaGridColumn("Gorev", "Görev", 320));
grid.Columns.Add(new OndaGridColumn("SonTarih", "Son tarih", 120, OndaColumnKind.Date));
grid.DataSource = tasks;      // List<TaskItem>

grid.RowsReordering += (_, e) => e.Cancel = ((TaskItem)e.Item).Kilitli;   // taşımayı engelle
grid.RowsReordered += (_, e) =>
    status.Text = $"{e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya taşındı.";
```

| Üye | Açıklama |
|---|---|
| `AllowRowReorder` | Varsayılan `false`. |
| `RowsReordering` | Taşımadan önce; `e.Cancel = true` taşımayı durdurur. |
| `RowsReordered` | Taşındıktan sonra; `Item`, `OldIndex`, `NewIndex` gelir. |
| `MoveRow(oldIndex, newIndex)` | Kodla taşır; engelliyse ya da iptal edilirse `false`. Açık ana-detaylar önce kapanır. |
| `RowReorderBlockedText` | Engel metni; boşsa varsayılan Türkçe metin. |

`List<T>` ve `BindingList<T>` kaynaklarda öğe gerçekten taşınır. `DataTable` kaynağa dokunulmaz, yalnızca tablo görünümü değişir: kalıcı sırayı `RowsReordered` içinde siz uygulayın. Sürükleme `Esc` ile iptal edilir, kenara yaklaşınca tablo kendiliğinden kayar.

## Yükleme iskeleti ve boş metin

Veri uzak kaynaktan gelirken `IsLoading = true` yapın: veri satırları yerine gri iskelet çubukları ve soldan sağa kayan parıltı çizilir. Başlık ve filtre satırı normal kalır, alt çubukta `LoadingText` (varsayılan "Yükleniyor…") görünür. Veri gelince `IsLoading = false` yapın. Parıltı animasyonu `OndaTheme.Animations` ayarına uyar.

```csharp
grid.IsLoading = true;
var rows = await repository.LoadCustomersAsync();
grid.DataSource = rows;
grid.IsLoading = false;
```

Liste boşken görünen yazı `EmptyText` ile belirlenir; boş bırakılırsa `OndaStrings.Current.NoRecords` ("Kayıt bulunamadı") kullanılır. Bütün yerleşik metinleri (`NoRecords`, `Loading`, `ChangesFormat`, `Yes`, `No`...) `OndaStrings` ile topluca değiştirebilirsiniz.

```csharp
grid.EmptyText = "Henüz müşteri eklenmedi.";
OndaStrings.Current = OndaStrings.English();   // arayüz metinleri İngilizce
```

## Canlı bağlama ve async yükleme

`DataSource` bir **değişiklik bildiren** kaynaksa grid kendiliğinden yenilenir: `BindingList<T>`, `BindingSource`, `DataTable`/`DataView` (`IBindingList`), `ObservableCollection<T>` (`INotifyCollectionChanged`) ve öğeleri `INotifyPropertyChanged` olan listeler. Seçim, kaydırma konumu, sıralama, filtreler ve arama metni korunur; art arda gelen olaylar (~16 ms) tek çizimde birleşir ve başka bir iş parçacığından gelenler arayüz iş parçacığına aktarılır.

```csharp
var fiyatlar = new BindingList<Hisse>(liste);   // Hisse : INotifyPropertyChanged
grid.DataSource = fiyatlar;

fiyatlar.Add(new Hisse { Kod = "ABC" });        // satır eklendi, seçim ve sıralama yerinde
fiyatlar[0].Fiyat = 42.5m;                      // yalnız o hücre yeniden çizilir
grid.LiveUpdates = false;                       // izlemeyi kapatır (RefreshData'yı elle çağırırsınız)
```

Öğe, sıralanan/filtrelenen/aranan ya da toplanan bir kolonda değişirse görünüm yeniden uygulanır (sıra canlı değişir); aksi hâlde yalnız çizim yenilenir. Hücre düzenlenirken gelen yapısal değişiklik düzenleme bitene dek bekletilir.

Veriyi asenkron almak için `LoadAsync`: `IsLoading` iskeleti açılır, veri gelince `DataSource` olur, iskelet kapanır. Yeni çağrı öncekini iptal eder; hata olursa iskelet kapanır ve istisna çağırana gider.

```csharp
await grid.LoadAsync(ct => servis.MusterileriGetirAsync(ct));        // Task<IEnumerable<T>> döndüren yöntem

using var iptal = new CancellationTokenSource();
await grid.LoadAsync(async ct => await db.Siparisler.ToListAsync(ct), iptal.Token);
```

**Uzaktan aramalı OndaLookup/OndaComboBox:** `SearchProvider` verilirse kullanıcı yazdıkça (`SearchDelay` ms bekleyip, en az `MinSearchLength` karakterde) sağlayıcı çağrılır, önceki arama iptal edilir ve sonuç listede gösterilir; beklerken "Aranıyor…" yazar. `SearchProvider` boşsa eski yerel süzme çalışır.

```csharp
lookup.DisplayMember = "Ad";
lookup.SearchDelay = 300;       // ms; yazmayı bırakınca çağrılır
lookup.MinSearchLength = 2;
lookup.SearchProvider = (metin, ct) => servis.MusteriAraAsync(metin, ct);   // Task<IEnumerable>
```

**Komut ve veri bağlama:** `OndaButton`, `OndaSplitButton` ve araç çubuğu düğmesi `Command`/`CommandParameter` alır; `CanExecute` düğmenin `Enabled` değerini yönetir. Giriş kontrolleri WinForms `DataBindings` ile çift yönlü bağlanır (`Text`, `Value`, `Checked`, `SelectedValue`, `SelectedItem`).

```csharp
kaydet.Command = vm.KaydetKomutu;
ad.DataBindings.Add("Text", vm, nameof(vm.Ad), true, DataSourceUpdateMode.OnPropertyChanged);
tutar.DataBindings.Add("Value", vm, nameof(vm.Tutar), true, DataSourceUpdateMode.OnPropertyChanged);
sehir.DataBindings.Add("SelectedValue", vm, nameof(vm.SehirId), true, DataSourceUpdateMode.OnPropertyChanged);
```

## Çoklu seçim

`MultiSelect = true` ile birden çok satır seçilir: **Ctrl+tık** satırı ekler/çıkarır, **Shift+tık** ve **Shift+↑/↓** aralık seçer, **Ctrl+A** görünen bütün satırları, **Ctrl+Boşluk** odaktaki satırı ekler/çıkarır. Düz tık ve düz gezinme seçimi tek satıra indirir.

```csharp
grid.MultiSelect = true;
silButonu.Click += (_, _) =>
{
    foreach (Urun u in grid.SelectedItems) liste.Remove(u);   // ekrandaki sırayla
    grid.RefreshData();
};
```

`SelectedItem` odaktaki satırdır; `SelectedItems`, `SelectedCount`, `IsSelected(x)`, `SetSelected(x, true)`, `SelectAll()` ve `ClearSelection()` seçimin tamamıyla çalışır. Ctrl+C seçili bütün satırları sekmeyle ayrılmış olarak kopyalar; filtreyle gizlenen satırlar seçimden çıkar; alt çubukta "N seçili" yazar. Sunucu kipinde çoklu seçim kapalıdır.

## Koşullu biçim

`FormatRules` koşulu tutan hücreyi ya da bütün satırı renklendirir. Tonlar (`OndaFormatTone`) temadan gelir; açık ve koyu temada okunur kalır.

```csharp
grid.FormatRules.Add(OndaFormatRule.Row(x => ((Urun)x).Stok == 0, OndaFormatTone.Danger));     // satır kırmızı
grid.FormatRules.Add(OndaFormatRule.LessThan(stokKolonu, 10, OndaFormatTone.Warning));        // yalnız hücre
grid.FormatRules.Add(OndaFormatRule.Row(x => !((Urun)x).Aktif, OndaFormatTone.Muted));         // soluk yazı
grid.FormatRules.Add(new OndaFormatRule { Column = tutar, When = v => (decimal)v! > 100_000m, Bold = true });
```

Kurallar sırayla uygulanır, sonraki öncekini ezer; `ForeColor`/`BackColor` tonu ezer. Her hücre için ince ayar gerekiyorsa `CellFormatting` olayı kurallardan gelen biçimi hazır alır ve değiştirebilir (sık tetiklenir, içinde ağır iş yapmayın).

## Kolon menüsü, kolon seçici ve düzen kaydetme

Başlığa **sağ tıklayınca** menü açılır: artan/azalan sırala, genişliği sığdır, bu kolonu gizle, buraya kadar sabitle, kolonlar…, filtreleri temizle, varsayılan düzene dön (`AllowColumnMenu = false` kapatır). `ShowColumnChooser()` işaretli kolonların göründüğü seçiciyi açar (bir düğmeye bağlamak için); son görünen kolon gizlenemez.

Kullanıcının düzenini saklamak için:

```csharp
grid.DataSource = urunler;
if (File.Exists(yol)) grid.LoadLayout(File.ReadAllText(yol));
grid.LayoutChanged += (_, _) => File.WriteAllText(yol, grid.SaveLayout());
```

Düzen; kolon sırası, genişlikler, gizli kolonlar, sıralama ve sabit kolon sayısını içerir. Kolonlar alan adıyla tanınır; kayıtta olmayan kolon sona eklenir, tanınmayan yok sayılır, geçersiz metinde hiçbir şey değişmez. `ResetLayout()` verinin ilk bağlandığı düzene döner (`MarkDefaultLayout()` şimdiki düzeni varsayılan yapar).

## Önemli özellikler (OndaGrid)

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `List<OndaGridColumn>` | boş | Kolonlar. |
| `DataSource` | `object?` | `null` | Veri kaynağı. |
| `AutoGenerateColumns` | `bool` | `true` | Kolon eklenmediyse özelliklerden üretir. |
| `ShowFilterRow` | `bool` | `true` | Filtre satırı. |
| `ShowFooter` | `bool` | `true` | Alt çubuk (sayı, toplamlar). |
| `ShowHeader` | `bool` | `true` | Başlık satırı. |
| `ShowBorder` | `bool` | `true` | Dış çerçeve. |
| `Striped` | `bool` | `true` | Zebra satırlar. |
| `RowHeight` | `int` | `38` | Mantıksal satır yüksekliği (en az 20). |
| `HeaderHeight` | `int` | `42` | Başlık yüksekliği. |
| `FrozenColumnCount` | `int` | `0` | Sabit kolon sayısı. |
| `AllowColumnReorder` | `bool` | `true` | Başlık sürükleyerek kolon sırası. |
| `AllowEdit` | `bool` | `false` | Satır içi düzenleme. |
| `AllowRowReorder` | `bool` | `false` | Satır sürükleme. |
| `IsLoading` | `bool` | `false` | Yükleme iskeleti. |
| `EmptyText` | `string` | `""` | Boş liste yazısı. |
| `CurrencySymbol` | `string` | `"₺"` | `Money` kolonlarının simgesi. |
| `HoverSelect` | `bool` | `false` | Fare üzerindeki satırı seçer (açılır listeler için). |
| `AutoSelectFirst` | `bool` | `false` | Filtre sonrası seçim yoksa ilk satırı seçer. |
| `RowTint` | `Func<object, Color?>?` | `null` | Satır arka plan tonu. |
| `SearchText` | `string` | `""` | Çok kelimeli arama. |
| `DetailSource` / `DetailGridSetup` | `Func` / `Action` | `null` | Ana-detay. |

Salt okunur durum özellikleri: `VisibleRows` (filtreden geçenler), `RowCount` (görünen kayıt sayısı), `TotalCount`, `AllRows`, `HasChanges`, `ChangeCount`.

Yöntemler: `RefreshData()`, `ApplyView()`, `Sort(col, descending)`, `ClearFilters()`, `Sum(col)`, `GetValue(col, item)`, `GetText(col, item)`, `AcceptChanges()`, `EnsureVisible(index)`, `ScrollRows(n)`, `MoveSelection(delta)`, `AutoFit(col)`, `BeginEdit()`, `CommitEdit()`, `CancelEdit()`, `PreferredHeightFor(maxRows)`.

## Seçim ve olaylar

`SelectedItem` seçili kaydı (yoksa `null`), `SelectedIndex` ekrandaki satır sırasını verir (grup başlıkları ve detay yer tutucuları dahil). Her ikisine de değer atanabilir.

```csharp
if (grid.SelectedItem is Customer c) Open(c);
grid.SelectedItem = newCustomer;   // kaydı seç ve görünür yap
```

### Olaylar

| Olay | Ne zaman |
|---|---|
| `RowActivated` | Satıra çift tıklanınca ya da `Enter`'a basılınca (düzenleme kapalıyken). `OndaRowEventArgs`: `Item`, `Index`. |
| `SelectionChanged` | Seçili satır değişince. |
| `ViewChanged` | Filtre, arama, sıralama (ve Pro'da gruplama) sonrası görünen satırlar değişince. Alt başlık/sayaç güncellemek için uygundur. |
| `CellValidating` | Düzenlenen değer yazılmadan önce; `Cancel`, `Error`, `NewValue`. |
| `CellValueChanged` | Değer yazıldıktan sonra; `Item`, `Column`, `OldValue`, `NewValue`. |
| `ColumnsReordered` | Kolon başlığı sürüklenerek taşınınca. |
| `DetailExpanded` / `DetailCollapsed` | Ana-detay satırı açılınca / kapanınca. |
| `RowsReordering` / `RowsReordered` | Satır taşınmadan önce (iptal edilebilir) / taşındıktan sonra. |

## Klavye

| Tuş | İşlev |
|---|---|
| `↑` `↓` `PgUp` `PgDn` | Seçimi hareket ettirir. |
| `Ctrl+Home` / `Ctrl+End` | İlk / son satır. |
| `←` `→` | Yatay kaydırır; `AllowEdit` açıkken hücre değiştirir. |
| `Enter` | `RowActivated`; `AllowEdit` açıkken hücreyi düzenler. |
| `F2` | Hücreyi düzenler (`AllowEdit`). |
| `Boşluk` | `Check` hücresini değiştirir (`AllowEdit`). `OndaPeek` bağlıysa öteki hücrelerde kayıt kartını açar. |
| `Tab` / `Shift+Tab` | Düzenlemede sonraki / önceki hücre; filtre satırında sonraki / önceki kutu. |
| `Esc` | Düzenlemeyi, filtre kutusunu ya da sürüklemeyi iptal eder. |
| `Ctrl+F` | Filtre satırına geçer. |
| `Ctrl+C` | Seçili satırı sekmeyle ayrılmış metin olarak panoya kopyalar. |
| `Ctrl+Shift+C` | `OndaPostcard` bağlıysa seçili kayıtları resim olarak paylaşma önizlemesini açar. |
| `Ctrl+→` / `Ctrl+←` | Ana-detayda satırı açar / kapatır. |
| `+` / `-` | Ana-detayda açar / kapatır (`AllowEdit` kapalıyken). |
| `Alt+↑` / `Alt+↓` | Satırı bir sıra taşır (`AllowRowReorder`). |
| `Alt+PgUp` / `Alt+PgDn` | `OndaRewind` bağlıysa bir önceki / sonraki değişikliğe gider; `Esc` şimdiye döner. |
| `Boşluk` / `←` `→` (grup başlığında) | Pro gruplamada grubu açar/kapatır. |

## Onda Pro ile: gruplama ve Excel

Aşağıdaki özellikler yalnız Onda Pro'da bulunur (`OndaGrid` aynı sınıftır, Pro derlemesi bu üyeleri ekler). Açık çekirdek derlemede bu üyeler yoktur.

### Gruplama

`GroupBy(column)` tabloyu bir kolona göre gruplar; grup başlığında kayıt sayısı ve toplam kolonlarının grup toplamları görünür. Başlığa tıklamak grubu daraltır/açar. `GroupBy(null)` gruplamayı kaldırır.

| Üye | Açıklama |
|---|---|
| `GroupBy(OndaGridColumn? col)` | Kolona göre gruplar; `null` kaldırır. |
| `GroupColumn` | Geçerli gruplama kolonu (yoksa `null`). |
| `ExpandAll()` / `CollapseAll()` | Bütün grupları açar / daraltır. |

```csharp
var category = grid.Columns.First(c => c.Field == "Category");
grid.GroupBy(category);
expandButton.Click += (_, _) => grid.ExpandAll();
collapseButton.Click += (_, _) => grid.CollapseAll();
```

Gruplama açıkken `SelectedItem` grup başlığında `null` olur, satır sürükleme devre dışıdır.

### Excel'e aktarma

Görünen satırlar ve kolonlar (filtre ve sıralama dahil) `.xlsx` olarak yazılır.

```csharp
grid.ExportExcel(@"C:\Raporlar\musteriler.xlsx", "Müşteriler");

string? path = grid.ExportExcelWithDialog("Musteriler");   // kaydet penceresi açar, dosyayı yazar ve açar
if (path != null) OndaToast.Success($"{grid.RowCount:N0} kayıt Excel'e aktarıldı.");
```

`ExportExcelWithDialog` kaydedilen yolu döndürür; kullanıcı iptal ederse `null`. [OndaListView](liste-ve-form.md) Pro derlemesinde Excel düğmesini kendiliğinden gösterir.

### İpuçları

- Filtre, arama ve sıralama kaynak listeyi değiştirmez; yalnızca görünümü etkiler. Kaynak `BindingList`/`ObservableCollection`/`DataTable` gibi değişiklik bildiriyorsa grid kendiliğinden yenilenir ([Canlı bağlama](#canlı-bağlama-ve-async-yükleme)); düz `List<T>` için kayıt ekleyip sildikten sonra `RefreshData()` çağırın.
- Büyük listelerde kolon başına tek `Formatter` yeterlidir; `Formatter` içinde ağır iş yapmayın, her çizimde çağrılır.
- `Width` mantıksal pikseldir; kodla piksel hesabı yapmayın, tablo DPI ölçeğini kendisi uygular. Koyu/açık tema `OndaTheme.Mode` ile otomatik uyar.
- Düzenleme için bağlı özelliğin `set` erişimcisi bulunmalıdır. `DataTable` kaynaklarda kolon salt okunur değilse düzenlenebilir.

[← Kılavuz ana sayfası](README.md)
