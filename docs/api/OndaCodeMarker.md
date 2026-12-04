# OndaCodeMarker

Kod düzenleyicide altı dalgalı çizilen tanı. Satır ve sütunlar 1 tabanlıdır; bitiş sütunu dâhil değildir.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Column` *(salt okunur)* | `int` |  | Başlangıç sütunu (1 tabanlı). |
| `EndColumn` *(salt okunur)* | `int` |  | Bitiş sütunu (1 tabanlı, dâhil değil). |
| `EndLine` *(salt okunur)* | `int` |  | Bitiş satırı (1 tabanlı). |
| `Line` *(salt okunur)* | `int` |  | Başlangıç satırı (1 tabanlı). |
| `Message` *(salt okunur)* | `string` |  | Üzerine gelince gösterilen mesaj. |
| `Severity` *(salt okunur)* | `OndaMarkerSeverity` |  | Önem derecesi. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaCodeMarker(int line, int column, int length, string message)` | Tek satırlık tanı: `column`'dan başlayıp `length` karakter. |
| `new OndaCodeMarker(int line, int column, int length, string message, OndaMarkerSeverity severity)` | Tek satırlık tanı, önem derecesiyle. |
| `new OndaCodeMarker(int line, int column, int endLine, int endColumn, string message)` | Çok satırlı olabilen tanı. |
| `new OndaCodeMarker(int line, int column, int endLine, int endColumn, string message, OndaMarkerSeverity severity)` | Çok satırlı olabilen tanı, önem derecesiyle. |

## İlgili türler

### OndaMarkerSeverity

Tanı (hata, uyarı, bilgi) önem derecesi.

| Değer | Açıklama |
|---|---|
| `Error` | Hata (kırmızı). |
| `Warning` | Uyarı (turuncu). |
| `Info` | Bilgi (mavi). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
