# OndaText

Türkçe harf duyarsız arama: "ışık" yazınca "IŞIK", "Isik", "işık" bulunur. Katlama harf harf yapıldığı için uzunluk değişmez; vurgulama konumları özgün metinde de geçerlidir.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Contains(string text, string foldedWord) → bool` | Katlanmış kelime metinde geçiyor mu (metin burada katlanır). |
| `Fold(string s) → string` | Küçük harfe çevirir ve Türkçe/aksanlı harfleri sadeleştirir (İ, ı → i; ş → s; â → a …). Uzunluk korunur. |
| `Highlights(string text, IReadOnlyList<string> foldedWords) → IReadOnlyList<ValueTuple<int, int>>` | Vurgulanacak aralıklar (başlangıç, uzunluk), özgün metne göre; çakışanlar birleştirilmiş ve sıralı. WinForms grid'i bu aralıkları boyar, Blazor grid'i <mark> ile sarar. |
| `MatchesAll(IReadOnlyList<string> foldedWords, IEnumerable<string> texts) → bool` | Kelimelerin hepsi, verilen metinlerden en az birinde geçiyor mu. Grid aramasının kuralı. |
| `Words(string query) → string[]` | Aranacak ifadeyi boşluklardan kelimelere böler ve katlar. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
