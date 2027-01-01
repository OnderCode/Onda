# OndaStampMark

Bir kayda basılmış kaşe. Veritabanı tablosuna olduğu gibi eşlenebilir.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Author` | `string` | `""` | Basan. |
| `CreatedAt` | `DateTime` |  | Basıldığı an (yerel saat). |
| `Id` | `string` |  | Kaşenin değişmeyen kimliği. |
| `Name` | `string` | `""` | Kaşenin üstünde yazan: "ONAYLANDI". Rengi aynı adla tanımlanan kaşeden gelir. |
| `RecordKey` | `string` | `""` | Kaydın anahtarı, metin olarak. |
| `RecordType` | `string` | `""` | Kaydın türü (sınıfın adı): "Talep". |
| `X` | `double` | `0.78` | Kaşenin ortasının formdaki yeri, okuma yönünde: 0 satır başı, 1 satır sonu. |
| `Y` | `double` | `0.24` | Kaşenin ortasının formdaki yeri: 0 üst, 1 alt. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
