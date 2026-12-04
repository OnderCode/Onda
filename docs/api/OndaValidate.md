# OndaValidate

Türkiye'ye özgü doğrulamalar (TCKN, VKN, IBAN, telefon) ve form geneli doğrulama. Kuralların kendisi arayüzden bağımsız [`OndaRules`](OndaRules.md)'dadır (Onda.Core); bu sınıf WinForms tarafıdır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [liste-ve-form › OndaValidate](../liste-ve-form.md#ondavalidate)

## Metotlar

| Metot | Açıklama |
|---|---|
| `All(Control root) → bool` | Kapsayıcının içindeki bütün Onda giriş alanlarını doğrular, ilk hatalı alana odaklanır. Kaydet butonunda: `if (!OndaValidate.All(this)) return;` |
| `All(Control root, out OndaInputBase firstInvalid) → bool` | Gizli sekmelerdeki alanlar da doğrulanır; ilk hatalı alan `firstInvalid`'de döner. |
| `CompactIban(string s) → string` | IBAN'ı boşluksuz, büyük harfli hale getirir. |
| `Descendants<T>(Control root) → IEnumerable<T>` | Kapsayıcının iç içe bütün alt kontrollerinden `T` türünde olanları sırayla döndürür. |
| `Digits(string s) → string` | Yalnız rakamları bırakır. |
| `Email(string s) → bool` | E-posta adresi biçimini denetler (kullanıcı@alan.uzantı). |
| `FormatIban(string s) → string` | IBAN'ı dörder karakterlik gruplara böler. |
| `FormatPhone(string s) → string` | Telefonu 0 (532) 123 45 67 biçimine getirir; 10 hane değilse dokunmaz. |
| `Iban(string s) → bool` | IBAN: ISO 13616 mod-97 kontrolü (TR için 26 karakter). |
| `Phone(string s) → bool` | Türkiye telefon numarası: 10 hane, alan kodu 2–5 ile başlar. |
| `PhoneDigits(string s) → string` | Telefonu 10 haneye indirger (başındaki 0 / 90 atılır). |
| `Tckn(string s) → bool` | T.C. Kimlik No: 11 hane, 10. ve 11. hane kontrol algoritması. |
| `Vkn(string s) → bool` | Vergi Kimlik No: 10 hane, GİB kontrol algoritması. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
