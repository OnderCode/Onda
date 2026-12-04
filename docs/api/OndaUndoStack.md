# OndaUndoStack

Arayüzden bağımsız geri al / yinele yığını: komut ekleme, gruplama (tek adım), sınır, birleştirme penceresi ve "kaydedilmemiş değişiklik" işareti. `var stack = new OndaUndoStack(); stack.Do(new OndaUndoCommand("Ünvan", () => p.Title = old, () => p.Title = yeni)); stack.Undo(); stack.Redo(); using (stack.BeginGroup("Toplu fiyat")) { /* birden çok Do */ }`

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CanRedo` *(salt okunur)* | `bool` | `false` | Yinelenebilecek adım var mı. |
| `CanUndo` *(salt okunur)* | `bool` | `false` | Geri alınabilecek adım var mı. |
| `History` *(salt okunur)* | `IReadOnlyList<OndaUndoEntry>` |  | Geçmiş: eskiden yeniye; geri alınmış adımlar sonda ve [`OndaUndoEntry.IsUndone`](OndaUndoEntry.md) ile işaretli. |
| `InGroup` *(salt okunur)* | `bool` | `false` | Açık bir grup var mı. |
| `IsApplying` *(salt okunur)* | `bool` | `false` | Geri al ve yinele çalışırken true (kontroller bu sırada değerleri yeniden kaydetmesin). |
| `IsDirty` *(salt okunur)* | `bool` | `false` | Son kayıttan ([`MarkSaved`](OndaUndoStack.md)) beri değişiklik var mı. Geri alarak kayıt noktasına dönülürse false olur. |
| `Limit` | `int` | `100` | Saklanacak en çok adım (en az 1; varsayılan 100). Aşılınca en eski adım atılır. |
| `MergeWindow` | `TimeSpan` | `00:00:00.8000000` | Aynı anahtarlı ardışık değişikliklerin tek adım sayılacağı en uzun aralık (varsayılan 800 ms; sıfır = birleştirme kapalı). |
| `RedoCount` *(salt okunur)* | `int` | `0` | Yinelenebilir adım sayısı. |
| `RedoText` *(salt okunur)* | `string` | `"Yinele"` | "Yinele: Ünvan değişikliği"; adım yoksa yalnız "Yinele". |
| `UndoCount` *(salt okunur)* | `int` | `0` | Geri alınabilir adım sayısı. |
| `UndoText` *(salt okunur)* | `string` | `"Geri al"` | "Geri al: Ünvan değişikliği"; adım yoksa yalnız "Geri al". |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Changed` | `EventArgs` | Geri al/yinele kullanılabilirliği, geçmiş ya da kirli durum değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `BeginGroup(string name) → IDisposable` | Sonraki değişiklikleri tek adımda toplar. Bitirmek için dönen nesneyi `using` ile kapatın ya da [`EndGroup`](OndaUndoStack.md) çağırın. |
| `Clear()` | Bütün geçmişi siler. Kirli durum korunur (kayıt noktasına artık dönülemez). |
| `Do(IOndaUndoable command)` | Komutu [`IOndaUndoable.Redo`](IOndaUndoable.md) ile uygular ve geçmişe ekler. |
| `EndGroup()` | En içteki grubu kapatır; içinde hiç değişiklik yoksa geçmişe bir şey eklenmez. |
| `MarkSaved()` | Şu anki durumu "kaydedilmiş" sayar ([`IsDirty`](OndaUndoStack.md) false olur). |
| `Record(IOndaUndoable command)` | Değişiklik zaten yapılmışken (örn. kullanıcı yazdı) komutu yalnız geçmişe ekler. |
| `Redo() → bool` | Geri alınan son adımı yeniden uygular; yapılabildiyse true. |
| `Undo() → bool` | Son adımı geri alır; yapılabildiyse true. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
