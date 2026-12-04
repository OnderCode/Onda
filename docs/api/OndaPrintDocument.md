# OndaPrintDocument

Yazdırılabilir belge: başlık, üst/alt bilgi ve akıcı API ile eklenen bloklar (başlık, paragraf, bilgi kutusu, tablo, resim, imza çizgileri). Bağımlılıksızdır; [`OndaPrintPreview.Show`](OndaPrintPreview.md) ile önizlenir, oradan yazıcıya ya da PDF'e gider. `var doc = new OndaPrintDocument { Title = "Fatura", HeaderText = "Örnek A.Ş." } .AddKeyValues(("Fatura no", "FTR-001"), ("Tarih", "01.03.2026")) .AddTable(table) .AddSignatureLines("Teslim eden", "Teslim alan"); OndaPrintPreview.Show(this, doc);`

**Paket:** `Onda.WinForms`  
**Kılavuz:** [yazdirma › OndaPrintDocument](../yazdirma.md#ondaprintdocument)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `FooterText` | `string` | `""` | Her sayfanın sol altında görünen metin. |
| `HeaderText` | `string` | `""` | Her sayfanın sağ üstünde görünen metin (ör. şirket adı). |
| `Landscape` | `bool` | `false` | Yatay (A4 297 × 210 mm) sayfa. |
| `Margins` | `Padding` |  | Kenar boşlukları, milimetre. Varsayılan: sol/sağ 15, üst/alt 20 (üst ve alt bilgi bu boşluklara yazılır). |
| `PrintedAt` | `DateTime?` |  | Yazdırma tarihi; boşsa sayfalama anındaki saat kullanılır (testler ve yeniden üretilebilir çıktılar için). |
| `ShowPageNumbers` | `bool` | `true` | Altbilgide "Sayfa 3 / 7" yazılsın. |
| `ShowPrintDate` | `bool` | `false` | Altbilgide yazdırma tarihi ve saati yazılsın. |
| `Subtitle` | `string` | `""` | Başlığın altındaki açıklama satırı. |
| `Title` | `string` | `""` | Belge başlığı (ilk sayfanın başında büyük yazılır; sonraki sayfalarda küçük üst bilgi olur). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddHeading(string text) → OndaPrintDocument` | Başlık ekler (sayfa sonunda tek başına kalmaz). |
| `AddImage(Image image, float widthMm) → OndaPrintDocument` | Resim ekler; genişlik milimetredir, oran korunur, sayfadan büyükse küçültülür. Resmin sahibi çağıran koddur: önizleme kapanana kadar yok etmeyin. |
| `AddKeyValues(params ValueTuple<string, string>[] items) → OndaPrintDocument` | İki sütunlu bilgi kutusu ekler (ör. fatura başlığı: Müşteri, Tarih, Vade…). |
| `AddPageBreak() → OndaPrintDocument` | Zorunlu sayfa sonu ekler. |
| `AddParagraph(string text) → OndaPrintDocument` | Paragraf ekler; uzunsa sayfalara bölünür, satır sonları (\n) korunur. |
| `AddSignatureLines(params string[] labels) → OndaPrintDocument` | İmza çizgileri ekler (ör. "Teslim eden", "Teslim alan"): her etiket için çizgi ve altında ad. |
| `AddSpacer(float mm) → OndaPrintDocument` | Boşluk ekler (milimetre); sayfanın başına düşerse yok sayılır. |
| `AddTable(OndaPrintTable table) → OndaPrintDocument` | Tablo ekler; sayfaya sığmazsa bölünür ve başlık satırı yinelenir. |
| `CountPages() → int` | Belgenin sayfa sayısı (A4, [`Landscape`](OndaPrintDocument.md) ayarına göre). Her çağrıda yeniden sayfalar; sık çağırmayın. |
| `FromGrid(OndaGrid grid, string title, bool? landscape = null) → OndaPrintDocument` *(statik)* | Grid'in o anki görünümünden belge üretir: görünen kolonlar (sıralarıyla), filtre ve aramadan geçmiş, sıralanmış satırlar, ekrandaki biçimlerle (para, sayı, tarih) ve alt satırda toplam varsa toplam satırıyla. Kolonlar çoksa sayfa yatay olur. |
| `FromListView(OndaListView list, bool? landscape = null) → OndaPrintDocument` *(statik)* | Hazır liste ekranının tablosundan belge üretir ([`FromGrid`](OndaPrintDocument.md)). |
| `Preview(IWin32Window owner = null)` | Önizleme penceresini açar ([`OndaPrintPreview.Show`](OndaPrintPreview.md) kısayolu). |
| `RenderPage(int pageIndex, int widthPx) → Bitmap` | Bir sayfayı beyaz zeminli küçük resim olarak çizer (önizleme kartları, e-posta ekleri için). Çağıran bitmap'i yok eder. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
