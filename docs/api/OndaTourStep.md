# OndaTourStep

Ürün turunun tek adımı: vurgulanacak kontrol ve balondaki anlatım.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `BeforeShow` | `Action` |  | Adım gösterilmeden hemen önce çalışır (ör. ilgili sekmeyi açmak). Hedef bundan sonra ölçülür. |
| `Icon` | `string` | `""` | Başlığın yanındaki simge (Segoe Fluent Icons karakteri). Boşsa simge gösterilmez. |
| `Padding` | `int` | `6` | Hedefin çevresindeki vurgu boşluğu (mantıksal piksel). |
| `Placement` | `OndaTourPlacement` | `Auto` | Balonun hedefe göre yeri. Sığmazsa karşı yön, o da sığmazsa en uygun yön seçilir. |
| `Tag` | `object` |  | Uygulamanın kullanabileceği serbest nesne. |
| `Target` | `Control` |  | Vurgulanacak kontrol. null ya da görünmezse balon formun ortasında, karartma deliksiz gösterilir. |
| `Text` | `string` | `""` | Balonun açıklama metni (satırlar kaydırılır). |
| `Title` | `string` | `""` | Balonun başlığı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTourStep(Control target, string title, string text = "", OndaTourPlacement placement = OndaTourPlacement.Auto)` | Adımı hedef, başlık ve metinle oluşturur. |

## İlgili türler

### OndaTourPlacement

Tur balonunun hedefe göre yeri.

| Değer | Açıklama |
|---|---|
| `Auto` | Ekranda en çok yer olan yön seçilir. |
| `Top` | Balon hedefin üstünde. |
| `Bottom` | Balon hedefin altında. |
| `Left` | Balon hedefin solunda. |
| `Right` | Balon hedefin sağında. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
