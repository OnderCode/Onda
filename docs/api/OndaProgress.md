# OndaProgress

İlerleme göstergesi: çubuk ya da halka, belirsiz (indeterminate) animasyon, yüzde yazısı, değer değişince yumuşak geçiş ve durum renkleri.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaProgress](../geri-bildirim.md#ondaprogress)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Caption` | `string` | `""` | Başlık: çubukta üst satırda solda, halkada yüzdenin altında. |
| `DangerAt` | `int` | `90` | Auto renkte kırmızıya geçilen yüzde. |
| `Indeterminate` | `bool` | `false` | Belirsiz ilerleme: süre bilinmiyorsa çubuk kayar, halka döner. |
| `Kind` | `OndaProgressKind` | `Primary` | Renk (Auto = doluluğa göre yeşil/sarı/kırmızı). |
| `Maximum` | `float` | `100` | En büyük değer. |
| `Minimum` | `float` | `0` | En küçük değer. |
| `ProgressStyle` | `OndaProgressStyle` | `Bar` | Çubuk ya da halka. |
| `ShowText` | `bool` | `true` | Yüzde yazısı (çubukta sağda, halkada ortada). |
| `Thickness` | `int` | `0` | Halka kalınlığı (mantıksal piksel); 0 = boyuta göre. |
| `Value` | `float` | `0` | Geçerli değer ([`Minimum`](OndaProgress.md)..[`Maximum`](OndaProgress.md)). |
| `WarnAt` | `int` | `75` | Auto renkte sarıya geçilen yüzde. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Değer değişince. |

## İlgili türler

### OndaProgressKind

İlerleme rengi.

| Değer | Açıklama |
|---|---|
| `Primary` | Vurgu rengi. |
| `Success` | Yeşil. |
| `Warning` | Sarı. |
| `Danger` | Kırmızı. |
| `Info` | Mavi. |
| `Auto` | Doluluğa göre kendiliğinden: [`WarnAt`](OndaProgress.md) altı yeşil, sonra sarı, [`DangerAt`](OndaProgress.md) üstü kırmızı (depo/kota doluluğu gibi). |

### OndaProgressStyle

İlerleme göstergesinin biçimi.

| Değer | Açıklama |
|---|---|
| `Bar` | Yatay çubuk. |
| `Ring` | Halka (ortasında yüzde). |

> Bu sayfada yalnız `OndaProgress` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
