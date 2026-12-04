# OndaCompletionContext

Otomatik tamamlama sağlayıcısına verilen durum.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Column` *(salt okunur)* | `int` |  | İmlecin sütunu (1 tabanlı). |
| `Editor` *(salt okunur)* | [OndaCodeEditor](OndaCodeEditor.md) |  | Düzenleyici (tüm metne [`OndaCodeEditor.Lines`](OndaCodeEditor.md) ile ulaşılır). |
| `Explicit` *(salt okunur)* | `bool` |  | true: kullanıcı Ctrl+Space ile istedi; false: yazarken kendiliğinden açılıyor. |
| `Language` *(salt okunur)* | `OndaCodeLanguage` |  | Düzenleyicinin dili. |
| `Line` *(salt okunur)* | `int` |  | İmlecin satırı (1 tabanlı). |
| `LineText` *(salt okunur)* | `string` |  | İmlecin bulunduğu satırın tamamı. |
| `TextBeforeCaret` *(salt okunur)* | `string` |  | Satırın imlece kadar olan kısmı (ör. "SELECT * FROM mus" ya da "m."). |
| `Word` *(salt okunur)* | `string` |  | İmlecin hemen solundaki yazılmakta olan sözcük (harf, rakam, alt çizgi); boş olabilir. |

## İlgili türler

### OndaCodeLanguage

Kod düzenleyicinin sözdizimi renklendirme dili.

| Değer | Açıklama |
|---|---|
| `PlainText` | Renklendirme yok. |
| `Sql` | SQL (anahtar sözcükler büyük/küçük harf duyarsız). |
| `Json` | JSON (açıklama satırlarına da izin verir). |
| `CSharp` | C#. |
| `Xml` | XML / HTML. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
