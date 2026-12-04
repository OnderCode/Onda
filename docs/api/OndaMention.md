# OndaMention

Metne eklenmiş bir etiket (@kişi, #kayıt): tetik karakteri, kayıt kimliği, görünen ad ve metindeki yeri.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Display` *(salt okunur)* | `string` |  | Metinde göründüğü hâli ("@Ayşe Demir"). |
| `Id` *(salt okunur)* | `string` |  | Etiketlenen kişinin/kaydın kimliği. |
| `Length` *(salt okunur)* | `int` |  | Metindeki uzunluk (tetik karakteri dahil). |
| `Start` *(salt okunur)* | `int` |  | [`OndaMentionBox.PlainText`](OndaMentionBox.md) içindeki başlangıç konumu. |
| `Text` *(salt okunur)* | `string` |  | Görünen ad (tetik karakteri olmadan). |
| `Trigger` *(salt okunur)* | `char` |  | Etiketi başlatan karakter ('@', '#'). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaMention(char trigger, string id, string text, int start, int length)` | Etiketi oluşturur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
