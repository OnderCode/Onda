# İçe aktarma, ayarlar ve zengin metin

Bu sayfa üç şeyi anlatır: CSV / Excel dosyasından kayıt alma, kullanıcı tercihlerini saklama ve zengin metin düzenleyici.

## CSV ve Excel içe aktarma

En kısa yol hazır pencere. Kullanıcı dosyayı seçer ya da sürükler, sütunları eşleştirir, hatalı satırları görür:

```csharp
class Urun
{
    [Required] public string Kod { get; set; } = "";
    [Display(Name = "Ürün Adı")] public string UrunAdi { get; set; } = "";
    public decimal BirimFiyat { get; set; }
    public DateTime? SonSatinAlma { get; set; }
}

IReadOnlyList<Urun>? liste = OndaImportDialog.Show<Urun>(this);
if (liste != null) grid.DataSource = liste.ToList();   // vazgeçilirse null
```

Pencere:

- Dosya alanı `.csv`, `.txt`, `.tsv` ve `.xlsx` kabul eder. Ayraç (`; , sekme |`) ve kodlama (UTF-8, BOM'lu UTF-8/UTF-16, Windows-1254) kendiliğinden anlaşılır.
- Excel dosyasında birden çok sayfa varsa sayfa seçici görünür.
- İlk 50 satır önizlenir; hatalı satırlar kırmızı, eşlenmeyen sütunlar soluk görünür.
- Sağdaki listede her dosya sütunu için hedef özellik seçilir. Başlıklar özellik adına ya da `[Display(Name)]` / `[DisplayName]` değerine göre otomatik eşleşir (Türkçe harf, boşluk ve işaret duyarsız: "Ürün Adı" → `UrunAdi`).
- "İçe aktar (n satır)" yalnız hatasız satırları aktarır.

Zorunlu alan ve doğrulama kuralları üçüncü parametreyle eklenir:

```csharp
var liste = OndaImportDialog.Show<Musteri>(this, m => m
    .Require("Unvan")
    .Validate("Tckn", OndaRules.Tckn, "TC kimlik no geçersiz")
    .Validate("Eposta", OndaRules.Email));
```

`[Required]` ile işaretli özellikler zaten zorunludur.

### Değer çevirisi

| Hedef tür | Kabul edilenler |
|---|---|
| `decimal`, `double`, `int`… | `1.234,56`, `1,234.56`, `1234.5`, `12,5 ₺`, `(5)`, `5-`; tam sayı hedefinde ondalıklı değer hatadır |
| `DateTime` | `15.03.2023`, `15/03/2023`, `2023-03-15`, saatli biçimler, Excel tarih hücresi |
| `bool` | evet/hayır, doğru/yanlış, true/false, yes/no, 1/0 |
| `enum` | ad (büyük/küçük harf ve Türkçe karakter duyarsız) ya da sayı |
| `Guid`, `TimeSpan`, `string`, Nullable'lar | olduğu gibi |

`1.234` gibi belirsiz yazımlarda varsayılan Türkçe okunur (binlik ayracı nokta, yani 1234). İngilizce okumak için `mapper.Culture = new CultureInfo("en-US")` verin.

### Pencere olmadan

Aynı motoru kendi ekranınızda da kullanabilirsiniz:

```csharp
OndaTable tablo = OndaCsv.ReadFile("urunler.csv");                  // ya da OndaXlsxReader.Read("urunler.xlsx")
var eslestirici = new OndaImportMapper<Urun>();
OndaImportResult<Urun> sonuc = eslestirici.Map(tablo);              // eşleştirme: AutoMap(tablo.Headers)

foreach (var hata in sonuc.Errors)                                   // Row (başlık = 1), Column, Message
    Console.WriteLine(hata);                                         // "Satır 4, Fiyat: 'abc' değeri sayı olarak okunamadı."
var kayitlar = sonuc.Items;                                          // hatasız satırlar
```

`OndaXlsxReader` yalnız `System.IO.Compression` ve `System.Xml` kullanır (harici paket yok). Birden çok sayfa için `Open` ile açıp `SheetNames`, `ReadSheet(ad)` kullanın. Birleşik hücreler açılmaz; formüllerin son hesaplanan değeri okunur. `OndaCsv.Write` / `WriteFile` tabloyu geri yazar (varsayılan ayraç `;`, Excel'in Türkçe karakterleri doğru açması için BOM'lu UTF-8).

## Ayarları saklama

`OndaSettingsStore` uygulama adına göre `%LOCALAPPDATA%\<Uygulama>\onda-settings.json` dosyasını yönetir:

```csharp
var ayar = OndaSettingsStore.Default;           // çalışan uygulamanın adı; OndaSettingsStore.ForApp("Adim") ile değiştirilebilir
ayar.SetInt("sayfaBoyutu", 50);
int n = ayar.GetInt("sayfaBoyutu", 25);          // yoksa 25
ayar.SetObject("filtre", new Dictionary<string, object?> { ["durum"] = "Açık", ["gun"] = 30 });
```

Yazma atomiktir (geçici dosya + değiştirme), dosya bozulmuşsa sessizce sıfırlanır (eski içerik `.bak` olarak kalır), yazma hataları uygulamayı düşürmez.

### Pencere, tablo, bölücü ve sekme

```csharp
public MainForm()
{
    InitializeComponent();
    OndaPersist.Attach(this, "main");            // konum, boyut, büyütülmüş durum
    OndaPersist.Attach(grid, "main.grid");       // kolon sırası, genişlik, görünürlük, sıralama
    OndaPersist.Attach(split, "main.split");     // ayırıcı konumu
    OndaPersist.Attach(tabs, "main.tabs");       // seçili sekme
}
```

- `Attach`'i `InitializeComponent`'ten sonra çağırın. Kayıt pencere kapanırken ve taşıma/boyutlandırma bitince yazılır.
- Kayıtlı konum artık hiçbir ekranda görünmüyorsa (ekran çıkarıldı, çözünürlük düştü) pencere birincil ekrana ortalanır; boyut ekrana sığacak şekilde kısılır (`OndaPersist.FitToScreens`).
- Grid düzeni kolonlar oluştuktan sonra uygulanır; veri sonradan bağlansa da çalışır. "Varsayılana dön" koddaki ilk düzene döner.
- Kendi deponuzu kullanmak için her `Attach`'in üçüncü parametresine `OndaSettingsStore` verin.

## Zengin metin düzenleyici

```csharp
var editor = new OndaRichTextEditor { Dock = DockStyle.Fill };
editor.ContentChanged += (_, _) => kaydetDugmesi.Enabled = true;
editor.Rtf = kayitliRtf;           // ya da editor.Text = "düz metin"
string rtf  = editor.Rtf;          // biçimli saklama
string html = editor.Html;         // yalnız okunur, basit HTML
```

Araç çubuğu: kalın, italik, altı çizili, üstü çizili, yazı boyutu (±1 punto), yazı rengi (`OndaColorPicker`), madde işareti, sola/ortaya/sağa hizalama, geri al, yinele. Kısayollar: Ctrl+B, Ctrl+I, Ctrl+U. Koddan: `ToggleStyle`, `ChangeFontSize`, `SetTextColor`, `ToggleBullet`, `SetAlignment`, `Undo`, `Redo`. `ReadOnly` ve `ToolbarVisible` özellikleri vardır.

**HTML çıktısının sınırları.** `Html` (ve statik `OndaRichTextEditor.RtfToHtml`) yalnız şunları aktarır: paragraf, satır sonu, kalın, italik, altı çizili, üstü çizili, yazı rengi, belge varsayılanından farklı yazı boyutu, hizalama ve madde işaretli liste. Yazı tipi ailesi, tablo, resim, numaralı liste, girinti ve köprü hedefi aktarılmaz (köprü metni kalır). Tema yazı rengiyle yazılmış metin renksiz sayılır.

**Tema notu.** `RichTextBox` yazı rengini bütün metne uyguladığı için tema değişince açıkça renklendirilmiş metin de tema yazı rengine döner.
