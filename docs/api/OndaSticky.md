# OndaSticky

Yapışkan not: Shift+F2 bulunulan alana not bırakır ("öğleden önce arama"). Notlu alanın köşesi kıvrılır; kaydı açan herkes notu o alanın yanında okur. Tabloda da aynı hücrenin köşesi kıvrıktır.

Kaydı tanıtmak yeter: o kaydı gösteren bütün formlar ve tablolar notları kendiliğinden gösterir. Tanım [`OndaTrail`](OndaTrail.md) ve [`OndaLink`](OndaLink.md) ile ortaktır. Notların nerede duracağına [`IOndaStickyStore`](IOndaStickyStore.md) karar verir. Her arayüz iş parçacığı ayrı ayarlanır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaSticky](../kabuk-ve-gezinme.md#ondasticky)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CanRemove` *(statik)* | `Func<OndaStickyNote, bool>` |  | Kullanıcı bu notu kaldırabilir mi. Verilmezse herkes her notu kaldırabilir; false dönen notta "Tamam" düğmesi çıkmaz. |
| `IsEnabled` *(salt okunur)* *(statik)* | `bool` |  | Açık mı. |
| `NextShortcut` *(statik)* | `Keys` |  | Penceredeki sonraki nota götüren kısayol (varsayılan Ctrl+Shift+F2). |
| `Shortcut` *(statik)* | `Keys` |  | Bulunulan alanın notunu açan, yoksa yeni not yazdıran kısayol (varsayılan Shift+F2). |
| `ShowOnFocus` *(statik)* | `bool` |  | Notlu alana girince not kendiliğinden açılsın mı (varsayılan açık). Yazmaya başlayınca kapanır. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Add(object record, string field, string text, DateTime? until = null) → OndaStickyNote` | Koddan not bırakır. Saklanamazsa kullanıcıya söylenir ve null döner. |
| `Disable()` | Notları kapatır (örneğin oturum kapanınca). Saklanan notlara dokunmaz. |
| `Edit() → bool` | İmlecin bulunduğu alanın notunu açar, not yoksa yenisini yazdırır (menü ve düğme için). Kaydın alanında değilse false. |
| `Edit(Control control) → bool` | Verilen alanın ya da tablonun seçili hücresinin notunu açar, not yoksa yenisini yazdırır. |
| `Enable(IOndaStickyStore store, Func<string> user)` | Notları açar ve okur. Oturum açılan programlarda girişten sonra çağırın; firma değişince o firmanın yeriyle yeniden çağırın. |
| `Next() → bool` | Penceredeki sonraki nota gider, kapalı sekmedeyse sekmeyi açar. Not yoksa false. |
| `Notes(object record) → IReadOnlyList<OndaStickyNote>` | Kaydın bugün görünen notları, yenisi önde. |
| `Refresh()` | Notları yeniden okur. Pencere değişince kendiliğinden okunur; başkasının yazdığını hemen görmek için çağırın. |
| `Register<T, TKey>(string name, Func<T, TKey> key)` | Not bırakılabilecek bir kayıt türünü tanıtır. [`OndaTrail`](OndaTrail.md) ya da [`OndaLink`](OndaLink.md) ile tanıttıysanız gerekmez. |
| `SetField(Control control, string name)` | Alanın notlardaki adını verir: tablodaki kolonun `Field`'ı ile aynı yazın ("Telefon"), not ikisinde de aynı yerde görünür. Verilmezse veri bağının ya da kontrolün adı kullanılır, o da tutmazsa başlığı aynı olan alan bulunur. |
| `SetRecord(Control root, object record)` | Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır. [`OndaEditForm`](OndaEditForm.md) bunu kendisi yapar. [`OndaTrail.SetRecord`](OndaTrail.md) ile aynıdır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
