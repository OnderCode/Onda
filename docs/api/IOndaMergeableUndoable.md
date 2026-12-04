# IOndaMergeableUndoable

Ardışık benzer değişiklikleri tek adımda birleştirebilen komut (örn. aynı alana peş peşe yazılan harfler). [`OndaUndoStack`](OndaUndoStack.md), [`OndaUndoStack.MergeWindow`](OndaUndoStack.md) süresi dolmadan gelen komutu önce bu yöntemle dener.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaUndoable](IOndaUndoable.md)

## Metotlar

| Metot | Açıklama |
|---|---|
| `TryMerge(IOndaUndoable next) → bool` | `next` bu komuta katılabiliyorsa katar ve true döner; ayrı adım olacaksa false. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
