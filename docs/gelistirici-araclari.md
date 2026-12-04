# Geliştirici araçları

Onda 1.6 ile gelen ve doğrudan bir ekran bileşeni olmaktan çok uygulamanızın altyapısını güçlendiren özellikler: milyonlarca satırı belleğe almadan gösteren **sunucu modlu tablo**, sınıftan form ve kolon üreten **kaynak üretici**, formun her yerinde çalışan **geri al / yinele**, JSON **tema dosyaları** ve sıfırdan çizilmiş **kod düzenleyici**. Bütün örneklerde `using Onda;` var sayılır.

- [Sunucu modlu tablo (SetDataProvider)](#sunucu-modlu-tablo-setdataprovider)
- [Kaynak üretici ([OndaForm])](#kaynak-üretici-ondaform)
- [Geri al ve yinele (OndaUndo)](#geri-al-ve-yinele-ondaundo)
- [Tema dosyaları (OndaThemeTokens)](#tema-dosyaları-ondathemetokens)
- [OndaCodeEditor](#ondacodeeditor)

---

## Sunucu modlu tablo (SetDataProvider)

`OndaGrid` normalde bütün satırları bellekte tutar; bu, birkaç yüz bin satıra kadar rahattır. Daha büyük tablolar (sipariş geçmişi, hareket kayıtları, log) için **sunucu modu** satırları sayfa sayfa ister: kaydırdıkça görünen sayfa arka planda gelir, henüz gelmemiş satırlar iskelet olarak çizilir. Filtre satırı, başlıktan sıralama ve arama kutusu bir sorguya (`OndaDataQuery`) dönüşür ve veri kaynağına gider.

![Sunucu modu](images/server-acik.png)

### Hızlı başlangıç: EF Core
```csharp
using Onda;

grid.Columns.Add(new OndaGridColumn(nameof(Siparis.No), "No", 110));
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Musteri), "Müşteri", 220) { Fill = true });
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Tarih), "Tarih", 110, OndaColumnKind.Date));
grid.Columns.Add(new OndaGridColumn(nameof(Siparis.Tutar), "Tutar", 130, OndaColumnKind.Money) { ShowTotal = true });

var db = new SatisContext();
grid.SetDataProvider(new OndaQueryableDataProvider<Siparis>(db.Siparisler.AsNoTracking()), pageSize: 100);
```

`OndaQueryableDataProvider<T>` sorguyu bir LINQ ifade ağacına çevirir (`Where`, `OrderBy`, `Skip`, `Take`, toplamlar için `Sum`). Değerler parametre olarak gider; SQL'i EF Core üretir, veritabanında çalışır. Toplam satır sayısı aynı filtre için bir kez sorulur ve önbelleğe alınır.

Bellekteki bir liste için `OndaListDataProvider<T>` kullanın; kendi servisiniz (REST, saklı yordam, dosya) için `IOndaDataProvider<T>` arayüzünü yazın:

```csharp
sealed class SiparisServisi : IOndaDataProvider<Siparis>
{
    public async Task<OndaDataPage<Siparis>> FetchAsync(OndaDataQuery query, CancellationToken ct)
    {
        // query.Skip, query.Take, query.Sorts, query.Filters, query.Search, query.TotalColumns
        var cevap = await api.SiparisleriGetirAsync(query.Skip, query.Take, query.Sorts, query.Filters, query.Search, ct);
        return new OndaDataPage<Siparis>(cevap.Satirlar, cevap.ToplamSatir, cevap.Toplamlar);
    }
}
```

### Nasıl çalışır
- **Sayfa önbelleği (`OndaPageCache<T>`):** gelen sayfalar saklanır, kaydırma yönünde bir sonraki sayfa önceden istenir, artık görünmeyen sayfaların istekleri iptal edilir (`CancellationToken`). Filtre değişince eski sorgunun sonuçları yok sayılır; yanlış sayfa ekrana gelmez.
- **İskelet satırlar:** henüz gelmemiş satırlar parıltılı yer tutucu olarak çizilir; tablo hiçbir an donmaz.
- **Hata satırı:** veri kaynağı istisna fırlatırsa tablonun altında "Yeniden dene" düğmeli bir hata satırı çıkar. Koddan `grid.RetryDataLoad()`.
- **Filtre ifadeleri:** filtre satırına yazılan ifadeler (`OndaFilterTerm`) kolonun türüne göre sorguya dönüşür. Metin: `ege` (içerir), `ist*` (ile başlar), `=Ankara` (tam eşit). Sayı: `>1000`, `<>0`, `100..500`. Tarih: `03.2026`, `>=01.01.2026`, `01.01.2026..31.03.2026`. Mantıksal: evet/hayır.
- **Türkçe arama:** bellekteki kaynaklarda "ibrahim" "İbrahim"i bulur. Veritabanında karşılaştırmayı veritabanının harmanlaması (collation) yapar; `TextMode = OndaTextMode.Database` bunu açıkça seçer.

### Önemli üyeler
| Üye | Açıklama |
|---|---|
| `grid.SetDataProvider(provider, pageSize)` | Sunucu modunu açar. `pageSize` bir istekte gelen satır sayısıdır (varsayılan 100). |
| `grid.ClearDataProvider()` | Normal (bellekteki) moda döner. |
| `grid.IsServerMode` | Sunucu modunda mı? |
| `grid.ServerQuery` | Şu anki sorgu (sıralama, filtreler, arama). Dışa aktarma ya da rapor için aynı sorguyu kullanabilirsiniz. |
| `grid.ServerStats` | Yüklü sayfa, bekleyen istek, önbellek isabeti, iptal ve son istek süresi. |
| `grid.RetryDataLoad()` | Hatalı isteği yeniden dener. |
| `OndaQueryableDataProvider<T>.KeyColumn` | Kararlı sıralama için birincil anahtar kolonu (aynı tarihli satırlar sayfalar arasında yer değiştirmez). |
| `OndaQueryableDataProvider<T>.Invalidate()` | Veri değişince önbelleğe alınan toplam satır sayısını ve toplamları sıfırlar. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `DataLoading` | Bir sayfa istenmeden hemen önce. |
| `DataLoaded` | Sayfa geldi. `e.ElapsedMs`, `e.Rows`, `e.TotalCount`. |
| `DataError` | Veri kaynağı hata verdi. `e.Error` istisnadır. |

### İpuçları
- Kolonun `Field` adı veri sınıfındaki özellik adıyla aynı olmalı; sıralama ve filtre bu adla ifade ağacına çevrilir. `Musteri.Unvan` gibi iç içe yollar da çalışır.
- Toplam satırındaki değerler (`ShowTotal = true`) bütün filtrelenmiş veri üzerinden veritabanında hesaplanır, yalnız görünen sayfadan değil.
- Demo uygulamasının "Sunucu modu (1M satır)" sayfası 1.000.000 satırla, yapay gecikme ve hata denemesiyle bu akışı gösterir. Ölçümler `tests/Onda.Benchmarks` (BenchmarkDotNet) içindedir.

---

## Kaynak üretici ([OndaForm])

Bir veri sınıfına öznitelik yazın; kayıt formu ve tablo kolonları **derleme anında** üretilsin. Çalışma anında yansıma (reflection) yoktur; kırpma (trimming) ve AOT ile uyumludur. Üretici `Onda.WinForms` paketinin içinde gelir, ayrıca bir şey kurmanız gerekmez.

![Kaynak üretici](images/generator-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

[OndaForm(Title = "Personel", Columns = 2)]
public sealed class Personel
{
    [OndaField("Ad soyad", Required = true, Group = "Kimlik")]
    [OndaColumn(Width = 150, Fill = true)]
    public string AdSoyad { get; set; } = "";

    [OndaField("T.C. kimlik no", Kind = OndaFieldKind.Tckn, Group = "Kimlik")]
    [OndaColumn(Hidden = true)]
    public string Tckn { get; set; } = "";

    [OndaField(Kind = OndaFieldKind.Choice, Group = "Görev",
        Choices = new[] { "Muhasebe", "Satış", "Bilgi İşlem" })]
    public string Departman { get; set; } = "";

    [OndaField("Brüt maaş", Group = "Ücret", Help = "Aylık, vergiler dahil")]
    [OndaColumn(Width = 120, Total = true)]
    public decimal BrutMaas { get; set; }

    public PersonelDurum Durum { get; set; }   // enum: açılır liste olur
}
```

Derleyici `PersonelOndaForm` adlı statik bir sınıf üretir:

```csharp
PersonelOndaForm.Configure(grid);            // tablo kolonları
PersonelOndaForm.Configure(listView);        // OndaListView kolonları

var yeni = new Personel();
if (PersonelOndaForm.Edit(this, yeni, isNew: true, title: "Yeni personel"))
    liste.Add(yeni);                         // Kaydet'e basıldı, doğrulama geçti
```

### Akıllı varsayılanlar
Öznitelik yazmadığınız özellikler de forma girer; tür ve addan uygun alan seçilir:

| Özellik | Üretilen alan |
|---|---|
| `string` | Metin kutusu. Adı `Eposta`/`Email` ise e-posta, `Telefon`/`Cep`/`Gsm` ise telefon, `Iban` ise IBAN, `Tckn`/`KimlikNo` ise TCKN, `Vkn`/`VergiNo` ise VKN. |
| `int`, `long` | Tam sayı |
| `decimal`, `double` | Ondalık; adı `Tutar`, `Bakiye`, `Fiyat`, `Maas`, `Ucret`, `Borc` gibi ise para |
| `DateTime` | Tarih seçici |
| `bool` | Anahtar (`OndaSwitch`) |
| `enum` | Açılır liste (`Choices` ile Türkçe adlar verebilirsiniz) |
| `string` (uzun metin) | Adı `Aciklama`, `Not`, `Adres`, `Yorum` gibi ise çok satırlı alan; `Sifre`/`Parola` ise parola. |
| Etiket | `[OndaField("…")]` yoksa özellik adı kelimelere ayrılır: `DogumTarihi` → "Dogum tarihi". Türkçe harfler için etiketi kendiniz yazın: `[OndaField("Doğum tarihi")]`. |

### Öznitelikler
| Öznitelik | Önemli özellikler |
|---|---|
| `[OndaForm]` | `Title` (form başlığı), `Columns` (form kolon sayısı, 1–4) |
| `[OndaField]` | `Label`, `Kind` (`Text`, `Multiline`, `Password`, `Email`, `Phone`, `Iban`, `Tckn`, `Vkn`, `Integer`, `Decimal`, `Money`, `Date`, `Bool`, `Choice`), `Required`, `ReadOnly`, `Group` (bölüm başlığı), `Span` (bütün satır), `Choices`, `Suffix` ("gün", "adet"), `Help`, `Order` |
| `[OndaColumn]` | `Header`, `Width`, `Fill`, `Total`, `Hidden`, `Format`, `Kind` (`Text`, `Number`, `Money`, `Date`, `Check`, `Badge`, `Progress`), `Order` |
| `[OndaIgnore]` | Özelliği formdan ve tablodan çıkarır. |

### Tanılar
Hatalı kullanımda Visual Studio derleme sırasında uyarır:

| Kod | Anlamı |
|---|---|
| ONDA001 | Desteklenmeyen özellik türü (alan atlanır) |
| ONDA002 | `Choice` alanında seçenek yok |
| ONDA003 | Aynı `Order` iki kez kullanılmış |
| ONDA004 | Özelliğin `set`'i yok (salt okunur gösterilir) |
| ONDA005 | `Kind` özellik türüyle uyuşmuyor (ör. `int` üzerinde `Email`) |
| ONDA006 | `Columns` 1–4 dışında |
| ONDA007 | Sınıf kullanılamaz (soyut, genel tip ya da iç içe özel sınıf) |
| ONDA008 | `Choices` yok sayıldı (alan seçim alanı değil) |
| ONDA009 | `Choices` sayısı enum üyeleriyle uyuşmuyor |
| ONDA010 | Projede `Onda.WinForms` başvurusu yok |
| ONDA011 | Düzenlenebilir özellik yok |

### İpuçları
- Üretilen kodu görmek için Visual Studio'da Çözüm Gezgini → Bağımlılıklar → Çözümleyiciler → `Onda.Generators` altına bakın ya da `PersonelOndaForm.GeneratedSource` dizesini okuyun.
- Üretilen kod C# 7.3 ile uyumludur; .NET Framework 4.8 projelerinde de çalışır.
- `Multiline` alanlar şimdilik tek satırlı metin kutusu olarak üretilir.

---

## Geri al ve yinele (OndaUndo)

Tek satırla formun her yerinde Ctrl+Z / Ctrl+Y (ve Ctrl+Shift+Z) çalışır. Onda giriş alanları (metin, sayı, tarih, seçim, anahtar, etiket, renk…) otomatik izlenir; geri alınan değer odaklanır ve kısa bir vurguyla gösterilir. Art arda yazılan harfler tek adımda birleşir.

![Geri al ve yinele](images/undo-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

public partial class MusteriForm : OndaForm
{
    readonly OndaUndoSession _undo;

    public MusteriForm()
    {
        InitializeComponent();
        _undo = OndaUndo.Attach(this);                       // formdaki bütün Onda girişleri
        OndaUndo.BindButtons(geriAl, yinele, _undo.Stack);   // düğmeler etkin/pasif ve ipucu ("Geri al: Ünvan")
    }

    void Kaydet()
    {
        // ... kaydet
        _undo.Stack.MarkSaved();      // IsDirty = false
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_undo.Stack.IsDirty && !OndaMessageBox.Ask(this, "Kaydedilmemiş değişiklikler var. Çıkılsın mı?"))
            e.Cancel = true;
        base.OnFormClosing(e);
    }
}
```

`OndaEditForm<T>` (ve kaynak üreticinin `Edit` metodu) geri al / yinelemeyi kendisi bağlar. `OndaGrid` hücre düzenlemelerini ve satır taşımalarını aynı yığına yazar. Araç çubuğunda hazır eylemler için `OndaAction.Undo` / `OndaAction.Redo`.

### Kendi işleminizi kaydetme
Kod içinden yapılan değişiklikleri (satır silme, toplu güncelleme) `IOndaUndoable` ile yığına ekleyin:

```csharp
sealed class SatirSil : IOndaUndoable
{
    readonly IList<Kalem> _liste; readonly Kalem _kalem; readonly int _sira;
    public SatirSil(IList<Kalem> liste, Kalem kalem) { _liste = liste; _kalem = kalem; _sira = liste.IndexOf(kalem); }
    public string Name => "Kalem sil";
    public void Redo() => _liste.Remove(_kalem);
    public void Undo() => _liste.Insert(_sira, _kalem);
}

_undo.Stack.Do(new SatirSil(kalemler, secili));   // uygular ve kaydeder

using (_undo.Stack.BeginGroup("İskonto uygula"))  // içindekiler tek adımda geri alınır
{
    foreach (var k in kalemler) _undo.Stack.Do(new IskontoUygula(k, 0.10m));
}
```

### Önemli üyeler
| Üye | Açıklama |
|---|---|
| `OndaUndo.Attach(root, stack?)` | `root` altındaki Onda girişlerini izler; bir `OndaUndoSession` döndürür. Sonradan eklenen kontroller için `session.Rescan()`. |
| `session.Suppress()` | `using` bloğu içindeki değişiklikler kaydedilmez (ör. kayıt yüklerken). |
| `stack.Do(cmd)` / `Record(cmd)` | `Do` uygular ve kaydeder; `Record` zaten uygulanmış işlemi kaydeder. |
| `stack.Undo()` / `Redo()` | Bir adım geri / ileri. |
| `stack.CanUndo`, `CanRedo`, `UndoText`, `RedoText` | Düğme durumları ve ipuçları için. |
| `stack.IsDirty`, `MarkSaved()` | Kaydedilmemiş değişiklik takibi. |
| `stack.History` | Adım listesi (ad, zaman, geri alınmış mı). |
| `stack.Limit`, `MergeWindow` | En fazla adım sayısı (varsayılan 100) ve art arda yazılan harfleri birleştirme süresi (varsayılan 0,8 sn). |
| `stack.Changed` | Yığın değişince. |

---

## Tema dosyaları (OndaThemeTokens)

Temanın bütün değerleri (açık ve koyu palet, vurgu rengi, köşe yuvarlaklığı, yazı tipi, sıklık) tek bir nesnede, `OndaThemeTokens`'ta toplanır ve JSON olarak kaydedilir. Kurumsal temanızı bir kez tasarlayıp bütün uygulamalarınıza dosyayla dağıtabilirsiniz.

![Tema düzenleyici](images/themeedit-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

// uygulama açılırken
OndaTheme.LoadFile(Path.Combine(AppContext.BaseDirectory, "kurumsal.onda-theme.json"));   // dosya yoksa false

// şu anki temayı dosyaya yazmak
OndaTheme.SaveFile(@"C:\Temalar\kurumsal.onda-theme.json");

// kod içinden
OndaThemeTokens t = OndaTheme.Export();
t.Radius = 10;
t.Density = OndaDensity.Compact;
t.Light.Primary = Color.FromArgb(14, 116, 144).ToArgb();   // palet renkleri ARGB tamsayıdır
OndaTheme.Apply(t);

string json = t.ToJson();
if (OndaThemeTokens.TryFromJson(json, out var okunan)) OndaTheme.Apply(okunan);
```

### Sıklık (Density)
`OndaDensity.Compact`, `Normal`, `Comfortable` satır yüksekliklerini ve iç boşlukları birlikte ölçekler. Çok veri gösteren ekranlarda (muhasebe, depo) `Compact`, dokunmatik ve sunum ekranlarında `Comfortable` uygundur.

### Kontrast denetimi
Tema düzenleyici ve `OndaThemeTokens` WCAG kontrast oranını hesaplar: vurgu rengi üzerindeki beyaz yazı, zemin üzerindeki metin ve soluk metin için 4,5:1 altına düşen eşleşmeler uyarı olarak gösterilir. Koyu temada vurgu rengi, beyaz yazıyla 4,5:1 oranını koruyacak kadar açılır.

### Tema düzenleyici
Demo uygulamasındaki "Tema düzenleyici" sayfası bir tema tasarım aracıdır: hazır temalar, renk seçiciler, köşe ve sıklık ayarı, canlı önizleme (tablo, form, düğmeler, bildirimler), kontrast uyarıları, JSON'u panoya kopyalama ve dosyaya kaydetme. Ürettiği dosyayı `OndaTheme.LoadFile` ile doğrudan kullanabilirsiniz.

---

## OndaCodeEditor

SQL sorguları, JSON ayarları, rapor şablonları ve kural ifadeleri için sıfırdan çizilmiş kod düzenleyici. Dış bileşen (Scintilla, Monaco, WebView) gerektirmez; temaya uyar.

![OndaCodeEditor](images/code-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var sql = new OndaCodeEditor
{
    Language = OndaCodeLanguage.Sql,
    Text = "SELECT Unvan, Bakiye\nFROM Cari\nWHERE Bakiye > 0\nORDER BY Bakiye DESC;",
    Dock = DockStyle.Fill,
};

// otomatik tamamlama: tablo ve kolon adları
sql.CompletionProvider = ctx =>
    tablolar.Select(t => new OndaCompletionItem(t.Ad, OndaCompletionKind.Table, $"{t.KolonSayisi} kolon"))
        .Concat(new[] { new OndaCompletionItem("SUM", OndaCompletionKind.Function) { InsertText = "SUM(" } });

// hata işaretleri (satır, kolon, uzunluk, mesaj)
sql.SetMarkers(new[] { new OndaCodeMarker(3, 7, 6, "Bilinmeyen kolon: Bakiye", OndaMarkerSeverity.Error) });
```

### Özellikler
- **Renklendirme:** `Sql`, `Json`, `CSharp`, `Xml`, `PlainText`.
- **Düzenleme:** satır numaraları, otomatik girinti, parantez/tırnak eşleme (`AutoClosePairs`), sekme genişliği (`TabSize`, `InsertSpaces`), Ctrl+/ ile satır yorumlama, Alt+↑/↓ ile satır taşıma, Ctrl+D ile satır çoğaltma, geri al/yinele.
- **Bul ve değiştir:** Ctrl+F / Ctrl+H, Türkçe duyarsız eşleşme ("ı"/"I", "i"/"İ"), eşleşme sayısı. Ctrl+G ile satıra git.
- **Tamamlama:** Ctrl+Space ya da yazarken (`AutoComplete`); `OndaCompletionContext` imleçteki kelimeyi, satırı ve dili verir.
- **İşaretler:** hata, uyarı ve bilgi için dalgalı alt çizgi; üzerine gelince ipucu.
- **IME** (Japonca, Çince giriş) ve ekran okuyucu desteği.

### Önemli üyeler
| Üye | Açıklama |
|---|---|
| `Language` | Renklendirme dili. |
| `Text`, `SelectionStart`, `SelectionLength`, `Select(start, length)` | Metin ve seçim. |
| `ReadOnly`, `ShowLineNumbers` | Görünüm. |
| `Find`, `FindCount`, `Replace`, `ReplaceAll`, `GoToLine` | Koddan arama ve gezinme. |
| `ShowFind(replace)`, `ShowGoTo()`, `ShowCompletion()` | Hazır pencereleri açar. |
| `CaretMoved` | İmleç hareket edince (durum çubuğunda "Satır 12, Kolon 4" için). |

### İpuçları
- Satır kaydırma (word wrap) yoktur; uzun satırlar yatay kaydırılır.
- Büyük dosyalarda (on binlerce satır) yalnız görünen satırlar renklendirilir.

[← Kılavuz ana sayfası](README.md)
