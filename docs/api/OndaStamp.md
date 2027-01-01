# OndaStamp

Kaşe: Ctrl+Shift+D ile kayda "ONAYLANDI" gibi bir kaşe basılır. Basanın adı ve tarihi üstünde kalır, kaydı açan herkes görür; tabloda seçilen kolonda küçüğü durur.

Kaydı tanıtmak yeter: o kaydı gösteren bütün formlar kaşeyi kendiliğinden gösterir. Tanım [`OndaTrail`](OndaTrail.md), [`OndaLink`](OndaLink.md) ve [`OndaSticky`](OndaSticky.md) ile ortaktır. Kaşe imza yerine geçmez. Her arayüz iş parçacığı ayrı ayarlanır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaStamp](../kabuk-ve-gezinme.md#ondastamp)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CanRemove` *(statik)* | `Func<OndaStampMark, bool>` |  | Kullanıcı bu kaşeyi kaldırabilir mi. Verilmezse yalnız basan kaldırabilir. |
| `IsEnabled` *(salt okunur)* *(statik)* | `bool` |  | Açık mı. |
| `Shortcut` *(statik)* | `Keys` |  | Kaşe menüsünü açan kısayol (varsayılan Ctrl+Shift+D). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Removed` *(statik)* | `OndaStampEventArgs` | Kullanıcı kaşeyi kaldırdı ya da bastığını geri aldı. |
| `Stamped` *(statik)* | `OndaStampEventArgs` | Kullanıcı kaşe bastı ya da kaldırdığını geri aldı; kaşe saklandı. Kaydın durumunu burada değiştirin. |
| `Stamping` *(statik)* | `OndaStampingEventArgs` | Kullanıcı kaşe basıyor, daha saklanmadı. Engellemek için `OndaStampingEventArgs.Cancel` çağırın. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Add(object record, string name) → OndaStampMark` | Koddan kaşe basar; izin sorulmaz, olaylar çalışmaz. Aynı kişinin aynı kaşesi varsa o döner. Saklanamazsa kullanıcıya söylenir ve null döner. |
| `Define(string name, OndaMessageKind kind = OndaMessageKind.Info, Func<object, bool> canUse = null)` | Basılabilecek bir kaşe tanımlar; menüde tanımlandığı sırayla çıkar. Aynı ad yeniden tanımlanırsa yerine geçer. |
| `Disable()` | Kaşeleri kapatır (örneğin oturum kapanınca). Saklananlara ve tanımlara dokunmaz. |
| `Enable(IOndaStampStore store, Func<string> user)` | Kaşeleri açar ve okur. Oturum açılan programlarda girişten sonra çağırın; firma değişince o firmanın yeriyle yeniden çağırın. |
| `Marks(object record) → IReadOnlyList<OndaStampMark>` | Kaydın kaşeleri, yenisi önde. |
| `Refresh()` | Kaşeleri yeniden okur. Pencere değişince kendiliğinden okunur; başkasının bastığını hemen görmek için çağırın. |
| `Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string> title = null)` | Kaşelenebilecek bir kayıt türünü tanıtır. [`OndaTrail`](OndaTrail.md), [`OndaLink`](OndaLink.md) ya da [`OndaSticky`](OndaSticky.md) ile tanıttıysanız gerekmez. |
| `Remove(OndaStampMark stamp) → bool` | Koddan kaşe kaldırır; izin sorulmaz, olaylar çalışmaz. Saklanan yerden kaldırılamazsa false. |
| `SetRecord(Control root, object record)` | Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır. [`OndaEditForm`](OndaEditForm.md) bunu kendisi yapar. [`OndaTrail.SetRecord`](OndaTrail.md) ile aynıdır. |
| `Show() → bool` | Bulunulan kaydın kaşe menüsünü açar (düğme ve menü için). Kayıt yoksa false. |
| `Show(Control control) → bool` | Verilen kontrolün içinde durduğu kaydın ya da tablodaki seçili satırın kaşe menüsünü kontrolün altında açar. |
| `ShowIn(OndaGrid grid, string field)` | Tabloda kaşelerin görüneceği kolon; yeni kaşe öndedir. Kaşe yazının üstüne gelmesin diye boş bir kolon ayırın. Boş ad kaldırır. |

## İlgili türler

### OndaMessageKind

| Değer | Açıklama |
|---|---|
| `Info` | Bilgi mesajı. |
| `Success` | Başarı mesajı. |
| `Warning` | Uyarı mesajı. |
| `Error` | Hata mesajı. |
| `Question` | Soru; onay istemek için. |

### OndaStampEventArgs

Basılan ya da kaldırılan kaşe.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Record` | object | Kaşenin kaydı. |
| `Stamp` | OndaStampMark | Kaşe: adı, basan, zamanı. |

### OndaStampingEventArgs

Kaşe basılmak üzere; `OndaStampingEventArgs.Cancel` ile engellenebilir.

| Özellik | Tür | Açıklama |
|---|---|---|
| `IsCancelled` | bool | Kaşe engellendi mi. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
