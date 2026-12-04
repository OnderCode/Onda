# OndaSegmented

Kayan göstergeli sekme/segment seçici. Örn: Tümü | Aktif | Pasif.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaSegmented](../girisler.md#ondasegmented)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `string[]` |  | Segment metinleri. |
| `SelectedIndex` | `int` | `0` | Seçili segmentin sırası (öğe sayısına göre sınırlanır). |
| `SelectedText` *(salt okunur)* | `string` | `"Bir"` | Seçili segmentin metni; seçim yoksa null. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SelectedIndexChanged` | `EventArgs` | Seçili segment değişince. |

> Bu sayfada yalnız `OndaSegmented` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
