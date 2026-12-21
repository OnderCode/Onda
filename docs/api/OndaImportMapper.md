# OndaImportMapper<T>

Tablo başlıklarını `T` özelliklerine eşler ve satırları nesneye çevirir. Eşleştirme özellik adı, [Display(Name)] ya da [DisplayName] ile yapılır; Türkçe harf, boşluk ve işaret duyarsızdır ("Ürün Adı" → `UrunAdi`). Değerler özelliğin türüne çevrilir (sayı "1.234,56" / "1,234.56", tarih, evet/hayır, enum…).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Culture` | `CultureInfo` |  | Sayı ve tarih çevirisinde belirsiz durumlar için kullanılan kültür (varsayılan tr-TR). |
| `Properties` *(salt okunur)* | `IReadOnlyList<OndaImportProperty>` |  | Eşleştirilebilen hedef özellikler. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AutoMap(IReadOnlyList<string> headers) → string[]` | Her başlık için özellik adını önerir (eşleşme yoksa null). Bir özellik en çok bir başlığa verilir (soldaki kazanır). Önce özellik adı, sonra görünen ad karşılaştırılır. |
| `Check(string property, Func<object, string> check) → OndaImportMapper<T>` | Özellik için çevrilmiş değeri denetleyen kural ekler: hata iletisini döndürür, geçerliyse null. |
| `Map(OndaTable table, IReadOnlyList<string> mapping = null) → OndaImportResult<T>` | Satırları nesnelere çevirir. `mapping`: her sütun için özellik adı (null/boş = atla); verilmezse [`AutoMap`](OndaImportMapper.md) kullanılır. Hatası olan satır atlanır ve hatalar listelenir. |
| `Require(string property) → OndaImportMapper<T>` | Özelliği zorunlu yapar (boş hücre hata olur). |
| `TypeName(Type type) → string` *(statik)* | Hedef türün kullanıcıya gösterilen adı ("tam sayı", "tarih"…). |
| `Validate(string property, Func<string, bool> isValid, string message = null) → OndaImportMapper<T>` | Özellik için doğrulama kuralı ekler. `isValid` hücrenin metnini alır; `OndaRules.Tckn`, `OndaRules.Email` gibi yöntemler doğrudan verilebilir. Boş hücreler denetlenmez. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
