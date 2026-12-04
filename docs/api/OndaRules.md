# OndaRules

Türkiye'ye özgü doğrulama ve normalleştirme kuralları: TCKN, VKN, IBAN, telefon, e-posta. Arayüzden bağımsızdır; WinForms'ta `OndaValidate`, Blazor'da form alanları bunu kullanır.

**Paket:** `Onda.Core`  
**Kılavuz:** [girisler › OndaRules (Onda.Core)](../girisler.md#ondarules-ondacore)

## Metotlar

| Metot | Açıklama |
|---|---|
| `CompactIban(string s) → string` | IBAN'ı boşluksuz, büyük harfli hale getirir. |
| `Digits(string s) → string` | Yalnız rakamları bırakır. |
| `Email(string s) → bool` | E-posta adresi biçimini denetler (baştaki/sondaki boşluklar yok sayılır; null geçersizdir). |
| `FormatIban(string s) → string` | IBAN'ı dörder karakterlik gruplara böler: TR33 0006 1005 … |
| `FormatPhone(string s) → string` | 0 (532) 123 45 67 biçimi; geçersizse dokunmaz. |
| `Iban(string s) → bool` | IBAN: ISO 13616 mod-97 kontrolü (TR için 26 karakter). |
| `Phone(string s) → bool` | Türkiye telefon numarası: 10 hane, alan kodu 2–5 ile başlar. |
| `PhoneDigits(string s) → string` | Telefonu 10 haneye indirger (başındaki 0 / 90 atılır). |
| `Tckn(string s) → bool` | T.C. Kimlik No: 11 hane, ilk hane 0 olamaz, 10. ve 11. hane kontrol algoritması. |
| `Vkn(string s) → bool` | Vergi Kimlik No: 10 hane, GİB kontrol algoritması. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
