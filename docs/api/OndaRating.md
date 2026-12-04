# OndaRating

Yıldız puanlama: yarım yıldız (isteğe bağlı), üzerine gelince önizleme, klavye (ok tuşları, Home/End, rakamlar) ve salt okunur mod.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaRating](../girisler.md#ondarating)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowClear` | `bool` | `true` | Seçili puana yeniden tıklayınca puan sıfırlanır. |
| `AllowHalf` | `bool` | `false` | 0,5'lik puanlara izin ver. |
| `MaxStars` | `int` | `5` | Yıldız sayısı (3..10). |
| `ReadOnly` | `bool` | `false` | Yalnız gösterim: tıklama, hover ve odak yok. |
| `ShowValue` | `bool` | `false` | Yıldızların sağında sayısal puanı ("4,5") göster. |
| `StarSize` | `int` | `22` | Yıldız boyutu (mantıksal piksel). |
| `Value` | `float` | `0` | Puan (0..[`MaxStars`](OndaRating.md)). Yarım yıldız kapalıysa tam sayıya yuvarlanır. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Puan değişince. |

> Bu sayfada yalnız `OndaRating` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
