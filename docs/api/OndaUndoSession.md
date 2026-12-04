# OndaUndoSession

[`OndaUndo.Attach`](OndaUndo.md) oturumu: izlenen kontroller, kısayol tuşları ve yığın. Kapatınca (Dispose) izleme ve kısayollar kalkar.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Enabled` | `bool` |  | False iken değişiklikler kaydedilmez (kısayollar yine çalışır). |
| `Root` *(salt okunur)* | `Control` |  | İzlenen kök. |
| `Stack` *(salt okunur)* | [OndaUndoStack](OndaUndoStack.md) |  | Değişikliklerin yazıldığı yığın. |
| `TrackedCount` *(salt okunur)* | `int` |  | Şu an izlenen giriş kontrolü sayısı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Rescan()` | Kökün altında sonradan eklenen kontrolleri de izlemeye alır (kendiliğinden yapılır; yalnız gerekirse çağırın). |
| `Suppress() → IDisposable` | Dönen nesne kapatılana kadar yapılan değişiklikler (örn. koddan değer yükleme) geçmişe yazılmaz; kapanınca kontrollerin güncel değerleri başlangıç sayılır. |
| `Sync()` | Bütün kontrollerin güncel değerini "önceki değer" olarak alır (değerleri koddan yükledikten sonra çağırın). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
