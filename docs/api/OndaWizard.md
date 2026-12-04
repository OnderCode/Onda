# OndaWizard

Adım adım sihirbaz: üstte numaralı adım göstergesi (tamamlanan onay işareti, aktif vurgulu, gelecek soluk), ortada o adımın paneli, altta Geri / İleri / Bitir. İleri'de mevcut adım doğrulanır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPanel](OndaPanel.md) → `Panel`  
**Kılavuz:** [kabuk-ve-gezinme › OndaWizard](../kabuk-ve-gezinme.md#ondawizard)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CurrentIndex` | `int` | `0` | Etkin adımın sırası. Doğrulama yapmadan atlar; ileri gitmek için [`Next`](OndaWizard.md). |
| `CurrentStep` *(salt okunur)* | [OndaWizardStep](OndaWizardStep.md) |  | Etkin adım; adım yoksa null. |
| `FinishText` | `string` | `"Bitir"` | Son adımdaki onay düğmesinin metni. |
| `IsLast` *(salt okunur)* | `bool` | `true` | Etkin adım son adım mı. |
| `ShowCancel` | `bool` | `false` | Sol altta İptal düğmesi. |
| `StepAnnouncementFormat` | `string` | `"Adım {0} / {1}: {2}"` | Ekran okuyucunun okuduğu adım metni: {0} sıra, {1} toplam, {2} adım adı. |
| `Steps` *(salt okunur)* | `OndaWizardStepCollection` |  | Sihirbaz adımları, sırasıyla. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Cancelled` | `EventArgs` | İptal düğmesine basılınca ([`ShowCancel`](OndaWizard.md)). |
| `Finished` | `EventArgs` | Son adımda Bitir'e basılıp doğrulama geçince. |
| `StepChanged` | `OndaWizardStepEventArgs` | Adım değişince (ileri, geri ya da CurrentIndex ataması). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Back() → bool` | Bir önceki adıma döner (doğrulama yok). |
| `Finish() → bool` | Son adımı doğrular ve [`Finished`](OndaWizard.md) olayını tetikler. Yalnız son adımda çalışır. |
| `Next() → bool` | Mevcut adımı doğrular, geçerse bir sonrakine geçer. Geçilemezse (doğrulama ya da son adım) false. |

## İlgili türler

### OndaWizardStepEventArgs

Adım değişikliği bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `NewIndex` | int | — |
| `OldIndex` | int | — |

> Bu sayfada yalnız `OndaWizard` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPanel](OndaPanel.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
