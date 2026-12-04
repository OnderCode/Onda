# OndaTimelineItem

Etkinlik akışındaki tek kayıt (oluşturuldu, onaylandı, ödeme alındı…).

**Paket:** `Onda.WinForms`  
**Kılavuz:** [geri-bildirim › OndaTimelineItem](../geri-bildirim.md#ondatimelineitem)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Description` | `string` | `""` | İsteğe bağlı ayrıntı metni; 3 satırdan uzunsa "devamı" bağlantısı çıkar. |
| `Icon` | `string` | `""` | Düğümdeki glif (Segoe Fluent/MDL2). Boşsa türe göre varsayılan. |
| `Kind` | `OndaTimelineKind` | `Info` | Etkinliğin türü (düğüm rengi). |
| `Tag` | `object` |  | Uygulamanın kayıtla ilişkilendirdiği serbest nesne. |
| `Time` | `DateTime` |  | Etkinliğin zamanı (göreli zaman ve gün başlığı bundan türetilir). |
| `Title` | `string` | `""` | Kalın başlık satırı. |
| `User` | `string` | `""` | İşlemi yapan kişi (boşsa gösterilmez). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTimelineItem(DateTime time, string title, string description = "", OndaTimelineKind kind = OndaTimelineKind.Info, string user = "", string icon = "")` | — |

## İlgili türler

### OndaTimelineKind

Etkinliğin türü: düğümün rengini ve varsayılan ikonunu belirler.

| Değer | Açıklama |
|---|---|
| `Info` | Bilgi (vurgu rengi). |
| `Success` | Başarı (yeşil). |
| `Warning` | Uyarı (sarı/turuncu). |
| `Danger` | Hata ya da tehlike (kırmızı). |
| `Neutral` | Nötr (soluk gri). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
