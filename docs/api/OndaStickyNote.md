# OndaStickyNote

Bir kaydın bir alanına bırakılan yapışkan not. Veritabanı tablosuna olduğu gibi eşlenebilir.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Author` | `string` | `""` | Notu yazan. |
| `CreatedAt` | `DateTime` |  | Yazıldığı an (yerel saat). |
| `Field` | `string` | `""` | Alanın koddaki adı; kolonun `Field`'ı ya da kontrolün adı. |
| `Id` | `string` |  | Notun değişmeyen kimliği. |
| `Label` | `string` | `""` | Alanın not yazılırken ekranda görünen adı. Alan sonradan kalkarsa notun neye ait olduğu bundan anlaşılır. |
| `RecordKey` | `string` | `""` | Kaydın anahtarı, metin olarak. |
| `RecordType` | `string` | `""` | Kaydın türü (sınıfın adı): "Cari". |
| `Text` | `string` | `""` | Notun metni. |
| `Until` | `DateTime?` |  | Notun görüneceği son gün; null ise kaldırılana kadar durur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
