# OndaMenuItem

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaSideMenu ve OndaMenuItem](../kabuk-ve-gezinme.md#ondasidemenu-ve-ondamenuitem)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Badge` | `string` | `null` | Sağdaki sayaç rozeti. Örn: "12". |
| `Icon` | `string` | `""` | Satırın solundaki Segoe Fluent Icons glifi. |
| `IsHeader` | `bool` | `false` | Doluysa öğe tıklanamayan bir grup başlığıdır (seçilemez). |
| `Tag` | `object` |  | Öğeye bağlanan kullanıcı verisi. |
| `Text` | `string` | `""` | Menü satırında görünen metin. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaMenuItem(string text, string icon, object tag = null)` | — |
| `Header(string text) → OndaMenuItem` *(statik)* | Verilen metinle bir grup başlığı öğesi oluşturur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
