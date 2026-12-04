# OndaFilterTerm

Grid filtre satırı ifadesinin türe göre çözülmüş hâli. Sunucu modunda hem bellekteki sağlayıcı ([`Matches`](OndaFilterTerm.md)) hem de [`OndaQueryableDataProvider`](OndaQueryableDataProvider.md) (ifade ağacı) aynı çözümlemeyi kullanır; böylece aynı ifade iki yerde aynı satırları getirir.

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Boolean` *(salt okunur)* | `bool` |  | Mantıksal filtrenin aradığı değer. |
| `From` *(salt okunur)* | `DateTime?` |  | Tarih aralığının başı (dahil); null ise alt sınır yok. |
| `High` *(salt okunur)* | `double?` |  | Sayı aralığının üst ucu (dahil); null ise üst sınır yok. |
| `Kind` *(salt okunur)* | `OndaFilterKind` |  | İfadenin biçimi. |
| `Low` *(salt okunur)* | `double?` |  | Sayı aralığının alt ucu (dahil); null ise alt sınır yok. |
| `Negate` *(salt okunur)* | `bool` |  | Tarih aralığı tersine çevrilmiş mi (`<>15.03.2026`: o gün dışındaki tarihler). |
| `Number` *(salt okunur)* | `double` |  | Sayı karşılaştırmasının değeri. |
| `Op` *(salt okunur)* | `OndaCompare` |  | Sayı karşılaştırmasının işleci. |
| `Text` *(salt okunur)* | `string` |  | Metin filtresinde aranan metin (katlanmamış, kırpılmış). |
| `TextMatch` *(salt okunur)* | `OndaTextMatch` |  | Metin filtresinin eşleşme biçimi. |
| `To` *(salt okunur)* | `DateTime?` |  | Tarih aralığının sonu (hariç); null ise üst sınır yok. |
| `ValueType` *(salt okunur)* | `OndaFilterValueType` |  | Çözümlemenin yapıldığı değer türü. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Matches(object value, CultureInfo culture = null) → bool` | Değer bu filtreye uyuyor mu (bellekteki sağlayıcı ve testler için). Metin eşleşmesi Türkçe harf duyarsızdır ([`OndaText.Fold`](OndaText.md)); boş değer, boş olmayan hiçbir filtreye uymaz. |
| `Parse(string expression, OndaFilterValueType type, CultureInfo culture = null) → OndaFilterTerm` *(statik)* | İfadeyi verilen türe göre çözer. Türe uymayan ifade (sayı kolonunda "abc") metin filtresine düşer. Sayılar ve tarihler `culture` biçimiyle okunur (varsayılan: o anki kültür; tr-TR'de 1.250,50). |
| `ValueTypeOf(Type type) → OndaFilterValueType` *(statik)* | Özellik türünden filtre değer türünü bulur (sayı, tarih, mantıksal; geri kalanı metin). |

## İlgili türler

### OndaCompare

Filtre satırındaki sayı karşılaştırması: >, <, >=, <=, <>, =.

| Değer | Açıklama |
|---|---|
| `Equal` | Eşit (=). |
| `NotEqual` | Eşit değil (`<>`). |
| `Greater` | Büyük (`>`). |
| `GreaterOrEqual` | Büyük ya da eşit (`>=`). |
| `Less` | Küçük (`<`). |
| `LessOrEqual` | Küçük ya da eşit (`<=`). |

### OndaFilterKind

Çözülmüş filtre ifadesinin biçimi.

| Değer | Açıklama |
|---|---|
| `None` | Boş ifade: her değer uyar. |
| `Text` | Metin eşleşmesi ([`Text`](OndaFilterTerm.md), [`TextMatch`](OndaFilterTerm.md)). |
| `Compare` | Sayı karşılaştırması ([`Op`](OndaFilterTerm.md), [`Number`](OndaFilterTerm.md)). |
| `Range` | Kapalı sayı aralığı; uçlardan biri boş olabilir ([`Low`](OndaFilterTerm.md), [`High`](OndaFilterTerm.md)). |
| `DateRange` | Yarı açık tarih aralığı [[`From`](OndaFilterTerm.md), [`To`](OndaFilterTerm.md)); [`Negate`](OndaFilterTerm.md) ise dışı. |
| `Boolean` | Mantıksal eşitlik ([`Boolean`](OndaFilterTerm.md)). |

### OndaFilterValueType

Filtre ifadesinin uygulandığı değer türü: kolonun (özelliğin) türünden belirlenir.

| Değer | Açıklama |
|---|---|
| `Text` | Metin: içerir, `abc*` ile başlar, `=abc` eşittir. |
| `Number` | Sayı: `>1000`, `<>0`, `100..500`, `250` (eşittir). |
| `Date` | Tarih: `15.03.2026`, `03.2026`, `2026`, `>=01.01.2026`, `01.01.2026..31.03.2026`. |
| `Boolean` | Mantıksal: evet/hayır, true/false, 1/0. |

### OndaTextMatch

Metin filtresinin eşleşme biçimi.

| Değer | Açıklama |
|---|---|
| `Contains` | Metnin herhangi bir yerinde geçer (varsayılan). |
| `StartsWith` | Metin bununla başlar (ifade `*` ile biter: `ist*`). |
| `Equals` | Metin tam olarak budur (ifade `=` ile başlar: `=Ankara`). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
