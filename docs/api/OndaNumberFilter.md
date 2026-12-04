# OndaNumberFilter

Çözülmüş sayısal filtre ifadesi: `>1000` → (Greater, 1000).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Op` *(salt okunur)* | `OndaCompare` |  | Karşılaştırma türü. |
| `Value` *(salt okunur)* | `double` |  | Karşılaştırılacak sayı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaNumberFilter(OndaCompare op, double value)` | — |
| `Matches(double? v) → bool` | Değer filtreye uyuyor mu. Boş değer hiçbir sayısal filtreye uymaz. |

## İlgili türler

### OndaCompare

Filtre satırındaki sayı karşılaştırması: >, <, >=, <=, <>, =.

| Değer | Açıklama |
|---|---|
| `Equal` | Eşit (=). |
| `NotEqual` | Eşit değil (`<>`). |
| `Greater` | Büyük (`>`). |
| `GreaterOrEqual` | Büyük ya da eşit (`>=`). |
| `Less` | Küçük (`<`). |
| `LessOrEqual` | Küçük ya da eşit (`<=`). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
