# OndaCommand

Komut paletindeki tek bir komut (sayfa, kayıt, eylem…).

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Execute` | `Action` |  | Çalıştırılacak iş. |
| `Group` | `string` | `""` | Grup başlığı (ör. "Sayfalar", "Kayıtlar", "Eylemler"). |
| `Hint` | `string` | `""` | Sağda soluk görünen açıklama. |
| `Icon` | `string` | `""` | Segoe Fluent/MDL2 ikon glifi. |
| `Keywords` | `string` | `""` | Aramada eşleşen ek sözcükler (boşlukla ayrılmış). |
| `Shortcut` | `Keys` | `None` | Sağda gösterilen kısayol (yalnız görüntü; tuşu bağlamaz). |
| `Tag` | `object` |  | Serbest veri (ör. kayıt nesnesi). |
| `Text` | `string` | `""` | Satırda görünen ad. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaCommand(string text, Action execute = null, string group = "", string icon = "")` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
