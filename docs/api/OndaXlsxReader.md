# OndaXlsxReader

.xlsx okuyucu (harici paket yok: yalnız System.IO.Compression ve System.Xml). Sayfa listesi, paylaşılan metinler, sayı/metin/mantıksal/tarih hücreleri (stil biçiminden tarih algılanır; 1900 ve 1904 tarih sistemi) ve boş hücreler desteklenir. Birleşik hücreler açılmaz (değer yalnız sol üst hücrede kalır); formüllerin son hesaplanan değeri okunur.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `SheetNames` *(salt okunur)* | `IReadOnlyList<string>` |  | Çalışma kitabındaki sayfa adları (sıralı). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Open(string path) → OndaXlsxReader` *(statik)* | Dosyayı açar (Excel açıkken de okunabilir). Kullanım bitince [`Dispose`](OndaXlsxReader.md) çağırın. |
| `Open(Stream stream) → OndaXlsxReader` *(statik)* | Akıştan açar; akış okuyucu ile birlikte kapatılır. |
| `Read(string path) → OndaTable` *(statik)* | Tek çağrıyla ilk sayfayı okur. |
| `Read(string path, int sheetIndex) → OndaTable` *(statik)* | Tek çağrıyla bir sayfayı okur. |
| `ReadSheet() → OndaTable` | İlk sayfayı okur. |
| `ReadSheet(int index) → OndaTable` | Sayfayı sıra numarasıyla okur (hepsi). |
| `ReadSheet(string name) → OndaTable` | Sayfayı adıyla okur (büyük/küçük harf duyarsız). |
| `ReadSheet(int index, int maxRows) → OndaTable` | Sayfayı sıra numarasıyla okur. İlk satır başlık sayılır. `maxRows`: en çok kaç veri satırı (0 = hepsi). |
| `ReadSheet(string name, int maxRows) → OndaTable` | Sayfayı adıyla okur; en çok `maxRows` veri satırı (0 = hepsi). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
