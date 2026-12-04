# OndaEditForm<T>

Hazır kayıt düzenleme penceresi: alanlar nesne özelliklerine `Bind` ile bağlanır, değişiklik takip edilir, Kaydet'te doğrulanır ve değerler nesneye yazılır. Nesneye yalnız Kaydet'te yazılır; Vazgeç'te dokunulmaz. `OndaEditForm<Product>.Edit(this, p, "Ürün", f => { f.AddRow(f.Bind(new OndaTextBox { Label = "Ad", Required = true }, x => x.Name, (x, v) => x.Name = v ?? "")); });`

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaForm](OndaForm.md) → `Form`  
**Kılavuz:** [liste-ve-form › OndaEditForm](../liste-ve-form.md#ondaeditform)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AutoHeight` | `bool` | `true` | Satırlara göre yüksekliği içeriğe uydurur (varsayılan açık). |
| `DiscardButton` *(salt okunur)* | [OndaButton](OndaButton.md) |  | Alt çubuktaki Vazgeç düğmesi. |
| `EnableUndo` | `bool` | `true` | Formun kendi geri al / yinele yığını açık mı (varsayılan açık): alan değişiklikleri kaydedilir, Ctrl+Z / Ctrl+Y formun her yerinde çalışır. Kapatınca geçmiş silinir. |
| `IsDirty` *(salt okunur)* | `bool` |  | Alanlardan biri ilk değerinden farklıysa true. |
| `IsNew` *(salt okunur)* | `bool` |  | Yeni kayıt mı (başlık/metinler için; mantığı değiştirmez). |
| `Item` *(salt okunur)* | `T` |  | Düzenlenen nesne. Alanlar Kaydet'e kadar buna yazılmaz. |
| `SaveButton` *(salt okunur)* | [OndaButton](OndaButton.md) |  | Alt çubuktaki Kaydet düğmesi (metin/kısayol ayarı için). |
| `Title` | `string` |  | Pencere başlığı. Değişiklik varsa sonuna "•" eklenir. |
| `UndoStack` *(salt okunur)* | [OndaUndoStack](OndaUndoStack.md) |  | Formun geri al / yinele yığını (düğmeleri [`OndaUndo.BindButtons`](OndaUndo.md) ile bağlayabilirsiniz). |
| `UnsavedMessage` | `string` | `"Kaydedilmemiş değişiklikler var. Çıkılsı…"` | Kaydedilmemiş değişiklik uyarısının metni. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Saving` | `CancelEventArgs` | Kaydet işleminden önce (doğrulama geçtikten sonra) gelir; `Cancel` ile durdurulabilir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaEditForm(T item, bool isNew = false)` | — |
| `AddRow(params Control[] controls)` | Kontrolleri bir satıra eşit genişlikte yerleştirir; ilk çağrıda forma eklenir. |
| `Bind(OndaTextBox box, Func<T, string> get, Action<T, string> set) → OndaTextBox` | Yazı kutusunu metin özelliğine bağlar; değer [`OndaTextBox.CleanText`](OndaTextBox.md) olarak yazılır. |
| `Bind(OndaTextBox box, Func<T, decimal?> get, Action<T, decimal?> set) → OndaTextBox` | Sayısal yazı kutusunu (Money/Decimal/Integer) decimal? özelliğine bağlar; boş/geçersiz metin null olur. |
| `Bind(OndaDatePicker picker, Func<T, DateTime?> get, Action<T, DateTime?> set) → OndaDatePicker` | Tarih seçiciyi DateTime? özelliğine bağlar. |
| `Bind<TCheck>(TCheck box, Func<T, bool> get, Action<T, bool> set) → TCheck` | OndaCheckBox / OndaSwitch / OndaRadio'yu bool özelliğine bağlar. |
| `Bind<TLookup, TValue>(TLookup box, Func<T, TValue> get, Action<T, TValue> set) → TLookup` | OndaLookup / OndaComboBox'ı seçili nesneye bağlar (SelectedItem). |
| `Edit(IWin32Window owner, T item, string title, Action<OndaEditForm<T>> build, bool isNew = false) → bool` *(statik)* | Pencereyi kurup modal gösterir; Kaydet'e basıldıysa true. `build` içinde Bind/AddRow çağrılır. |
| `Reload()` | Bütün bağlı alanları nesnenin güncel değerlerinden yeniden yükler ve "değişti" durumunu sıfırlar. |

> Bu sayfada yalnız `OndaEditForm` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaForm](OndaForm.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
