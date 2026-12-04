# OndaTagBox

Etiket / çip girişi (Linear, Notion tarzı): çipler satır satır sarılır, yazdıkça öneri listesi açılır, Enter ya da virgül yeni etiket oluşturur, çipler sürüklenerek yeniden sıralanır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaTagBox ve OndaTag](../girisler.md#ondatagbox-ve-ondatag)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowCustom` | `bool` | `true` | true (varsayılan): listede olmayan metin de yeni etiket olabilir ("“xyz” oluştur"). |
| `AllowReorder` | `bool` | `true` | Çipleri sürükleyerek sıralamaya izin verir. |
| `AutoColor` | `bool` | `false` | true: yeni oluşturulan etiketlere metinden türetilen sabit bir palet rengi verilir. |
| `CreateText` | `string` | `"“{0}” oluştur"` | "Oluştur" satırı; {0} = yazılan metin. |
| `HasInvalidTags` *(salt okunur)* | `bool` | `false` | [`TagValidator`](OndaTagBox.md) tarafından reddedilen çip var mı? |
| `InputName` | `string` | `"Etiket ekle"` | Ekran okuyucu için yazı alanının adı. |
| `InputText` | `string` | `""` | Girilmekte olan (henüz çipe dönmemiş) metin. |
| `Items` *(salt okunur)* | `OndaTagCollection` |  | Etiketler (çip nesneleri). Doğrudan Add/Remove animasyonlu çalışır. |
| `ListName` | `string` | `"Etiketler"` | Ekran okuyucu için liste adı. |
| `MaxLines` | `int` | `4` | Kutu bu kadar satıra kadar büyür, sonrası dikey kaydırılır. |
| `MaxReachedText` | `string` | `"En fazla {0} etiket eklenebilir"` | Üst sınıra ulaşılınca ipucu; {0} = [`MaxTags`](OndaTagBox.md). |
| `MaxSuggestionRows` | `int` | `7` | Öneri listesinde en fazla kaç satır görünsün. |
| `MaxTags` | `int` | `0` | En fazla etiket sayısı (0: sınırsız). |
| `NoMatchText` | `string` | `"Eşleşen etiket yok"` | Öneri kalmayınca (yeni etiket de yoksa) gösterilen metin. |
| `Placeholder` | `string` | `"Etiket ekle…"` | Kutu boşken görünen silik yazı. |
| `ReadOnly` | `bool` | `false` | true: çipler silinemez, sürüklenemez, yazı girilemez. |
| `RemoveText` | `string` | `"Kaldır"` | Silme eylemi adı (erişilebilirlik, ipucu). |
| `Suggestions` *(salt okunur)* | `List<OndaTag>` |  | Yazarken önerilecek etiketler (renkleri çipe geçer). |
| `TagValidator` | `Func<string, bool>` |  | Çip metnini denetler; false dönenler kırmızı kenarlıkla çizilir (örn. geçersiz e-posta). |
| `Tags` *(salt okunur)* | `IList<string>` |  | Etiket metinleri (canlı görünüm). Ekleme [`AddTag`](OndaTagBox.md) kurallarına uyar. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `TagAdding` | `OndaTagAddingEventArgs` | Kullanıcı ya da [`AddTag`](OndaTagBox.md) bir etiket eklemeden önce; iptal edilebilir, metin/renk değiştirilebilir. |
| `TagsChanged` | `EventArgs` | Etiket listesi değişti (ekleme, silme, sıra değişimi). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddSuggestions(IEnumerable<string> texts)` | Öneri listesine düz metinler ekler. |
| `AddTag(string text, Color color = null) → bool` | Etiket ekler. Boşsa, yineleniyorsa (yineleyen çip kısa süre vurgulanır), [`MaxTags`](OndaTagBox.md) doluysa ya da [`TagAdding`](OndaTagBox.md) iptal ederse eklenmez (false). |
| `ClearTags()` | Bütün etiketleri siler. |
| `FocusInput()` | Yazı alanına odaklanır. |
| `MoveTag(int oldIndex, int newIndex) → bool` | Çipi `oldIndex`'ten `newIndex`'e taşır; [`TagsChanged`](OndaTagBox.md) tetiklenir. |
| `RemoveTag(string text) → bool` | Metni eşleşen etiketi kaldırır. |
| `SetTags(IEnumerable<string> texts)` | Bütün etiketleri verilen metinlerle değiştirir (yineleyenler atlanır). |

## İlgili türler

### OndaTagAddingEventArgs

Etiket eklenirken: iptal edilebilir; metin ve renk değiştirilebilir.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Color` | Color | Eklenecek rengi (değiştirilebilir). |
| `Text` | string | Eklenecek metin (değiştirilebilir). |

> Bu sayfada yalnız `OndaTagBox` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
