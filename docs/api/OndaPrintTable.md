# OndaPrintTable

Yazdırılacak tablo: kolonlar, satırlar ve isteğe bağlı toplam satırı.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [yazdirma › OndaPrintTable ve OndaPrintColumn](../yazdirma.md#ondaprinttable-ve-ondaprintcolumn)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` *(salt okunur)* | `List<OndaPrintColumn>` |  | Kolonlar. |
| `RepeatHeader` | `bool` | `true` | Tablo sayfalara bölününce başlık satırı her sayfada yinelenir. |
| `Rows` *(salt okunur)* | `List<object[]>` |  | Satırlar; her satır kolon sayısı kadar hücre içerir (eksikler boş sayılır). |
| `TotalsRow` | `object[]` |  | Tablonun altında kalın çizgiyle gösterilen toplam satırı (isteğe bağlı). |
| `Zebra` | `bool` | `true` | Tek sıralı satırları hafif gri boyar. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddColumn(string header, float width = 1f, HorizontalAlignment? align = null, string format = null) → OndaPrintTable` | Kolon ekler. |
| `AddRow(params object[] cells) → OndaPrintTable` | Satır ekler. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
