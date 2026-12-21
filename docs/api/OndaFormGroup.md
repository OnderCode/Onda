# OndaFormGroup

Başlıklı grup: ince çizgi + başlık. Sonraki alanlar bu gruba girer; [`Collapsible`](OndaFormGroup.md) ise başlığa tıklayınca daralır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaFormEntry](OndaFormEntry.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Collapsed` | `bool` |  | Grup daralmış mı? Atamak düzeni yeniden akıtır (alanlar gizlenir). |
| `Collapsible` | `bool` |  | true: başlığa tıklayınca grubun alanları daralır/açılır. |
| `Title` | `string` |  | Grup başlığı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `CollapsedChanged` | `EventArgs` | [`Collapsed`](OndaFormGroup.md) değişince. |

> Bu sayfada yalnız `OndaFormGroup` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaFormEntry](OndaFormEntry.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
