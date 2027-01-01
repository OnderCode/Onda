# OndaStampFolder

Kaşeleri bir klasörde saklar; her kaşe ayrı dosyadır. Klasör ağda paylaşılırsa kaşeleri herkes görür.

Klasöre yazabilen herkes dosyaları elle de değiştirebilir: kaşe imza yerine geçmez. Önemli onaylarda [`IOndaStampStore`](IOndaStampStore.md) ile veritabanı kullanın.

**Paket:** `Onda.Core`  
**Arayüzler:** [IOndaStampStore](IOndaStampStore.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `FolderPath` *(salt okunur)* | `string` |  | Kaşelerin durduğu klasör. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaStampFolder(string path)` | — |
| `Load() → IEnumerable<OndaStampMark>` | Klasördeki kaşeleri okur; bozuk ya da o an yazılmakta olan dosya atlanır. |
| `Remove(OndaStampMark stamp)` | — |
| `Save(OndaStampMark stamp)` | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
