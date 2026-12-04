# OndaTurkey

Türkiye'nin idari yapısı: 81 il ve 973 ilçe (plaka sırasıyla), posta kodu kuralları. Arayüzden bağımsızdır; WinForms adres kutusu ve Blazor bileşenleri aynı veriyi kullanır.

**Paket:** `Onda.Core`  
**Kılavuz:** [girisler › OndaAddressPicker, OndaAddress ve OndaTurkey](../girisler.md#ondaaddresspicker-ondaaddress-ve-ondaturkey)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DistrictCount` *(salt okunur)* *(statik)* | `int` |  | Toplam ilçe sayısı (973). |
| `Provinces` *(salt okunur)* *(statik)* | `IReadOnlyList<OndaProvince>` |  | 81 il, plaka sırasıyla (1 Adana … 81 Düzce). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Districts(int provinceCode) → IReadOnlyList<string>` | İlin bütün ilçeleri, Türkçe alfabetik sırada. Geçersiz plaka için boş liste. |
| `Districts(string provinceName) → IReadOnlyList<string>` | İlin bütün ilçeleri (il adı harf ve büyük/küçük harf duyarsız aranır). Bulunamazsa boş liste. |
| `FindDistrict(int provinceCode, string text) → string` | İlin ilçesini adından bulur (harf duyarsız); bulunamazsa null (düzgün yazımı döner). |
| `FindProvince(string text) → OndaProvince` | İli adından bulur: "istanbul", "İSTANBUL", "Istanbul" hepsi aynı ili verir; "Afyon", "Maraş" gibi kısa adlar da tanınır. Bulunamazsa null. |
| `IsValidPostalCode(string postalCode, int? provinceCode = null) → bool` | Posta kodu geçerli mi: tam 5 hane, ilk iki hane 01..81. `provinceCode` verilirse il ile de uyuşmalıdır. |
| `ProvinceFromPostalCode(string postalCode) → OndaProvince` | Posta kodunun ilk iki hanesi plaka kodudur; geçerli bir il bulunursa onu verir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
