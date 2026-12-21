# OndaFormItem

Etiket + editör çifti. [`OndaFormLayout.AddField`](OndaFormLayout.md) ile oluşturulur.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaFormEntry](OndaFormEntry.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Editor` *(salt okunur)* | `Control` |  | Etiketin işaret ettiği editör. |
| `Error` | `string` |  | Alanın altında hata renginde yazılan hata iletisi (boş: hata yok). Editör bir [`OndaInputBase`](OndaInputBase.md) ise ileti onun kendi hata satırında gösterilir ve kullanıcı yazınca kendiliğinden temizlenir. |
| `Hint` | `string` |  | Alanın altında küçük, soluk yazı (hata varsa onun yerine [`Error`](OndaFormItem.md) görünür). |
| `Label` | `string` |  | Etiket metni. |
| `Required` | `bool` |  | Zorunlu alan: etikete hata renginde "*" çizilir. Editör bir [`OndaInputBase`](OndaInputBase.md) ise onun doğrulaması da zorunlu olur. |
| `Span` | `int` |  | Alanın kaç kolona yayılacağı (en az 1; kolon sayısından büyükse kolon sayısı kadar). |

> Bu sayfada yalnız `OndaFormItem` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaFormEntry](OndaFormEntry.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
