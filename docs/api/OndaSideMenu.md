# OndaSideMenu

ERP yan menüsü: marka alanı, gruplu menü, rozetler, kayarak daralma, kullanıcı kartı ve tek tıkla açık/koyu tema düğmesi.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaSideMenu ve OndaMenuItem](../kabuk-ve-gezinme.md#ondasidemenu-ve-ondamenuitem)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Collapsed` | `bool` | `false` | Menü daraltılmış (yalnız ikon) mı; değişim kayarak animasyonla olur. |
| `CollapsedWidth` | `int` | `72` | Menü daraltılmışken genişlik (mantıksal px). |
| `ExpandedWidth` | `int` | `256` | Menü açıkken genişlik (mantıksal px). |
| `Items` *(salt okunur)* | `List<OndaMenuItem>` |  | Menü öğeleri (başlıklar dahil), görünme sırasıyla. |
| `SelectedItem` | [OndaMenuItem](OndaMenuItem.md) |  | Seçili menü öğesi; başlık öğeleri seçilemez. Değişince [`SelectedChanged`](OndaSideMenu.md) tetiklenir. |
| `ShowThemeToggle` | `bool` | `true` | Açık/koyu tema düğmesini gösterir. |
| `Subtitle` | `string` | `"ERP"` | Marka alanında başlığın altındaki küçük yazı. |
| `Title` | `string` | `"Onda"` | Marka alanındaki ana başlık. |
| `UserName` | `string` | `""` | Alttaki kullanıcı kartında görünen ad; boşsa kart gösterilmez. |
| `UserRole` | `string` | `""` | Kullanıcı kartında adın altında görünen rol/unvan. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SelectedChanged` | `EventArgs` | Seçili menü öğesi değişince. |

> Bu sayfada yalnız `OndaSideMenu` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
