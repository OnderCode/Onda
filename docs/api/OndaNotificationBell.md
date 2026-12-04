# OndaNotificationBell

Bildirim zili: sağ üstte okunmamış sayısı rozeti ("9+"), yeni bildirim gelince sallanan zil, tıklayınca (ya da Enter/Boşluk/↓ ile) açılan bildirim paneli. [`Center`](OndaNotificationBell.md) ile bir [`OndaNotificationCenter`](OndaNotificationCenter.md)'a bağlanır. Panel: Tümü/Okunmamış sekmeleri, Bugün/Dün/Bu hafta/Daha önce grupları, satır üstü "okundu"/"kaldır" düğmeleri, ↑/↓ seçim, Enter tıkla, Delete kaldır, Boşluk okundu/okunmadı, Esc kapat.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaNotificationBell ve OndaNotificationCenter](../kabuk-ve-gezinme.md#ondanotificationbell-ve-ondanotificationcenter)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `BadgeText` *(salt okunur)* | `string` | `""` | Zilin üzerindeki rozet metni: 0 → boş, 1..9 → sayı, 10+ → "9+". |
| `Center` | [OndaNotificationCenter](OndaNotificationCenter.md) |  | Bağlı bildirim merkezi; rozet ve panel buradan beslenir. |
| `CloseOnItemClick` | `bool` | `true` | true ise bir bildirime tıklayınca panel kapanır (varsayılan). Eylem düğmesi paneli kapatmaz. |
| `IsOpen` *(salt okunur)* | `bool` | `false` | Panel açık mı. |
| `PanelSize` | `Size` | `{Width=380, Height=480}` | Panel boyutu (mantıksal piksel; ekrana sığmazsa küçülür). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `PanelClosed` | `EventArgs` | Panel kapanınca. |
| `PanelOpened` | `EventArgs` | Panel açılınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `HidePanel()` | Paneli kapatır. |
| `ShowPanel()` | Paneli açar (zaten açıksa dokunmaz). Merkez bağlı değilse bir şey yapmaz. |
| `TogglePanel()` | Paneli açar ya da kapatır. |

> Bu sayfada yalnız `OndaNotificationBell` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
