# OndaAvatar

Kişi avatarı: baş harfler (Türkçe büyük harf), addan kararlı renk, isteğe bağlı fotoğraf ve durum noktası.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaAvatar ve OndaAvatarGroup](../geri-bildirim.md#ondaavatar-ve-ondaavatargroup)  
**Kılavuz:** [geri-bildirim › OndaAvatar özellikleri](../geri-bildirim.md#ondaavatar-özellikleri)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AvatarSize` | `int` | `40` | Çap (mantıksal piksel, 96 DPI). Kontrol boyutu buna göre ayarlanır. |
| `FullName` | `string` | `""` | Ad soyad: baş harfler ve renk buradan gelir. |
| `Image` | `Image` | `null` | Fotoğraf; boşsa baş harfler çizilir. |
| `Presence` | `OndaPresence` | `None` | Sağ alttaki durum noktası. |
| `RingColor` | `Color` |  | Durum noktasının çevresindeki halkanın rengi (boşsa kart yüzeyi). Zemin farklıysa onunla eşleyin. |
| `Shape` | `OndaAvatarShape` | `Circle` | Yuvarlak ya da yuvarlatılmış kare. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `InitialsOf(string name) → string` *(statik)* | Baş harfler (test ve dışarıdan kullanım için). |

## İlgili türler

### OndaAvatarShape

Avatar biçimi.

| Değer | Açıklama |
|---|---|
| `Circle` | Yuvarlak. |
| `Rounded` | Yuvarlatılmış kare. |

### OndaPresence

Kişinin çevrimiçi durumu (avatarın köşesindeki nokta).

| Değer | Açıklama |
|---|---|
| `None` | Nokta yok. |
| `Online` | Çevrimiçi (yeşil). |
| `Busy` | Meşgul (kırmızı). |
| `Away` | Uzakta (sarı). |
| `Offline` | Çevrimdışı (gri). |

> Bu sayfada yalnız `OndaAvatar` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
