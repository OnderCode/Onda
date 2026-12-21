# OndaFormLayout

Form yerleşimi: etiket + alan çiftlerini elle hizalamadan düzgün bir form ekranı kurar (DevExpress LayoutControl'ün sade karşılığı). Alanlar [`Columns`](OndaFormLayout.md) kolona soldan sağa, yukarıdan aşağıya dizilir; genişlik [`MinColumnWidth`](OndaFormLayout.md)'e yetmezse kolon sayısı kendiliğinden azalır. Gruplar ([`AddGroup`](OndaFormLayout.md)) başlıklıdır ve daraltılabilir; görünmez alan yer kaplamaz. İçerik taşarsa dikey kaydırılır. Etikete tıklamak alana odak verir; sekme sırası ekleme sırasındadır.

Editör olarak verilen [`OndaInputBase`](OndaInputBase.md) türevlerinin kendi `Label`'ı boşaltılır (etiketi yerleşim çizer); ipucu ve hata iletisi onların kendi alt satırında görünür. Diğer kontrollerde yerleşim alanın altına kendisi yazar.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPanel](OndaPanel.md) → `Panel`  
**Kılavuz:** [liste-ve-form › OndaFormLayout](../liste-ve-form.md#ondaformlayout)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `int` | `1` | Kolon sayısı (varsayılan 1). Genişlik yetmezse [`MinColumnWidth`](OndaFormLayout.md)'e göre kendiliğinden azalır. |
| `ContentPadding` | `Padding` |  | İçerik kenar boşluğu (mantıksal piksel). |
| `EffectiveColumns` *(salt okunur)* | `int` | `1` | Şu anki yerleşimin etkin kolon sayısı (genişlik azaldıysa [`Columns`](OndaFormLayout.md)'tan küçük olabilir). |
| `Entries` *(salt okunur)* | `IReadOnlyList<OndaFormEntry>` |  | Eklenen öğeler (alan, grup, satır, ayırıcı) ekleme sırasıyla. |
| `Items` *(salt okunur)* | `IEnumerable<OndaFormItem>` |  | Etiketli alanlar ([`OndaFormItem`](OndaFormItem.md)) ekleme sırasıyla. |
| `LabelPosition` | `OndaLabelPosition` | `Left` | Etiketin konumu: alanın solu (varsayılan) ya da üstü. |
| `MaxLabelWidth` | `int` | `160` | Soldaki etiket kolonunun en geniş hali (mantıksal piksel, varsayılan 160); uzun etiket üç nokta ile kısalır, üzerine gelince tam metin ipucu olur. |
| `MinColumnWidth` | `int` | `260` | Bir kolonun en az genişliği (mantıksal piksel, varsayılan 260): daha dar olacaksa kolon sayısı azalır. |
| `PreferredContentSize` *(salt okunur)* | `Size` |  | Bütün kolonlar yan yana sığacak genişlik ve o genişlikteki içerik yüksekliği. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddButtons(params Control[] controls) → OndaFormRow` | Kontrolleri (ör. Kaydet/Vazgeç) tam genişlikli bir satıra, kendi genişliklerinde sağa yaslı koyar. |
| `AddField(string label, Control editor, int span = 1, bool required = false, string hint = null) → OndaFormItem` | Etiket + editör çifti ekler. `span` kolon kadar yayılır; `required` etikete "*" çizer; `hint` alanın altına küçük soluk yazı koyar. Alan o an açık olan gruba girer. |
| `AddGroup(string title) → OndaFormGroup` | Başlıklı grup açar; sonraki alan/satır/ayırıcılar bu gruba girer ([`EndGroup`](OndaFormLayout.md) ya da yeni grupa kadar). |
| `AddRow(params Control[] controls) → OndaFormRow` | Kontrolleri tam genişlikli bir satıra, satır genişliğine eşit bölüşerek koyar (kontrol yüksekliği korunur). |
| `AddSeparator() → OndaFormDivider` | Tam genişlikli ince ayırıcı çizgi ekler. |
| `AddSpacer() → OndaFormDivider` | Tam genişlikli boş aralık ekler. |
| `Clear()` | Bütün öğeleri çıkarır; kontroller yok edilmez. |
| `EndGroup()` | Açık grubu kapatır: sonraki öğeler grupsuz eklenir. |
| `GetContentHeight(int width) → int` | Verilen genişlikte içeriğin gerektirdiği yükseklik (kenar boşlukları dahil, mantıksal değil gerçek piksel). |
| `GetEntryBounds(OndaFormEntry entry) → Rectangle` | Öğenin içerik koordinatlarındaki (kaydırma ofseti olmadan) kutusu; görünmüyorsa boş. |
| `GetLabelBounds(OndaFormItem item) → Rectangle` | Alanın etiket kutusu (içerik koordinatları); görünmüyorsa boş. |
| `GetLayoutHint(Control control) → string` | Alanın altındaki ipucu. |
| `GetLayoutLabel(Control control) → string` | Alanın etiketi. |
| `GetLayoutOrder(Control control) → int` | Alanın formdaki sırası (küçük önce). Tasarımcı her alana sırayla verir; akıllı etiketteki "yukarı/aşağı taşı" değiştirir. |
| `GetLayoutRequired(Control control) → bool` | Alan zorunlu mu (etikette "*"). |
| `GetLayoutSpan(Control control) → int` | Alanın kaç kolona yayılacağı. |
| `MoveField(Control control, int delta)` | Alanı form içinde `delta` kadar (−1 yukarı, +1 aşağı) taşır; sıra numaralarını yeniden verir. |
| `Remove(OndaFormEntry entry)` | Öğeyi (ve alan/satırsa kontrollerini) yerleşimden çıkarır; kontroller yok edilmez. |
| `SetLayoutHint(Control control, string value)` | Alanın ipucunu ayarlar. |
| `SetLayoutLabel(Control control, string value)` | Alanın etiketini ayarlar. |
| `SetLayoutOrder(Control control, int value)` | Alanın sırasını ayarlar ve yerleşimi yeniden dizer. |
| `SetLayoutRequired(Control control, bool value)` | Alanın zorunluluğunu ayarlar. |
| `SetLayoutSpan(Control control, int value)` | Alanın kaç kolona yayılacağını ayarlar. |
| `ValidateAll() → bool` | Bütün alanları doğrular: [`OndaInputBase`](OndaInputBase.md) ve [`OndaMentionBox`](OndaMentionBox.md) editörlerinin hataları öğelerin [`OndaFormItem.Error`](OndaFormItem.md)'una yazılır, ilk hatalıya (daralmış grupta ise grup açılarak) odaklanılır. Hepsi geçerliyse true. |

## İlgili türler

### OndaLabelPosition

Etiketin alanın soluna mı üstüne mi konacağı.

| Değer | Açıklama |
|---|---|
| `Left` | Etiket alanın solunda; aynı kolondaki etiketler eşit genişlikte. |
| `Top` | Etiket alanın üstünde. |

> Bu sayfada yalnız `OndaFormLayout` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPanel](OndaPanel.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
