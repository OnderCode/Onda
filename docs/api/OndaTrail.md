# OndaTrail

Son değiştirilen alanlara tek tuşla döner: doğru pencere, doğru kayıt, doğru alan. Ctrl+Shift+Backspace son yere gider; Ctrl+Shift basılı tutulursa son yerler liste olarak açılır, her Backspace bir alta iner, bırakınca gider. Kullanıcının Onda alanlarında ve tablo hücrelerinde elle yaptığı değişiklikler izlenir; koddan yüklenen değerler ve parola alanları izlenmez.

Her arayüz iş parçacığının kendi geçmişi vardır. Geçmiş yalnız bellekte durur.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaTrail](../kabuk-ve-gezinme.md#ondatrail)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Capacity` *(statik)* | `int` |  | Hatırlanan en çok yer sayısı (varsayılan 20). |
| `IsEnabled` *(salt okunur)* *(statik)* | `bool` |  | İzleme açık mı. |
| `Places` *(salt okunur)* *(statik)* | `IReadOnlyList<OndaTrailPlace>` |  | Dönülebilecek yerler, en yeniden eskiye. |
| `Shortcut` *(statik)* | `Keys` |  | Geri dönme kısayolu (varsayılan Ctrl+Shift+Backspace). Ctrl, Alt ya da Shift içermeyen bir tuşta liste açılmaz, her basış bir adım geri gider. |
| `ShowValues` *(statik)* | `bool` |  | Listede eski ve yeni değer yazılsın mı (varsayılan açık). Ekranı başkalarının gördüğü yerlerde kapatın. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `RevealRequested` *(statik)* | `OndaRevealEventArgs` | Dönülecek alan kapalı bir sayfada kaldı: sayfayı gösterin. [`OndaShell`](OndaShell.md), [`OndaTabs`](OndaTabs.md) ve [`OndaAccordion`](OndaAccordion.md) kendiliğinden açılır; yalnız kendi sayfa geçişiniz varsa gerekir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | Hatırlanan yerleri siler (örneğin kullanıcı değişince). |
| `Disable()` | İzlemeyi ve kısayolu kapatır; geçmişi siler. Kayıt tanımları kalır. |
| `Enable()` | İzlemeyi ve kısayolu bu arayüz iş parçacığındaki bütün pencerelerde açar. Program açılırken bir kez çağırın. |
| `GoBack() → bool` | Son değiştirilen yere döner; imleç zaten oradaysa bir öncekine. Dönülecek yer yoksa false. |
| `Ignore(Control control)` | Bu kontroldeki ve içindekilerdeki değişiklikler hatırlanmaz. |
| `Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string> title = null, Action<TKey> open = null)` | Bir kayıt türünü tanıtır. Kayıt anahtarıyla saklanır: liste yenilense de aynı kayıt bulunur, penceresi kapandıysa `open` ile yeniden açılır. Tanım [`OndaLink`](OndaLink.md) ile ortaktır: birine yapılan ötekinde de geçerlidir. |
| `SetRecord(Control root, object record)` | Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır. [`OndaEditForm`](OndaEditForm.md) bunu kendisi yapar. Kaydı olmayan bir bölüme ad vermek için düz yazı da verilebilir ("Ayarlar"). |
| `ShowList()` | Son yerlerin listesini açar (menü ya da düğme için). Enter gider, Esc kapatır. |

## İlgili türler

### OndaRevealEventArgs

[`RevealRequested`](OndaTrail.md) ve [`OndaFind.RevealRequested`](OndaFind.md) olaylarının bilgisi: gidilecek alan kapalı bir sayfada.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Control` | Control | Görünür olması gereken kontrol. İçinde bulunduğu sayfayı ya da bölümü gösterin. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
