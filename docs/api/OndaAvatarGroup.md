# OndaAvatarGroup

Üst üste binen avatarlar: sığmayan kişiler "+3" yuvarlağında toplanır. Üzerine gelince kişi öne çıkar, adı ipucunda görünür.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaAvatar ve OndaAvatarGroup](../geri-bildirim.md#ondaavatar-ve-ondaavatargroup)  
**Kılavuz:** [geri-bildirim › OndaAvatarGroup özellikleri](../geri-bildirim.md#ondaavatargroup-özellikleri)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AvatarSize` | `int` | `32` | Çap (mantıksal piksel). |
| `ExtraCount` | `int` | `0` | Listede olmayan ama sayılacak ek kişi sayısı (ör. toplam 12 kişi, 4'ü listede). |
| `Items` | `IReadOnlyList<OndaAvatarItem>` |  | Gruptaki kişiler. |
| `MaxVisible` | `int` | `4` | En çok kaç avatar çizilsin; fazlası "+N" olur. |
| `MoreText` | `string` | `"{0} kişi daha"` | "+N" yuvarlağının ipucu; {0} yerine kalan kişi sayısı gelir. |
| `Names` | `string[]` |  | Yalnız adlardan kişi listesi kurar. |
| `Overlap` | `float` | `0.28` | Binme oranı (0 = yan yana, 0.5 = yarısı üst üste). |
| `RingColor` | `Color` |  | Avatarları ayıran halkanın rengi (boşsa kart yüzeyi). |
| `Shape` | `OndaAvatarShape` | `Circle` | Avatar biçimi. |

## İlgili türler

### OndaAvatarShape

Avatar biçimi.

| Değer | Açıklama |
|---|---|
| `Circle` | Yuvarlak. |
| `Rounded` | Yuvarlatılmış kare. |

> Bu sayfada yalnız `OndaAvatarGroup` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
