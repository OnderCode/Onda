# OndaSettingsStore

Uygulama ayar deposu: `%LOCALAPPDATA%\<Uygulama>\onda-settings.json` dosyasında anahtar/değer saklar. Değerler metin, tam sayı, ondalıklı sayı, mantıksal ya da JSON nesnesi (`IDictionary`) olabilir. Yazma atomiktir (geçici dosya + değiştirme); bozuk dosya sessizce sıfırlanır (eski içerik `.bak` olarak saklanır ve Trace'e yazılır). Her yöntem iş parçacığı güvenlidir; yazma hataları yok sayılır (ayar kaybı uygulamayı düşürmez).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Default` *(statik)* | [OndaSettingsStore](OndaSettingsStore.md) |  | Varsayılan depo: atanmadıysa çalışan uygulamanın adından (giriş derlemesi) üretilir. `OndaPersist` başka depo verilmezse bunu kullanır. |
| `Path` *(salt okunur)* | `string` |  | Ayar dosyasının tam yolu. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Changed` | `string` | Herhangi bir ayar değişince (yazıldıktan sonra); anahtar adını verir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | Bütün ayarları siler (dosya da silinir). |
| `Contains(string key) → bool` | Anahtar kayıtlı mı? |
| `ForApp(string appName) → OndaSettingsStore` *(statik)* | Uygulama adına göre depoyu verir (aynı ada aynı örnek). |
| `ForFile(string path) → OndaSettingsStore` *(statik)* | Verilen dosya yoluna göre depoyu verir (aynı yola aynı örnek; testler için). |
| `GetBool(string key, bool fallback = false) → bool` | Mantıksal değer. |
| `GetDouble(string key, double fallback = 0) → double` | Ondalıklı sayı değeri. |
| `GetInt(string key, int fallback = 0) → int` | Tam sayı değeri; yoksa ya da sayı değilse `fallback`. |
| `GetJson(string key) → string` | Anahtarın değerini JSON metni olarak verir; yoksa null. |
| `GetObject(string key) → IDictionary<string, object>` | JSON nesnesi değeri (kopya döner); yoksa ya da nesne değilse null. |
| `GetString(string key, string fallback = null) → string` | Metin değeri; yoksa ya da başka türdeyse `fallback`. |
| `Reload()` | Bellekteki önbelleği atıp dosyayı yeniden okur (başka süreç değiştirdiyse). |
| `Remove(string key) → bool` | Anahtarı siler. Vardıysa true. |
| `SetBool(string key, bool value)` | Mantıksal değeri yazar. |
| `SetDouble(string key, double value)` | Ondalıklı sayı değerini yazar. |
| `SetInt(string key, int value)` | Tam sayı değerini yazar. |
| `SetJson(string key, string json) → bool` | Ham JSON metnini (nesne, dizi ya da değer) ayrıştırıp yazar. Geçersiz JSON'da false döner ve hiçbir şey değişmez. |
| `SetObject(string key, IDictionary<string, object> value)` | JSON nesnesini yazar. Değerler metin, sayı, bool, null, iç içe sözlük ya da liste olabilir; başka türler metne çevrilir. |
| `SetString(string key, string value)` | Metin değerini yazar (null: anahtarı siler). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
