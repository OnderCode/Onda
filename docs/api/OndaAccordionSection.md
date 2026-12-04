# OndaAccordionSection

Açılır/kapanır bölüm: [`OndaAccordion`](OndaAccordion.md) içine eklenir. Başlıkta ikon, başlık, alt başlık ve rozet gösterilir; [`Content`](OndaAccordionSection.md) bölüm açılınca başlığın altında yükseklik animasyonuyla belirir.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Badge` | `string` | `""` | Başlığın sağındaki rozet metni (boşsa yok). |
| `Content` | `Control` |  | Bölüm açıldığında görünen içerik. |
| `ContentHeight` | `int` | `0` | İçeriğin yüksekliği (mantıksal piksel). 0: [`Content`](OndaAccordionSection.md) eklendiği andaki yükseklik. |
| `Expanded` | `bool` | `false` | Bölüm açık mı? Atamak animasyonla açar/kapatır; [`OndaAccordion.SingleExpand`](OndaAccordion.md) açıksa diğerleri kapanır. |
| `Icon` | `string` | `""` | Başlığın solundaki glif (Segoe Fluent/MDL2). |
| `Subtitle` | `string` | `""` | Başlığın altındaki silik açıklama (boşsa tek satır). |
| `Tag` | `object` |  | Uygulamanın bölümle ilişkilendirdiği serbest nesne. |
| `Title` | `string` | `""` | Başlık metni. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaAccordionSection(string title, Control content = null, bool expanded = false)` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
