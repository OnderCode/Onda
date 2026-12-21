# OndaMask

Giriş maskesi motoru (arayüzden bağımsız). Söz dizimi: `0` rakam (zorunlu), `9` rakam (isteğe bağlı), `L` harf (Türkçe harfler dahil, büyük harfe çevrilir), `A` harf veya rakam (harf büyütülür), `\` sonraki karakteri sabit yapar; diğer her karakter sabittir (boşluk, -, /, ( ) ...). Örnekler: `00000` (posta kodu), `LLL-0000000` (fatura no), `00.00.0000` (tarih).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `IsEmpty` *(salt okunur)* | `bool` |  | Maske boş mu (hiçbir şey yapmaz). |
| `Pattern` *(salt okunur)* | `string` |  | Maske deseni (verildiği gibi). |
| `RequiredCount` *(salt okunur)* | `int` |  | Doldurulması zorunlu yer sayısı. |
| `SlotCount` *(salt okunur)* | `int` |  | Yazılabilen (sabit olmayan) karakter yeri sayısı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaMask(string pattern)` | Maskeyi çözümler. Boş ya da null desen "maske yok" demektir. |
| `Apply(string input) → string` | Girdiyi maskeye süzer: uymayan karakterler atılır, sabitler eklenir, harfler büyür. Girdi daha önce maskelenmiş metin de olabilir (sabitler tanınır). Son yazılandan sonraki sabitler de eklenir. |
| `Apply(string input, int caretInInput, out int caret) → string` | [`Apply`](OndaMask.md) ile aynı, ek olarak girdinin ilk `caretInInput` karakteri işlendikten sonra imlecin çıktıdaki yerini verir. |
| `Backspace(string text, ref int caret) → string` | Backspace: imlecin solundaki ilk yazılabilir karakteri siler (sabitlerin üzerinden atlar). |
| `DeleteForward(string text, ref int caret) → string` | Delete: imlecin sağındaki ilk yazılabilir karakteri siler (sabitlerin üzerinden atlar). |
| `IsComplete(string text) → bool` | Zorunlu yerlerin hepsi dolu mu. |
| `Replace(string text, int start, int length, string insert, out int caret) → string` | Bir aralığı (`length` karakter) `insert` ile değiştirir ve sonucu maskeye süzer (yazma, seçili metni silme, yapıştırma). |
| `Strip(string text) → string` | Maskeli metinden sabitleri çıkarıp yalnız yazılan (ham) karakterleri verir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
