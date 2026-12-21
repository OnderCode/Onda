# OndaSmartTags

Onda kontrollerinin akıllı etiketi (sağ üstteki ok). Kontrolün en çok kullanılan özelliklerini bileşenin kendi özelliklerine yönlendirerek gösterir (değişiklikler geri alınabilir ve koda yazılır), ayrıca tasarım önizlemesi ve yerleşim kısayolları sunar. Alt sınıflar (grid, form yerleşimi) kendi öğelerini ekler.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `DesignerActionList`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DarkPreview` | `bool` |  | Tasarımcıda bütün Onda kontrollerini koyu temada gösterir (koda yazılmaz; uygulamanın teması değişmez). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaSmartTags(IComponent component)` | Bileşen için akıllı etiket listesi oluşturur. |
| `MoveDown()` | Form yerleşiminde alanı bir aşağı taşır. |
| `MoveUp()` | Form yerleşiminde alanı bir yukarı taşır. |
| `ToggleDock()` | Kontrolü üst kapsayıcıya yerleştirir ya da yerleştirmeyi kaldırır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
