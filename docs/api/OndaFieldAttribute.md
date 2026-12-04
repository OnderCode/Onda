# OndaFieldAttribute

Özelliğin üretilen formdaki alanını ayarlar.

**Paket:** `Onda.Core`  
**Türediği sınıf:** `Attribute`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Choices` | `string[]` |  | Açılır liste seçenekleri (string + Choice). Enum'da üye sayısı kadar verilirse görünen adlar olur. |
| `Group` | `string` | `null` | Bölüm başlığı: değiştiği yerde formda başlık satırı açılır. |
| `Help` | `string` | `null` | Kutunun altındaki açıklama. |
| `Kind` | `OndaFieldKind` | `Auto` | Alan türü (varsayılan otomatik). |
| `Label` | `string` | `null` | Alan başlığı (boşsa özellik adından: `DogumTarihi` → "Dogum tarihi"). |
| `Order` | `int` | `0` | Sıra; verilmeyenler sıralılardan sonra, tanım sırasıyla gelir. |
| `ReadOnly` | `bool` | `false` | Salt okunur gösterilir, değiştirilemez. |
| `Required` | `bool` | `false` | Boş bırakılamaz. |
| `Span` | `bool` | `false` | Alan satırın tamamını kaplar. |
| `Suffix` | `string` | `null` | Kutunun sağındaki sabit yazı (₺, kg, gün…). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaFieldAttribute(string label)` | Alan başlığını verir. |

## İlgili türler

### OndaFieldKind

Üretilen formdaki alanın türü. `OndaFieldKind.Auto`: özellik türüne ve adına göre seçilir.

| Değer | Açıklama |
|---|---|
| `Auto` | Türe ve ada göre otomatik (ör. decimal Tutar → Money, string Iban → Iban, bool → Bool). |
| `Text` | Düz metin. |
| `Tckn` | T.C. kimlik numarası (doğrulamalı). |
| `Vkn` | Vergi kimlik numarası (doğrulamalı). |
| `Iban` | IBAN (doğrulamalı, biçimli). |
| `Phone` | Telefon. |
| `Email` | E-posta. |
| `Integer` | Tam sayı. |
| `Decimal` | Ondalıklı sayı. |
| `Money` | Tutar (₺, binlik ayırıcı). |
| `Date` | Tarih seçici. |
| `Bool` | Açma/kapama anahtarı. |
| `Choice` | Açılır liste (string için [`Choices`](OndaFieldAttribute.md) gerekir; enum'da üyeler). |
| `Multiline` | Uzun metin (satırın tamamını kaplar). |
| `Password` | Parola (göster/gizle düğmeli; tabloya kolon olarak eklenmez). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
