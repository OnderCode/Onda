# Yazdırma ve önizleme

Onda, tablo ve belge çıktısı için bağımsız bir yazdırma altyapısı sunar: `OndaPrintDocument` ile belgeyi akıcı API'yle kurarsınız, `OndaPrintPreview` ile gölgeli A4 sayfalarda önizler, oradan yazıcıya ya da PDF'e gönderirsiniz. Ek bir rapor aracı gerekmez. Fatura, teslim fişi, liste dökümü gibi düz belgeler için tasarlanmıştır; rapor tasarımcısı değildir. Bütün örneklerde `using Onda;` var sayılır.

İçindekiler:

- [OndaPrintDocument](#ondaprintdocument)
- [OndaPrintTable ve OndaPrintColumn](#ondaprinttable-ve-ondaprintcolumn)
- [OndaPrintPreview](#ondaprintpreview)
- [Örnek: fatura](#örnek-fatura)
- [Sayfalama kuralları](#sayfalama-kuralları)
- İpuçları (sayfanın sonunda)

---

## OndaPrintDocument

Başlık, üst/alt bilgi ve bloklardan (başlık, paragraf, bilgi kutusu, tablo, resim, imza çizgileri) oluşan yazdırılabilir belge. Bloklar eklenme sırasıyla dizilir; her `Add...` metodu belgeyi döndürdüğü için zincirlenir. Ölçüler milimetredir, sayfa A4'tür.

![Tablodan üretilen belge](images/print-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var tablo = new OndaPrintTable()
    .AddColumn("Kod", 1)
    .AddColumn("Açıklama", 4)
    .AddColumn("Miktar", 1, HorizontalAlignment.Right, "N0")
    .AddColumn("Tutar", 1.5f, HorizontalAlignment.Right, "N2")
    .AddRow("STK-1000", "Çimento 50 kg torba", 120, 22740m)
    .AddRow("STK-1007", "İnşaat demiri Ø12 (12 m)", 18, 22320m);
tablo.TotalsRow = new object?[] { "", "Genel toplam", "", 45060m };

var belge = new OndaPrintDocument
{
    Title = "Teslim fişi",
    Subtitle = "TF-2026-000412",
    HeaderText = "Örnek Ticaret A.Ş.",
    FooterText = "Bu belge bilgilendirme amaçlıdır.",
    ShowPrintDate = true,
}
.AddKeyValues(("Müşteri", "Ege Yapı Ltd. Şti."), ("Tarih", "01.12.2026"))
.AddHeading("Kalemler")
.AddTable(tablo)
.AddSignatureLines("Teslim eden", "Teslim alan");

belge.Preview(this);   // ya da OndaPrintPreview.Show(this, belge);
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Title` | `string` | `""` | Belge başlığı. İlk sayfada büyük yazılır, sonraki sayfalarda küçük üst bilgi olur. Önizleme başlığı ve PDF dosya adı da buradan gelir (boşsa "Adsız belge"). |
| `Subtitle` | `string` | `""` | Başlığın altındaki açıklama satırı. |
| `HeaderText` | `string` | `""` | Her sayfanın sağ üstünde görünen metin (ör. şirket adı). |
| `FooterText` | `string` | `""` | Her sayfanın sol altında görünen metin. |
| `Landscape` | `bool` | `false` | Yatay A4 (297 × 210 mm). |
| `Margins` | `Padding` | `15, 20, 15, 20` | Kenar boşlukları, milimetre (sol, üst, sağ, alt). Üst ve alt bilgi bu boşluklara yazılır. |
| `ShowPageNumbers` | `bool` | `true` | Altbilgide "Sayfa 3 / 7". |
| `ShowPrintDate` | `bool` | `false` | Altbilgide yazdırma tarihi ve saati. |
| `PrintedAt` | `DateTime?` | `null` | Yazdırma tarihi; boşsa sayfalama anındaki saat kullanılır. |

### Bloklar ve metotlar
| Metot | Açıklama |
|---|---|
| `AddHeading(string)` | Başlık. Sayfa sonunda tek başına kalmaz. |
| `AddParagraph(string)` | Paragraf. Uzunsa sayfalara bölünür; satır sonları (`\n`) korunur. |
| `AddKeyValues(params (string Key, string Value)[])` | İki sütunlu bilgi kutusu (fatura başlığı: Müşteri, Tarih, Vade…). |
| `AddTable(OndaPrintTable)` | Tablo. Sığmazsa bölünür, başlık satırı yinelenir. |
| `AddImage(Image, float widthMm)` | Resim. Genişlik milimetredir, oran korunur, sayfadan büyükse küçültülür. Resmi siz yok edersiniz: önizleme kapanana kadar `Dispose` etmeyin. |
| `AddSignatureLines(params string[])` | Her etiket için bir imza çizgisi ve altında ad ("Teslim eden", "Teslim alan"). Çizgiler eşit aralıklı dağılır, en çok 75 mm. |
| `AddSpacer(float mm)` | Boşluk. Sayfanın başına düşerse yok sayılır. |
| `AddPageBreak()` | Zorunlu sayfa sonu. |
| `Preview(IWin32Window? owner = null)` | Önizlemeyi açar (`OndaPrintPreview.Show` kısayolu). |
| `CountPages()` | Sayfa sayısı. Her çağrıda yeniden sayfalar; sık çağırmayın. |
| `RenderPage(int pageIndex, int widthPx)` | Bir sayfayı beyaz zeminli küçük resim (`Bitmap`) olarak çizer. Bitmap'i çağıran yok eder. |

### Tablodan belge
| Metot | Açıklama |
|---|---|
| `OndaPrintDocument.FromGrid(OndaGrid grid, string title, bool? landscape = null)` | Tablonun (OndaGrid) o anki görünümünden belge üretir: görünen kolonlar sıralarıyla, filtre ve aramadan geçmiş sıralanmış satırlar, ekrandaki biçimlerle metinler. Kolonda toplam (`ShowTotal`) varsa toplam satırı eklenir. Altbaşlık kayıt sayısını ("120 kayıt" ya da süzülmüşse "37 / 120 kayıt") gösterir; yazdırma tarihi açıktır. |
| `OndaPrintDocument.FromListView(OndaListView list, bool? landscape = null)` | Hazır liste ekranının tablosundan belge üretir; başlık listenin `Title` değeridir. |

`landscape` verilmezse 7 ya da daha çok kolon olduğunda ya da kolonların toplam genişliği 760 pikseli geçtiğinde sayfa kendiliğinden yatay seçilir. Kolon genişlikleri tablodaki piksel genişliklerinden oransal ağırlık olarak alınır.

```csharp
// süzülmüş müşteri listesini önizle
var belge = OndaPrintDocument.FromGrid(musteriTablosu, "Müşteri listesi");
belge.HeaderText = "Örnek Ticaret A.Ş.";
OndaPrintPreview.Show(this, belge);

// OndaListView ile
OndaPrintDocument.FromListView(musteriListesi).Preview(this);
```

---

## OndaPrintTable ve OndaPrintColumn

Belgeye eklenen tablo: kolonlar, satırlar ve isteğe bağlı toplam satırı. Hücreler uzunsa kendi kolonunda alt satıra sarılır.

### Önemli özellikler
`OndaPrintTable`:

| Üye | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `List<OndaPrintColumn>` | boş | Kolonlar. |
| `Rows` | `List<object?[]>` | boş | Satırlar; eksik hücreler boş sayılır. |
| `TotalsRow` | `object?[]?` | `null` | Altta kalın çizgili toplam satırı. |
| `Zebra` | `bool` | `true` | Tek sıralı satırlar hafif gri boyanır. |
| `RepeatHeader` | `bool` | `true` | Tablo sayfalara bölününce başlık satırı her sayfada yinelenir. |
| `AddColumn(header, width = 1, align = null, format = null)` | metot | | Kolon ekler, tabloyu döndürür. |
| `AddRow(params object?[] cells)` | metot | | Satır ekler, tabloyu döndürür. |

`OndaPrintColumn` (kurucu: `new OndaPrintColumn(header, width = 1, align = null, format = null)`):

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Header` | `string` | `""` | Başlık metni. |
| `Width` | `float` | `1` | Oransal genişlik: kolonlar sayfa genişliğini bu oranlarla paylaşır. |
| `Align` | `HorizontalAlignment?` | `null` | Hizalama; boşsa sayısal değerler sağa, diğerleri sola yaslanır. |
| `Format` | `string?` | `null` | .NET biçim dizesi (`"N2"`, `"dd.MM.yyyy"`, `"0'%'"`). Metin hücrelerine uygulanmaz. |

Biçim verilmediğinde hücreler şöyle yazılır: tarih `dd.MM.yyyy` (saat varsa `dd.MM.yyyy HH:mm`), `bool` Evet/Hayır, ondalıklı sayılar `#,0.##`; hepsi geçerli kültürle.

---

## OndaPrintPreview

Baskı önizleme penceresi: gri zemin üzerinde gölgeli A4 sayfalar, solda sayfa küçük resimleri, üstte araç çubuğu. Sayfa kâğıdı temadan bağımsız beyazdır. Pencere bir `OndaForm`'dur.

![Baskı önizleme](images/print-acik-preview.png)

### Hızlı başlangıç
```csharp
using Onda;

// modal olarak açar; kapanınca ne yazdırma ne PDF zorunludur
OndaPrintPreview.Show(this, belge);

// ya da pencereyi kendiniz yönetin
using var onizleme = new OndaPrintPreview(belge);
onizleme.ShowDialog(this);
```

### Araç çubuğu
| Öğe | İşlev |
|---|---|
| Yazdır | Yazıcı ve sayfa aralığı seçtiren Windows yazdırma penceresini açar. Kurulu yazıcı yoksa uyarı verir. |
| PDF olarak kaydet | Dosya adı sorar ve belgeyi PDF yapar. Windows'taki "Microsoft Print to PDF" yazıcısını kullanır; bu yazıcı yoksa uyarı verir (Yazdır düğmesinden başka bir PDF yazıcısı seçilebilir). Önerilen dosya adı belge başlığıdır. |
| Dikey / Yatay | Belgeyi seçilen yönde yeniden sayfalar. Başlangıç yönü `Landscape` değerindendir. |
| Sayfaya sığdır / Genişliğe sığdır / %100 | Yakınlaştırma kipi. |
| Önceki / sonraki sayfa, "2 / 5" | Sayfa gezinme. |
| Sol şerit | Sayfa küçük resimleri; tıklayınca o sayfaya gider. |

### Klavye
| Tuş | İşlev |
|---|---|
| `PageUp` / `PageDown` | Önceki / sonraki sayfa. |
| `Home` / `End` | İlk / son sayfa. |
| `Ctrl+P` | Yazdır. |
| `Ctrl` + fare tekerleği | Yakınlaştırır / uzaklaştırır. |
| `Esc` | Önizlemeyi kapatır. |

---

## Örnek: fatura

Müşteri bilgi kutusu, kalem tablosu, toplam satırı, açıklama paragrafı ve imza çizgileriyle çok sayfalı bir fatura:

```csharp
using Onda;

OndaPrintDocument FaturaBelgesi(Fatura f)
{
    var t = new OndaPrintTable();
    t.AddColumn("#", 0.45f, HorizontalAlignment.Center);
    t.AddColumn("Kod", 1.15f);
    t.AddColumn("Açıklama", 4.2f);
    t.AddColumn("Miktar", 0.95f, HorizontalAlignment.Right, "N0");
    t.AddColumn("Birim fiyat", 1.4f, HorizontalAlignment.Right, "N2");
    t.AddColumn("KDV", 0.7f, HorizontalAlignment.Right, "0'%'");
    t.AddColumn("Tutar", 1.6f, HorizontalAlignment.Right, "N2");

    int sira = 1;
    foreach (var k in f.Kalemler)
        t.AddRow(sira++, k.StokKodu, k.Aciklama, k.Miktar, k.BirimFiyat, k.KdvOrani, k.Tutar);

    t.TotalsRow = new object?[] { "", "", "Genel toplam (KDV dahil)", "", "", "", f.GenelToplam };

    return new OndaPrintDocument
    {
        Title = "Fatura",
        Subtitle = f.No,
        HeaderText = "Örnek Ticaret A.Ş.",
        FooterText = "Bu belge örnek veridir.",
        ShowPrintDate = true,
        PrintedAt = f.DuzenlemeZamani,       // çıktı her seferinde aynı olsun
    }
    .AddKeyValues(
        ("Müşteri", f.MusteriUnvani),
        ("Fatura tarihi", f.Tarih.ToString("dd.MM.yyyy")),
        ("Adres", f.Adres),
        ("Vade tarihi", f.Vade.ToString("dd.MM.yyyy")))
    .AddHeading("Fatura kalemleri")
    .AddTable(t)
    .AddParagraph($"Ara toplam {f.AraToplam:N2} ₺, KDV {f.Kdv:N2} ₺.")
    .AddSignatureLines("Teslim eden", "Teslim alan");
}

faturaYazdirButonu.Click += (_, _) => FaturaBelgesi(secili).Preview(this);
```

---

## Sayfalama kuralları

Belge A4 sayfalara şu kurallarla bölünür:

- **Satır bölünmez:** tablo satırı ya da paragraf satırı iki sayfaya yarım düşmez; uzun hücre önce kendi satırı içinde sarılır.
- **Başlık tekrarı:** tablo sayfalara bölünürse başlık satırı her yeni sayfanın başında yinelenir (`RepeatHeader`).
- **Başlık yalnız kalmaz:** `AddHeading` başlığı ve tablonun başlık satırı, kendinden sonraki içerikle aynı sayfada tutulur; sayfa sonunda tek başına bırakılmaz.
- **Toplam satırı yalnız kalmaz:** `TotalsRow` ile son veri satırı birlikte taşınır; toplam tek başına yeni sayfaya düşmez.
- **Paragraf:** uzun paragraf sayfalara bölünür; ilk iki ve son iki satır birlikte kalır (tek satırlık "yetim" kalmaz).
- **Boşluk:** `AddSpacer` sayfanın başına düşerse atlanır; `AddPageBreak` her zaman yeni sayfa açar.
- **Yatay sayfa:** `Landscape` ile belirlenir; `FromGrid` ve `FromListView` kolon sayısına ve genişliğine göre kendisi seçer. Önizlemede kullanıcı yönü değiştirebilir.

---

## İpuçları

- **Birim milimetredir:** `Margins`, `AddSpacer` ve `AddImage` genişliği piksel değil mm'dir. A4 dikeyde varsayılan boşluklarla içerik genişliği 180 mm'dir.
- **Tarihi sabitleyin:** `ShowPrintDate` açıkken `PrintedAt` boşsa sayfalama anındaki saat yazılır. Aynı çıktıyı yeniden üretmeniz gerekiyorsa (arşiv, test) `PrintedAt` verin.
- **Küçük resim:** `RenderPage(0, 420)` belgenin ilk sayfasını önizleme kartı ya da e-posta eki için `Bitmap` yapar; kullandıktan sonra `Dispose` edin. Sayfa sayısını `CountPages()` verir.
- **Resim sahipliği:** `AddImage` ile eklenen resmi önizleme ya da yazdırma bitene kadar yok etmeyin.
- **Belge her seferinde yeniden kurulur:** veri değişince belgeyi yeniden oluşturun. `CountPages` ve `RenderPage` her çağrıda yeniden sayfalar; döngüde çağırmayın.
- **Metinler:** önizleme düğmeleri, uyarılar ve "Sayfa 3 / 7" gibi metinler `OndaStrings` içindedir (`PrintPreviewTitle`, `PrintSavePdf`, `PrintNoPdfPrinter` vb.).

---

[← Kılavuz ana sayfası](README.md)
