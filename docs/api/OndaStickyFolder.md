# OndaStickyFolder

Notları bir klasörde saklar; her not ayrı dosyadır. Klasör ağda paylaşılırsa notları herkes görür, iki kişi aynı anda yazınca birbirini ezmez.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaStickyStore](IOndaStickyStore.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `FolderPath` *(salt okunur)* | `string` |  | Notların durduğu klasör. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaStickyFolder(string path)` | — |
| `Load() → IEnumerable<OndaStickyNote>` | Klasördeki notları okur; bozuk ya da o an yazılmakta olan dosya atlanır. |
| `Remove(OndaStickyNote note)` | — |
| `Save(OndaStickyNote note)` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
