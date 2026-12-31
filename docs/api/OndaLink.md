# OndaLink

Kayıt bağlantısı: Ctrl+Shift+L imlecin bulunduğu kaydın ve alanın bağlantısını panoya koyar. İş arkadaşı metni kopyalayıp kendi programına dönünce altta bir şerit çıkar; "Aç" ya da Ctrl+Shift+O aynı kaydı açar, doğru sekmeye geçer ve alanı parlatır.

Bağlantı yalnız gösterir: hiçbir değeri değiştirmez. İçinde kaydın türü, anahtarı ve alanın adı vardır; değer ve kayıt adı yoktur. Pano yalnız program öne gelince ve içeriği değişmişse okunur, bağlantı değilse hemen bırakılır. Her arayüz iş parçacığı ayrı ayarlanır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaLink](../kabuk-ve-gezinme.md#ondalink)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `IsEnabled` *(salt okunur)* *(statik)* | `bool` |  | Açık mı. |
| `OpenShortcut` *(statik)* | `Keys` |  | Panodaki bağlantıyı açan kısayol (varsayılan Ctrl+Shift+O). |
| `Scope` *(statik)* | `string` |  | Açık olan firma, şube ya da yıl: "Merkez 2026". Bağlantıya yazılır; karşı tarafta başkası açıksa kayıt açılmaz, nedeni söylenir. 1042 numaralı sipariş başka firmada başka bir siparişse mutlaka verin. |
| `Shortcut` *(statik)* | `Keys` |  | Bağlantıyı kopyalayan kısayol (varsayılan Ctrl+Shift+L). |
| `WatchClipboard` *(statik)* | `bool` |  | Program öne gelince panodaki bağlantı şeritte önerilsin mi (varsayılan açık). Kapalıyken pano yalnız [`OpenShortcut`](OndaLink.md) ile okunur. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Opening` *(statik)* | `OndaLinkOpeningEventArgs` | Bağlantı açılmadan önce: yetkiyi burada denetleyin. |
| `RevealRequested` *(statik)* | `OndaRevealEventArgs` | Alan, sizin gösterip gizlediğiniz bir bölümde: bölümü gösterin. [`OndaTrail.RevealRequested`](OndaTrail.md) ile aynı olaydır. Programın gizlediği alanın kendisi için gelmez. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Copy() → bool` | İmlecin bulunduğu kaydın ve alanın bağlantısını panoya koyar (menü için). Kayıt yoksa false. |
| `Copy(object record, string field = null) → bool` | Verilen kaydın bağlantısını panoya koyar. |
| `Create(object record, string field = null) → string` | Kaydın bağlantı metnini üretir (e-postaya ya da bildirime koymak için). Türü tanıtılmamışsa ya da kayıt anahtar almamışsa null. |
| `Disable()` | Kısayolları ve pano izlemeyi kapatır (örneğin oturum kapanınca). Kayıt tanımları kalır. |
| `Enable(string scheme)` | Kısayolları ve pano izlemeyi açar. Oturum açılan programlarda girişten sonra çağırın: bağlantı kayıt açar. |
| `Offer(string text) → bool` | Metindeki bağlantıyı açmadan şeritte önerir (program içi mesaj geldiğinde gibi). Bağlantı yoksa false. |
| `Open(string text) → bool` | Metindeki bağlantıyı açar. Bağlantı yoksa, tanınmadıysa ya da izin verilmediyse kullanıcıya söyler ve false döner. |
| `OpenClipboard() → bool` | Panodaki bağlantıyı açar (menü için). |
| `Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string> title = null, Action<TKey> open = null)` | Bir kayıt türünü tanıtır. Tanım [`OndaTrail`](OndaTrail.md) ile ortaktır: birine yapılan ötekinde de geçerlidir. |
| `SetRecord(Control root, object record)` | Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır. [`OndaEditForm`](OndaEditForm.md) bunu kendisi yapar. [`OndaTrail.SetRecord`](OndaTrail.md) ile aynıdır. |

## İlgili türler

### OndaLinkOpeningEventArgs

Bir bağlantı açılmak üzere ([`Opening`](OndaLink.md)).

| Özellik | Tür | Açıklama |
|---|---|---|
| `Cancel` | bool | true: kayıt açılmaz, kullanıcıya bulunamadığı ya da yetkisi olmadığı söylenir. |
| `Field` | string | Alanın başlığı; bağlantı yalnız kaydı gösteriyorsa boş. Dışarıdan gelir, yalnız göstermek için kullanın. |
| `Key` | object | Kaydın anahtarı (tanıtılan türde). |
| `RecordType` | Type | Kaydın türü. |
| `TypeName` | string | Türün [`Register``2`](OndaLink.md) ile verilen adı: "Sipariş". |

### OndaRevealEventArgs

[`OndaTrail.RevealRequested`](OndaTrail.md) ve [`OndaFind.RevealRequested`](OndaFind.md) olaylarının bilgisi: gidilecek alan kapalı bir sayfada.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Control` | Control | Görünür olması gereken kontrol. İçinde bulunduğu sayfayı ya da bölümü gösterin. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
