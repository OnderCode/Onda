# OndaCodeEditor

Sıfırdan çizilen kod düzenleyici: satır numaraları, sözdizimi renklendirme (SQL, JSON, C#, XML), geri al/yinele, otomatik girinti ve parantez kapatma, bul/değiştir (Ctrl+F / Ctrl+H), satıra git (Ctrl+G), otomatik tamamlama (Ctrl+Space) ve tanılar (dalgalı alt çizgi). Yalnız görünen satırlar çizilir; on binlerce satırda akıcıdır. Satır sonları metinde '\n' olarak tutulur. Satır ve sütun numaraları 1 tabanlıdır. Sözcük kaydırma (WordWrap) yoktur.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [gelistirici-araclari › OndaCodeEditor](../gelistirici-araclari.md#ondacodeeditor)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AutoClosePairs` | `bool` | `true` | Parantez ve tırnakları otomatik kapat, kapanışın üzerine yaz, seçimi çevrele. |
| `AutoComplete` | `bool` | `true` | Yazarken öneri listesi kendiliğinden açılsın (sağlayıcı verilmişse). Ctrl+Space her zaman çalışır. |
| `CanRedo` *(salt okunur)* | `bool` | `false` | Yinelenebilecek bir işlem var mı. |
| `CanUndo` *(salt okunur)* | `bool` | `false` | Geri alınabilecek bir işlem var mı. |
| `CaretColumn` *(salt okunur)* | `int` | `1` | İmlecin sütunu (1 tabanlı; sekme tek karakter sayılır). |
| `CaretLine` *(salt okunur)* | `int` | `1` | İmlecin satırı (1 tabanlı). |
| `CompletionProvider` | `Func<OndaCompletionContext, IEnumerable<OndaCompletionItem>>` |  | Otomatik tamamlama sağlayıcısı. Yazarken (ya da Ctrl+Space ile) çağrılır; döndürdüğü öneriler yazılan sözcüğe göre düzenleyici tarafından süzülür ve sıralanır. null ise tamamlama kapalıdır. |
| `InsertSpaces` | `bool` | `true` | Tab tuşu boşluk girsin (true) ya da sekme karakteri (false). |
| `Language` | `OndaCodeLanguage` | `PlainText` | Sözdizimi renklendirme dili. |
| `LineCount` *(salt okunur)* | `int` | `1` | Satır sayısı (en az 1). |
| `Lines` *(salt okunur)* | `IReadOnlyList<string>` |  | Satırlar (salt okunur görünüm; satır sonu karakteri içermez). |
| `Markers` *(salt okunur)* | `IReadOnlyList<OndaCodeMarker>` |  | Şu anda gösterilen tanılar. |
| `ReadOnly` | `bool` | `false` | Yalnız okunur: metin değiştirilemez, kopyalama ve gezinme çalışır. |
| `SelectedText` *(salt okunur)* | `string` | `""` | Seçili metin. |
| `SelectionLength` | `int` | `0` | Seçimin uzunluğu (karakter). |
| `SelectionStart` | `int` | `0` | Seçimin başlangıcı (metnin başından karakter sırası). |
| `ShowLineNumbers` | `bool` | `true` | Solda satır numaralarını (ve tanı noktalarını) göster. |
| `TabSize` | `int` | `4` | Sekme genişliği (1–16 karakter). |
| `Text` | `string` | `""` | Düzenleyicinin metni (satır sonu '\n'). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `CaretMoved` | `EventArgs` | İmleç ya da seçim değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `ClearMarkers()` | Bütün tanıları kaldırır. |
| `ClearUndo()` | Geri alma geçmişini temizler. |
| `CloseFind()` | Bul / satıra git çubuğunu kapatır ve odağı düzenleyiciye verir. |
| `Copy()` | Seçimi (yoksa geçerli satırı) panoya kopyalar. |
| `Cut()` | Seçimi (yoksa geçerli satırı) keser. |
| `Find(string text, bool matchCase = false, bool forward = true) → bool` | İmlecin (seçimin) ötesindeki sonraki ya da önceki eşleşmeyi seçer; sonda baştan devam eder. Büyük/küçük harf duyarsız aramada Türkçe katlama uygulanır ("isi" ile "ISI", "ısı", "İSİ" eşleşir). Bulunursa true. |
| `FindCount(string text, bool matchCase = false) → int` | Metindeki eşleşme sayısı. |
| `GoToLine(int line)` | İmleci verilen satıra (1 tabanlı) götürür ve satırı görünüm ortasına alır. |
| `InsertText(string text)` | İmlecin yerine metin ekler (seçim varsa yerine geçer). |
| `Paste()` | Panodaki metni imlecin yerine yapıştırır. |
| `Redo()` | Geri alınan işlemi yineler. |
| `Replace(string find, string replacement, bool matchCase = false) → bool` | Seçili metin aranan metinle eşleşiyorsa onu `replacement` ile değiştirir ve sonrakine geçer (true döner); eşleşmiyorsa yalnız sonraki eşleşmeyi seçer (false döner). |
| `ReplaceAll(string find, string replacement, bool matchCase = false) → int` | Bütün eşleşmeleri tek geri alma adımıyla değiştirir; değiştirilen sayıyı döner. |
| `Select(int start, int length)` | Seçimi ayarlar (karakter sırasıyla). |
| `SelectAll()` | Bütün metni seçer. |
| `SetMarkers(IEnumerable<OndaCodeMarker> markers)` | Verilen tanıları gösterir (öncekilerin yerine geçer): dalgalı alt çizgi, satır numarası yanında nokta ve üzerine gelince ipucu. |
| `ShowCompletion()` | Öneri listesini açar (Ctrl+Space); sözcük boşsa bütün öneriler listelenir. |
| `ShowFind(bool replace = false)` | Üstte Bul çubuğunu açar (Ctrl+F); `replace` true ise değiştirme satırıyla (Ctrl+H). |
| `ShowGoTo()` | Satıra git çubuğunu açar (Ctrl+G). |
| `Undo()` | Son işlemi geri alır. |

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

> Bu sayfada yalnız `OndaCodeEditor` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
