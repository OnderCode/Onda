# OndaSkeleton

Yükleme iskeleti: içerik gelene kadar kartın/metnin yerini tutan, üstünden ışık süzülen gri şekiller. Birden fazla iskeleti yan yana koyarak kart, liste satırı ya da profil kartı iskeleti kurulur. [`OndaTheme.Animations`](OndaTheme.md) kapalıyken parlama durur, şekiller sabit kalır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaSkeleton ve OndaGrid.IsLoading](../geri-bildirim.md#ondaskeleton-ve-ondagridisloading)  
**Kılavuz:** [geri-bildirim › OndaSkeleton özellikleri](../geri-bildirim.md#ondaskeleton-özellikleri)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Lines` | `int` | `3` | Metin biçiminde satır sayısı (1..20). Yükseklik buna göre ayarlanır. |
| `LoadingText` | `string` | `"Yükleniyor"` | Ekran okuyucunun okuduğu ad. |
| `Shape` | `OndaSkeletonShape` | `Text` | Şekil: metin satırları, yuvarlak avatar ya da blok. |
| `Shimmer` | `bool` | `true` | Üzerinden ışık süzülsün mü? |

## İlgili türler

### OndaSkeletonShape

İskelet biçimi.

| Değer | Açıklama |
|---|---|
| `Text` | Birkaç metin satırı (son satır kısa). |
| `Circle` | Yuvarlak avatar (genişlik/yükseklikten küçüğü çap). |
| `Rect` | Yuvarlak köşeli blok (görsel, kart gövdesi). |

> Bu sayfada yalnız `OndaSkeleton` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
