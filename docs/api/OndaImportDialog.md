# OndaImportDialog

CSV / Excel içe aktarma penceresi: dosya seç ya da sürükle, Excel'de sayfa seç, ilk 50 satırı önizle, her sütunu hedef özelliğe eşle (başlıklara göre otomatik önerilir), hatalı satırları kırmızı gör ve aktar. `var list = OndaImportDialog.Show<Product>(this); if (list != null) grid.DataSource = list.ToList();` Hatalı satırlar (sayı/tarih çevrilemedi, zorunlu alan boş, doğrulama kuralı tutmadı) aktarılmaz; sayıları pencerede görünür.

**Paket:** `Onda.WinForms`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Show<T>(IWin32Window owner) → IReadOnlyList<T>` | İçe aktarma penceresini gösterir. Kullanıcı vazgeçerse null, aktarırsa hatasız satırlardan üretilen kayıtlar döner. |
| `Show<T>(IWin32Window owner, Action<OndaImportMapper<T>> configure) → IReadOnlyList<T>` | İçe aktarma penceresini gösterir; `configure` ile eşleştiriciye zorunlu alan ve doğrulama kuralları eklenir: `m => m.Require("Name").Validate("Tckn", OndaRules.Tckn)`. |
| `Show<T>(IWin32Window owner, Action<OndaImportMapper<T>> configure, string initialFile) → IReadOnlyList<T>` | İçe aktarma penceresini gösterir ve `initialFile` verilmişse onu hazır açar (kullanıcı başka dosya seçebilir). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
