# OndaPrintColumn

Yazdırılacak tablonun bir kolonu.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [yazdirma › OndaPrintTable ve OndaPrintColumn](../yazdirma.md#ondaprinttable-ve-ondaprintcolumn)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Align` | `HorizontalAlignment?` | `null` | Hizalama. Boşsa sayısal değerler sağa, diğerleri sola yaslanır. |
| `Format` | `string` | `null` | .NET biçim dizesi (ör. "N2", "dd.MM.yyyy"). Metin hücrelerine uygulanmaz. |
| `Header` | `string` | `""` | Başlık metni. |
| `Width` | `float` | `1` | Oransal genişlik: kolonlar sayfa genişliğini bu oranlarla paylaşır (varsayılan 1). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPrintColumn(string header, float width = 1f, HorizontalAlignment? align = null, string format = null)` | Kolonu oluşturur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
