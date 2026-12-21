# OndaToast

Ekranın sağ altında beliren, odak çalmayan bildirimler. `OndaToast.Success("Kayıt başarılı.");` Sağdan kayarak girer, üzerine gelince süre durur (alttaki çubuk kalan süreyi gösterir), sağa sürükleyerek kapatılır, en fazla 4 tanesi görünür; fazlası "+N bildirim" kartında toplanır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [geri-bildirim › OndaToast](../geri-bildirim.md#ondatoast)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `OverflowFormat` *(statik)* | `string` |  | Taşan bildirimlerin toplu kartındaki metin; {0} = sayı. |
| `OverflowHint` *(statik)* | `string` |  | Toplu kartın ikinci satırı. |
| `RightToLeft` *(statik)* | `RightToLeft` |  | Bildirimlerin yönü. `Inherit` (varsayılan): o an etkin olan formun yönü; Yes: bildirimler ekranın solunda, soldan kayarak ve sağdan sola yerleşimle görünür. |
| `UndoText` *(statik)* | `string` |  | "Geri al" desenindeki eylem düğmesinin metni. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `DismissAll()` | Açık bütün bildirimleri kapatır. |
| `Error(string message, string title = null)` | Hata bildirimi gösterir; diğerlerinden uzun (5 sn) kalır. |
| `Info(string message, string title = null)` | Bilgi bildirimi gösterir. |
| `Show(string message, OndaMessageKind kind = OndaMessageKind.Info, string title = null, int durationMs = 3200)` | Bildirim gösterir. |
| `Show(string message, OndaMessageKind kind, string title, ValueTuple<string, Action> action)` | Eylem düğmeli bildirim: `OndaToast.Show("Kayıt silindi", OndaMessageKind.Info, null, action: ("Geri al", () => ...))`. |
| `Success(string message, string title = null)` | Başarı bildirimi gösterir. |
| `Undo(string message, Action undo, string title = null, OndaMessageKind kind = OndaMessageKind.Info)` | "Kayıt silindi — Geri al" deseni: düğmeye basılırsa `undo` çalışır. |
| `Warning(string message, string title = null)` | Uyarı bildirimi gösterir. |

## İlgili türler

### OndaMessageKind

| Değer | Açıklama |
|---|---|
| `Info` | Bilgi mesajı. |
| `Success` | Başarı mesajı. |
| `Warning` | Uyarı mesajı. |
| `Error` | Hata mesajı. |
| `Question` | Soru; onay istemek için. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
