# OndaCsv

RFC 4180 uyumlu CSV okuyucu ve yazıcı: tırnaklı alanlar, "" ile kaçış, satır içi yeni satır, ayraç (; , sekme |) ve kodlama (UTF-8, BOM'lu UTF-8/UTF-16, Windows-1254) otomatik algılama.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Turkish1254` *(salt okunur)* *(statik)* | `Encoding` |  | Windows-1254 (Türkçe). Kullanılamıyorsa UTF-8 döner. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Decode(byte[] bytes, out Encoding encoding) → string` | Baytları çözer: BOM varsa ona göre, yoksa geçerli UTF-8 ise UTF-8, değilse Windows-1254. Baştaki BOM metne dahil edilmez. |
| `DetectDelimiter(string text) → char` | Metindeki en olası ayracı bulur (; , sekme \|). Alan sayısı satırlar arasında tutarlı olan seçilir; bulunamazsa ','. |
| `Parse(string text, char? delimiter = null, bool hasHeader = true) → OndaTable` | Metni tabloya çevirir. `delimiter` null ise algılanır; `hasHeader` false ise başlıklar "Sütun N" olur. |
| `ParseBytes(byte[] bytes, char? delimiter = null, bool hasHeader = true, Encoding encoding = null) → OndaTable` | Baytları (kodlamayı algılayarak) tabloya çevirir. |
| `ParseRows(string text, char delimiter, int maxRows = 0) → List<string[]>` | Metni alan dizilerine böler (başlık ayrımı yapmaz). `maxRows`: en çok kaç kayıt (0 = hepsi). |
| `ReadFile(string path, char? delimiter = null, bool hasHeader = true, Encoding encoding = null) → OndaTable` | Dosyayı (Excel açıkken de) okuyup tabloya çevirir. |
| `Write(OndaTable table, char delimiter = ;) → string` | Tabloyu CSV metnine yazar (başlık satırı + satırlar, CRLF). Alan ayraç, tırnak ya da satır sonu içeriyorsa tırnaklanır. |
| `WriteFile(string path, OndaTable table, char delimiter = ;, bool bom = true)` | Tabloyu dosyaya yazar. `bom`: Excel'in Türkçe karakterleri doğru açması için UTF-8 BOM (varsayılan açık). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
