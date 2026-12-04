# OndaUndoCommand

Delege tabanlı basit komut: ad, geri al ve yinele eylemleri; isteğe bağlı birleştirme anahtarı.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaMergeableUndoable](IOndaMergeableUndoable.md), [IOndaUndoable](IOndaUndoable.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Name` *(salt okunur)* | `string` |  | Komutun kullanıcıya gösterilen adı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaUndoCommand(string name, Action undo, Action redo, object mergeKey = null)` | Komut oluşturur. `mergeKey` aynı olan ardışık komutlar (süre içinde) tek adım olur: ilkinin geri al'ı, sonuncunun yinele'si kalır. |
| `Redo()` | Yinele eylemini çalıştırır; birleşme olduysa son komutun yinelesi kullanılır. |
| `TryMerge(IOndaUndoable next) → bool` | Birleştirme anahtarı aynıysa `next` komutunu bu komuta katar (geri al ilkinden, yinele sonuncudan); değilse false döner. |
| `Undo()` | Kurucuya verilen geri al eylemini çalıştırır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
