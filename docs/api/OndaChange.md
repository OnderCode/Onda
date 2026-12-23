# OndaChange

Bir kayıttaki tek değişiklik: ne zaman, hangi kayıt, hangi alan, eski ve yeni değer, kim.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Field` *(salt okunur)* | `string` |  | Alan adı; ekleme ve silmede boştur. |
| `Item` *(salt okunur)* | `object` |  | Silinen kaydın son hâli (yalnız silmede). |
| `Key` *(salt okunur)* | `object` |  | Kaydın anahtarı. |
| `Kind` *(salt okunur)* | `OndaChangeKind` |  | Tür. |
| `NewValue` *(salt okunur)* | `object` |  | Yeni değer. |
| `OldValue` *(salt okunur)* | `object` |  | Önceki değer. |
| `Time` *(salt okunur)* | `DateTime` |  | Zaman (yerel saat). |
| `User` *(salt okunur)* | `string` |  | Değiştiren kişi; bilinmiyorsa boş. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaChange(DateTime time, object key, string field, object oldValue, object newValue, string user = "")` | Alan değişikliği. Değerler metin olarak saklanıyorsa (denetim tabloları gibi) kültürden bağımsız biçimde olmalıdır (`5.25`, `2026-12-23`); alanın türüne kendiliğinden çevrilir. |
| `Added(DateTime time, object key, string user = "") → OndaChange` *(statik)* | Kayıt ekleme: bu andan önce kayıt yoktur. |
| `Removed(DateTime time, object key, object item, string user = "") → OndaChange` *(statik)* | Kayıt silme. `item` silinen kaydın son hâlidir; verilmezse satır geçmişte gösterilemez. |

## İlgili türler

### OndaChangeKind

Değişikliğin türü.

| Değer | Açıklama |
|---|---|
| `Updated` | Kaydın bir alanı değişti. |
| `Added` | Kayıt eklendi. |
| `Removed` | Kayıt silindi. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
