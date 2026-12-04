# OndaColorPicker

Renk seçici giriş alanı: kutuda renk örneği ve hex kodu (yazılabilir: #2563EB, 2563EB, #26E); açılır panelde doygunluk/parlaklık karesi, ton çubuğu, isteğe bağlı saydamlık ([`AllowAlpha`](OndaColorPicker.md)), hex/RGB/HSL kutuları, hazır renkler, [`CustomColors`](OndaColorPicker.md), son kullanılanlar ve ekrandan renk alan damlalık. Klavye: oklar karede (Shift ×10), Ctrl+←/→ ton, Ctrl+↑/↓ saydamlık, Enter kapatır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaDropDownBase](OndaDropDownBase.md) → [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaColorPicker](../girisler.md#ondacolorpicker)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowAlpha` | `bool` | `false` | Saydamlık çubuğunu ve hex'te 8 haneyi açar. |
| `CustomColors` | `Color[]` |  | Uygulamanın panele eklediği özel renkler (örn. kurumsal palet). |
| `RecentColors` *(salt okunur)* *(statik)* | `IReadOnlyList<Color>` |  | Bütün seçicilerin paylaştığı, en yeni başta son kullanılan renkler. |
| `Value` | `Color` |  | Seçili renk. `Empty` = renk yok. Saydamlık kapalıysa tam opak yapılır. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Renk değişince (panelde sürüklerken de sürekli tetiklenir). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | Renk yok durumuna döner. |
| `ClearRecentColors()` *(statik)* | Son kullanılanlar listesini temizler. |

> Bu sayfada yalnız `OndaColorPicker` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaDropDownBase](OndaDropDownBase.md), [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
