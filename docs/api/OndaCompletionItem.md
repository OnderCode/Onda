# OndaCompletionItem

Otomatik tamamlama listesindeki bir öneri.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Detail` | `string` |  | Sağda soluk yazılan ek bilgi (ör. "tablo · 12 kolon", "varchar(50)"). |
| `InsertText` | `string` |  | Kabul edilince eklenen metin; null ise [`Label`](OndaCompletionItem.md). |
| `Kind` | `OndaCompletionKind` |  | Önerinin türü. |
| `Label` | `string` |  | Listede görünen ve süzmede kullanılan metin. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaCompletionItem(string label, OndaCompletionKind kind = OndaCompletionKind.Text, string detail = "")` | Öneri oluşturur. |

## İlgili türler

### OndaCompletionKind

Otomatik tamamlama önerisinin türü (rozet harfi ve rengi buna göre).

| Değer | Açıklama |
|---|---|
| `Text` | Düz metin. |
| `Keyword` | Anahtar sözcük. |
| `Table` | Tablo. |
| `Column` | Kolon. |
| `Function` | İşlev. |
| `Variable` | Değişken ya da parametre. |
| `Snippet` | Kod parçası. |
| `Property` | Özellik. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
