# OndaPeek

Tabloda Boşluk tuşuna basılı tutunca seçili kaydı kart olarak gösterir, bırakınca kapatır; form açmadan bakmak içindir. Kısa basış kartı açık bırakır. Kart açıkken ok tuşları kayıtlar arasında gezdirir, Enter kaydı açar, Esc kartı kapatır. Boşluk'un başka işi olduğu hücrede (düzenlenebilir onay kutusu) Shift+Boşluk kullanılır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `Component`  
**Kılavuz:** [tablo › Hızlı bakış (OndaPeek)](../tablo.md#hızlı-bakış-ondapeek)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CardWidth` | `int` | `340` | Kartın genişliği (mantıksal piksel, 220 ile 720 arası). |
| `Enabled` | `bool` | `true` | Kapalıysa Boşluk kart açmaz. |
| `Grid` | [OndaGrid](OndaGrid.md) | `null` | Kartın bağlı olduğu tablo. Bir tabloya aynı anda tek kart bağlanır; sonuncusu geçerlidir. |
| `IsOpen` *(salt okunur)* | `bool` | `false` | Kart açık mı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `OpenRequested` | `OndaRowEventArgs` | Kart açıkken Enter'a basıldı: kaydın tamamını açın. Dinleyen yoksa Enter, tabloda her zamanki işini yapar. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPeek(OndaGrid grid)` | Kartı tabloya bağlar. |
| `new OndaPeek(IContainer container)` | Tasarımcı için: bileşeni forma ekler, form kapanınca birlikte kapanır. |
| `Card<T>(Func<T, string> title) → OndaPeekCard<T>` | Kartın içeriğini tanımlar; dönen nesneye satırlar eklenir. Yeniden çağrılırsa önceki tanımın yerine geçer. Tablodaki satır `T` türünde değilse kart kolonlardan kurulur. |
| `Close()` | Kartı kapatır ve bekleyen istekleri iptal eder. |
| `Show()` | Seçili kaydın kartını açar ve açık bırakır. Seçili kayıt yoksa bir şey yapmaz. |

## İlgili türler

### OndaRowEventArgs

| Özellik | Tür | Açıklama |
|---|---|---|
| `Index` | int | — |
| `Item` | object | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
