# OndaEmptyState

Tasarlanmış boş durum: halelenmiş büyük ikon, başlık, açıklama ve isteğe bağlı birincil/ikincil düğme. Alanın ortasında durur, dar alanda metin sarar, alçak alanda ikon küçülür. Grid'in boş hali gibi her yerde kullanılabilir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaEmptyState](../geri-bildirim.md#ondaemptystate)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Description` | `string` | `""` | Açıklama (sarar). |
| `Icon` | `string` | `""` | Büyük ikon glifi (Segoe Fluent Icons). Boşsa ikon çizilmez. |
| `PrimaryIcon` | `string` | `""` | Birincil düğmenin ikonu (isteğe bağlı). |
| `PrimaryText` | `string` | `""` | Birincil düğmenin metni; boşsa düğme gizli. |
| `SecondaryText` | `string` | `""` | İkincil düğmenin metni; boşsa düğme gizli. |
| `ShowBorder` | `bool` | `false` | Çevresine kesikli çerçeve çizer (bırakma alanı gibi). |
| `Title` | `string` | `"Henüz kayıt yok"` | Başlık. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `PrimaryClick` | `EventArgs` | Birincil düğmeye tıklanınca. |
| `SecondaryClick` | `EventArgs` | İkincil düğmeye tıklanınca. |

> Bu sayfada yalnız `OndaEmptyState` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
