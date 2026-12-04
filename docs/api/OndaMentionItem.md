# OndaMentionItem

Etiket önerisi: kişi ya da kayıt.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Icon` | `string` | `""` | Segoe Fluent ikon glifi. Boşsa kişi gibi avatar (baş harfler ya da [`Image`](OndaMentionItem.md)) çizilir. |
| `Id` | `string` | `""` | Kimlik (markup'ta saklanır). |
| `Image` | `Image` |  | Avatar fotoğrafı (isteğe bağlı). |
| `Subtitle` | `string` | `""` | Adın altında silik görünen açıklama (departman, kayıt durumu). |
| `Tag` | `object` |  | Uygulamanın öneriye bağladığı veri. |
| `Text` | `string` | `""` | Görünen ad; etikette tetik karakterinden sonra yazılır. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaMentionItem(string id, string text, string subtitle = "", string icon = "")` | Öneriyi kimliği, adı, alt yazısı ve ikonuyla oluşturur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
