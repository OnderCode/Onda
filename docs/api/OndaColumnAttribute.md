# OndaColumnAttribute

Özelliğin üretilen tablo kolonunu ayarlar (`Configure(OndaGrid)`).

**Paket:** `Onda.Core`  
**Türediği sınıf:** `Attribute`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Fill` | `bool` | `false` | Kolon kalan genişliği doldurur. Hiçbir kolonda verilmezse ilk metin kolonu doldurur. |
| `Format` | `string` | `null` | .NET biçim dizesi (ör. "N2", "dd.MM.yyyy"). |
| `Header` | `string` | `null` | Kolon başlığı (boşsa alan başlığı ya da özellik adı). |
| `Hidden` | `bool` | `false` | Kolon başlangıçta gizli. |
| `Kind` | `OndaCellKind` | `Auto` | Kolon türü (varsayılan otomatik). |
| `Order` | `int` | `0` | Sıra; verilmezse alanın [`OndaFieldAttribute.Order`](OndaFieldAttribute.md) değeri, o da yoksa tanım sırası. |
| `Total` | `bool` | `false` | Alt satırda toplam gösterilir. |
| `Width` | `int` | `0` | Genişlik (mantıksal piksel; 0 = türe göre). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaColumnAttribute(string header)` | Kolon başlığını verir. |

## İlgili türler

### OndaCellKind

Üretilen tablo kolonunun türü. `OndaCellKind.Auto`: özellik türüne ve adına göre seçilir.

| Değer | Açıklama |
|---|---|
| `Auto` | Türe ve ada göre otomatik (DateTime → Date, bool → Check, enum → Badge, decimal Tutar → Money). |
| `Text` | Metin. |
| `Number` | Sayı (sağa yaslı). |
| `Money` | Tutar. |
| `Date` | Tarih. |
| `Badge` | Renkli rozet. |
| `Check` | Onay işareti. |
| `Progress` | İlerleme çubuğu. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
