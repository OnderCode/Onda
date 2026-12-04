# OndaBadge

Durum etiketi: yumuşak dolgulu hap, isteğe bağlı baş noktası (yanıp sönen), sayılı (bildirim) ve yalnız nokta biçimleri. Metne göre kendiliğinden boyutlanır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaBadge](../geri-bildirim.md#ondabadge)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `BadgeStyle` | `OndaBadgeStyle` | `Soft` | Soft (yumuşak), Solid (dolu) ya da Outline (çerçeve). |
| `Count` | `int` | `-1` | Sayılı rozet: 0 ve üstü verilirse metin yerine sayı gösterilir (-1 = sayı yok). |
| `CustomColor` | `Color` |  | Anlam renginin yerine kendi rengin. |
| `Kind` | `OndaBadgeKind` | `Neutral` | Anlam rengi. |
| `MaxCount` | `int` | `99` | Bu sayıdan büyükse "99+" yazılır. |
| `Pulse` | `bool` | `false` | Noktanın çevresinde dalga yayılsın (canlı/çevrimiçi hissi). |
| `ShowDot` | `bool` | `false` | Metnin başında renkli nokta. Metin boşsa yalnız nokta çizilir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `GetPreferredSize(Size proposedSize) → Size` | Metne göre ölçü: yükseklik sabit, genişlik içeriğe göre. |

## İlgili türler

### OndaBadgeKind

Rozetin anlam rengi.

| Değer | Açıklama |
|---|---|
| `Neutral` | Gri, nötr. |
| `Primary` | Vurgu rengi. |
| `Success` | Yeşil: başarılı, aktif. |
| `Warning` | Sarı: dikkat, bekliyor. |
| `Danger` | Kırmızı: hata, iptal. |
| `Info` | Mavi: bilgi. |

### OndaBadgeStyle

Rozetin dolgu biçimi.

| Değer | Açıklama |
|---|---|
| `Soft` | Yumuşak (saydam) dolgu, renkli yazı. |
| `Solid` | Tam dolgu, beyaz yazı. |
| `Outline` | Yalnız renkli çerçeve. |

> Bu sayfada yalnız `OndaBadge` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
