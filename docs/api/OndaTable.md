# OndaTable

Tablo biçimli içe aktarma verisi: CSV ve Excel okuyucularının ortak sonucu. Hücre değerleri metin, sayı (`Double`), `Boolean`, `DateTime` ya da null (boş) olabilir.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ColumnCount` *(salt okunur)* | `int` |  | Sütun sayısı. |
| `Headers` *(salt okunur)* | `IReadOnlyList<string>` |  | Sütun başlıkları (boş olanlar "Sütun N" olarak doldurulur). |
| `Rows` *(salt okunur)* | `IReadOnlyList<object[]>` |  | Veri satırları (başlık satırı hariç); her satır [`Headers`](OndaTable.md) kadar hücre içerir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTable(IReadOnlyList<string> headers, IReadOnlyList<object[]> rows)` | Tabloyu oluşturur. Her satırın uzunluğu başlık sayısına eşitlenir (eksikler boş, fazlalar kesilmez; başlıklar genişletilir). |
| `CellText(object value) → string` *(statik)* | Hücrenin metin karşılığı (invariant kültür; boş hücre ""). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
