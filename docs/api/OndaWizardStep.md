# OndaWizardStep

Sihirbaz adımı: kendi içeriğini barındıran panel. İleri'ye basılırken doğrulanır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPanel](OndaPanel.md) → `Panel`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Description` | `string` | `""` | Başlığın altındaki kısa açıklama. |
| `Title` | `string` | `""` | Adım göstergesinde ve içerik başlığında görünen ad. |
| `Validate` | `Func<bool>` |  | Doğrulama: false dönerse sihirbaz ilerlemez. Hata mesajını bu işlev kendisi gösterir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `StepValidating` | `CancelEventArgs` | Doğrulama olayı: e.Cancel = true yapılırsa sihirbaz ilerlemez. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaWizardStep(string title, string description = "")` | — |
| `ValidateStep() → bool` | Doğrulamayı çalıştırır; geçtiyse true. |

> Bu sayfada yalnız `OndaWizardStep` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPanel](OndaPanel.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
