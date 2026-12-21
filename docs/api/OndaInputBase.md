# OndaInputBase

Tüm giriş kontrollerinin ortak gövdesi: başlık, kutu, ikon, temizle düğmesi, sağ ek (₺, gün…), açılır düğme yeri, ipucu/hata satırı ve doğrulama. OndaTextBox, OndaLookup, OndaComboBox ve OndaDatePicker bundan türer.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaInputBase: ortak davranışlar](../girisler.md#ondainputbase-ortak-davranışlar)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Compact` | `bool` | `false` | Başlık ve ipucu satırı olmadan ince görünüm (araç çubukları için). |
| `EnterMovesNext` | `bool` | `true` | Enter'a basınca odağı sonraki alana taşır (ERP alışkanlığı). |
| `ErrorText` *(salt okunur)* | `string` |  | Gösterilen hata metni; hata yoksa boş. |
| `HasError` *(salt okunur)* | `bool` |  | Alanda şu an bir hata gösteriliyor mu. |
| `HelpLine` | `OndaHelpLine` | `Auto` | Kutunun altındaki açıklama/hata satırı için yer ayrılsın mı. `OndaHelpLine.Auto` (varsayılan): [`HelperText`](OndaInputBase.md) doluysa ya da alan bir [`OndaFormLayout`](OndaFormLayout.md) içindeyse ayrılır; yoksa kontrol yalnız kutu kadardır ve hata kutunun sağında bir ikonla (üstüne gelince mesajı) gösterilir. |
| `HelperText` | `string` | `""` | Kutunun altındaki açıklama; hata yokken görünür. |
| `Icon` | `string` | `""` | Kutunun solundaki ikon glifi (örn. \uE721). |
| `Label` | `string` | `""` | Kutunun üstündeki başlık. |
| `MaxLength` | `int` | `32767` | Yazılabilecek en çok karakter sayısı. |
| `Placeholder` | `string` |  | Kutu boşken görünen silik ipucu yazısı. |
| `ReadOnly` | `bool` | `false` | Salt okunur: kullanıcı yazamaz, değer yine kopyalanabilir. |
| `Required` | `bool` | `false` | Zorunlu alan: boş bırakılırsa [`ValidateInput`](OndaInputBase.md) hata verir. |
| `ShowClearButton` | `bool` | `false` | Yazı varken sağda temizle (x) düğmesi gösterir. |
| `Suffix` | `string` | `""` | Kutunun sağındaki sabit yazı (örn. ₺, kg, gün). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValidateValue` | `OndaValidateEventArgs` | Özel doğrulama. Hata varsa e.Error'a mesaj yazın. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | Yazıyı ve gösterilen hatayı temizler. |
| `FocusInput()` | Odağı kutuya verir ve içindeki yazıyı seçer. |
| `SetError(string message)` | Hata mesajını elle göstermek için (örn. sunucudan gelen hata). |
| `Shake()` | Kutuyu kısa süre yatay sallar (hatalı gönderimde dikkat çekmek için). |
| `ValidateInput() → bool` | Alanı doğrular (zorunluluk, türe özgü kural, `ValidateValue` olayı); hata varsa gösterir. Geçerliyse true döner. |

## İlgili türler

### OndaHelpLine

Giriş alanının altındaki açıklama/hata satırı için yer ayırma biçimi.

| Değer | Açıklama |
|---|---|
| `Auto` | Açıklama (HelperText) varsa ya da alan bir OndaFormLayout içindeyse yer ayrılır; yoksa hata kutunun içinde ikonla gösterilir. |
| `Always` | Her zaman yer ayrılır (hata metni kutunun altında görünür). |
| `Never` | Hiç yer ayrılmaz; hata kutunun içinde ikonla gösterilir. |

### OndaValidateEventArgs

| Özellik | Tür | Açıklama |
|---|---|---|
| `Error` | string | Boş bırakılırsa geçerli sayılır. |
| `Value` | string | — |

> Bu sayfada yalnız `OndaInputBase` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
