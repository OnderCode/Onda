# OndaPrintPreview

Baskı önizleme penceresi: gri zemin üzerinde gölgeli A4 sayfalar, solda sayfa küçük resimleri, üstte araç çubuğu (Yazdır, PDF olarak kaydet, Dikey/Yatay, yakınlaştırma, sayfa gezinme). Sayfa kâğıdı temadan bağımsız beyazdır. Klavye: PageUp/PageDown, Home/End, Ctrl+P, Ctrl + tekerlek yakınlaştırma, Esc kapatır. `OndaPrintPreview.Show(this, doc);`

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaForm](OndaForm.md) → `Form`  
**Kılavuz:** [yazdirma › OndaPrintPreview](../yazdirma.md#ondaprintpreview)

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPrintPreview(OndaPrintDocument doc)` | Belge için önizleme penceresi oluşturur ([`Show`](OndaPrintPreview.md) doğrudan açar). |
| `Show(IWin32Window owner, OndaPrintDocument doc)` *(statik)* | Önizlemeyi modal olarak açar. Kapanınca ne yazdırma ne de PDF kaydı zorunludur. |

> Bu sayfada yalnız `OndaPrintPreview` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaForm](OndaForm.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
