# OndaTextBox

Akıllı giriş kutusu: türe göre (TCKN, VKN, IBAN, telefon, e-posta, tutar…) tuş filtresi, otomatik biçimlendirme ve doğrulama. Parolada göster/gizle düğmesi.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaTextBox](../girisler.md#ondatextbox)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CleanText` *(salt okunur)* | `string` | `""` | Kaydetmeye hazır sade değer: IBAN boşluksuz, telefon 10 hane, diğerleri kırpılmış. |
| `Kind` | `OndaInputKind` | `Text` | Giriş türü; tuş filtresini, biçimlendirmeyi ve doğrulamayı belirler. |
| `Number` | `decimal?` | `null` | Sayısal türlerde değer (Money, Decimal, Integer). Geçersizse null. |

## İlgili türler

### OndaInputKind

OndaTextBox'ın giriş türü.

| Değer | Açıklama |
|---|---|
| `Text` | Serbest metin. |
| `Password` | Parola: yazı gizlenir, göster/gizle düğmesi çıkar. |
| `Integer` | Tam sayı. |
| `Decimal` | Ondalıklı sayı. |
| `Money` | Tutar: sağa yaslı, ₺ eki, iki ondalık. |
| `Tckn` | T.C. Kimlik No (11 hane, algoritma kontrolü). |
| `Vkn` | Vergi Kimlik No (10 hane, algoritma kontrolü). |
| `Iban` | IBAN (büyük harf, mod-97 kontrolü). |
| `Phone` | Türkiye telefon numarası. |
| `Email` | E-posta adresi. |

> Bu sayfada yalnız `OndaTextBox` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
