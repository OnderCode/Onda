# OndaAvatarItem

Avatar grubundaki bir kişi.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Image` *(salt okunur)* | `Image` |  | İsteğe bağlı fotoğraf; yoksa baş harfler çizilir. |
| `Name` *(salt okunur)* | `string` |  | Ad soyad (baş harfler ve renk buradan gelir). |
| `Presence` *(salt okunur)* | `OndaPresence` |  | Durum noktası. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaAvatarItem(string name, Image image = null, OndaPresence presence = OndaPresence.None)` | Kişiyi oluşturur. |

## İlgili türler

### OndaPresence

Kişinin çevrimiçi durumu (avatarın köşesindeki nokta).

| Değer | Açıklama |
|---|---|
| `None` | Nokta yok. |
| `Online` | Çevrimiçi (yeşil). |
| `Busy` | Meşgul (kırmızı). |
| `Away` | Uzakta (sarı). |
| `Offline` | Çevrimdışı (gri). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
