# OndaTag

Bir etiket: metin, isteğe bağlı renk noktası ve kullanıcı verisi.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [girisler › OndaTagBox ve OndaTag](../girisler.md#ondatagbox-ve-ondatag)  
**Kılavuz:** [girisler › OndaTag](../girisler.md#ondatag)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Color` *(salt okunur)* | `Color` |  | Renk noktası ve çip tonu; `Empty` ise renksiz. |
| `HasColor` *(salt okunur)* | `bool` |  | Renk verilmiş mi? |
| `Palette` *(salt okunur)* *(statik)* | `IReadOnlyList<Color>` |  | Hazır kategori renkleri. |
| `Tag` | `object` |  | Kullanıcı verisi (örn. cari kodu). |
| `Text` *(salt okunur)* | `string` |  | Etiketin görünen metni. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTag(string text, Color color = null)` | Etiket oluşturur. Renk verilmezse (varsayılan) nokta çizilmez. |
| `PaletteColor(int index) → Color` *(statik)* | Palette sırayla (döngüyle) renk verir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
