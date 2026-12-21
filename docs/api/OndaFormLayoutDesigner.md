# OndaFormLayoutDesigner

[`OndaFormLayout`](OndaFormLayout.md) tasarımcısı: içine bırakılan her kontrol etiketli bir form alanı olur (etiket, yayılma, zorunluluk Özellikler penceresinde "LayoutLabel on ..." olarak görünür); projedeki bir sınıftan bütün alanlar BindingSource bağlamalarıyla birlikte tek tıkla üretilir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaContainerDesigner](OndaContainerDesigner.md)

## Metotlar

| Metot | Açıklama |
|---|---|
| `GenerateFields(Type type, bool bind) → bool` | Seçilen sınıfın alanlarını üretir. Bağlama isteniyorsa formdaki uygun BindingSource kullanılır ya da yenisi oluşturulur. |

> Bu sayfada yalnız `OndaFormLayoutDesigner` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaContainerDesigner](OndaContainerDesigner.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
