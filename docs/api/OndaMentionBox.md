# OndaMentionBox

Yorum/not kutusu: çok satırlı yazı alanı; `@` ile kişi, `#` ile kayıt önerisi (Türkçe katlamalı arama), seçilen etiket metinde çip olarak görünür ve tek parça silinir. [`Mentions`](OndaMentionBox.md), [`PlainText`](OndaMentionBox.md), [`ToMarkup`](OndaMentionBox.md)/[`FromMarkup`](OndaMentionBox.md) ("@[Ayşe Demir](u:42)"), Ctrl+Enter ile [`Submit`](OndaMentionBox.md), isteğe bağlı gönder düğmesi ve karakter sayacı vardır. Çizimi ve düzenlemesi kontrolün kendisindedir (standart TextBox çipleri metin içinde gösteremez).

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaMentionBox](../girisler.md#ondamentionbox)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CaretIndex` | `int` | `0` | İmlecin metindeki konumu. |
| `ErrorText` *(salt okunur)* | `string` | `""` | Doğrulama hatası metni. |
| `HasError` *(salt okunur)* | `bool` | `false` | Hata var mı. |
| `MaxLength` | `int` | `0` | En çok karakter (0 = sınırsız). Sınır varsa sayaç görünür. |
| `MentionSources` *(salt okunur)* | `IDictionary<char, Func<string, IEnumerable<OndaMentionItem>>>` |  | Tetik karakterine göre öneri sağlayıcılar: yazılan sorgu verilir, öneriler döner. Örn. `MentionSources['@'] = q => people.Where(...)`. |
| `Mentions` *(salt okunur)* | `IReadOnlyList<OndaMention>` |  | Metindeki etiketler (sırayla). |
| `Placeholder` | `string` | `"Yorum yazın… @ ile kişi, # ile kayıt eti…"` | Boşken görünen ipucu (boşsa dil metni). |
| `PlainText` | `string` | `""` | Etiketlerin görünen adlarıyla düz metin. |
| `ReadOnly` | `bool` | `false` | Yalnız okunur: yazılamaz, öneri açılmaz. |
| `Required` | `bool` | `false` | Boş bırakılamaz ([`ValidateInput`](OndaMentionBox.md)). |
| `SelectionLength` *(salt okunur)* | `int` | `0` | Seçilen karakter sayısı. |
| `SelectionStart` *(salt okunur)* | `int` | `0` | Seçimin başlangıcı. |
| `SendText` | `string` | `"Gönder"` | Gönder düğmesinin metni (boşsa dil metni). |
| `ShowCounter` | `bool` | `true` | [`MaxLength`](OndaMentionBox.md) varken karakter sayacını göster. |
| `ShowSendButton` | `bool` | `true` | Sağ altta Gönder düğmesi göster. |
| `SuggestionRows` | `int` | `6` | Öneri listesinde en çok kaç satır görünsün (3..10). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `MentionAdded` | `OndaMentionEventArgs` | Öneriden bir etiket eklenince. |
| `Submit` | `OndaMentionSubmitEventArgs` | Ctrl+Enter ya da gönder düğmesiyle yorum gönderilince (boş metin gönderilmez). |
| `ValidateValue` | `OndaValidateEventArgs` | Özel doğrulama ([`ValidateInput`](OndaMentionBox.md)); hata varsa `OndaValidateEventArgs.Error`'a mesaj yazın. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddSource(char trigger, IEnumerable<OndaMentionItem> items)` | Sabit bir listeyi (Türkçe katlamalı arama, baştan eşleşenler önce) tetik karakterine bağlar. |
| `AddSource(char trigger, Func<string, IEnumerable<OndaMentionItem>> provider)` | Sorguya göre bir sağlayıcı bağlar (sunucu araması vb.). |
| `Clear()` | Bütün metni ve etiketleri siler. |
| `FocusInput()` | Odağı kutuya verir. |
| `FromMarkup(string markup)` | [`ToMarkup`](OndaMentionBox.md) biçimindeki metni yükler; imleç sona gider. |
| `InsertText(string text)` | İmleç konumuna metin ekler (seçiliyse onun yerine). |
| `PerformSubmit() → bool` | Yorumu gönderir (Ctrl+Enter ile aynı); boşsa false. |
| `SetError(string message)` | Hata mesajını elle gösterir (boş/null = temizler). |
| `ToMarkup() → string` | Metni "@[Ayşe Demir](u:42)" biçiminde verir (saklamak için). |
| `ValidateInput() → bool` | Boşluk ve özel kuralları denetler; hata varsa kutuda gösterir. |

## İlgili türler

### OndaMentionEventArgs

Etiket eklenince.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Mention` | OndaMention | Eklenen etiket. |

### OndaMentionSubmitEventArgs

Gönderilen yorum.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Markup` | string | Etiketleri "@[Ad](u:id)" biçiminde taşıyan metin (saklamak için). |
| `Mentions` | IReadOnlyList<OndaMention> | Metindeki etiketler. |
| `PlainText` | string | Etiketlerin görünen adlarıyla düz metin. |

### OndaValidateEventArgs

| Özellik | Tür | Açıklama |
|---|---|---|
| `Error` | string | Boş bırakılırsa geçerli sayılır. |
| `Value` | string | — |

> Bu sayfada yalnız `OndaMentionBox` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
