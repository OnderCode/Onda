# OndaImportConvert

İçe aktarma için değer çevirileri: Türkçe ("1.234,56") ve İngilizce ("1,234.56") sayı yazımı, tarih biçimleri, evet/hayır sözcükleri, sayı/tarih/GUID/enum hedefleri. Arayüzden bağımsızdır.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `IsEmpty(object value) → bool` | Boş hücre mi (null ya da boşluktan ibaret metin)? |
| `TryConvert(object value, Type target, CultureInfo culture, out object result) → bool` | Değeri hedef türe çevirir. Başarısızsa false. Boş değer için başarılı ve sonuç null (yok sayma kararı çağırana ait). Desteklenen hedefler: metin, sayısal türler, bool, DateTime(Offset), TimeSpan, Guid, enum ve bunların Nullable'ları. |
| `TryParseBool(object value, out bool result) → bool` | "evet/hayır/true/false/1/0/yes/no/doğru/yanlış" (büyük/küçük harf ve Türkçe karakter duyarsız) ve sayıları çevirir. |
| `TryParseDate(string text, CultureInfo culture, out DateTime result) → bool` | Yazılı tarihi çevirir: gün-ay-yıl (nokta, bölü, tire), ISO (yyyy-MM-dd[THH:mm:ss]) ve saatli biçimler. Gün önce biçimler önceliklidir; kültür ay-önce ise (ör. en-US) o kültürün düzeni öne alınır; olmazsa en-US denenir. |
| `TryParseDecimal(string text, CultureInfo culture, out decimal result) → bool` | Yazılı sayıyı çevirir. Türkçe "1.234,56" ve İngilizce "1,234.56" otomatik ayırt edilir; para birimi simgesi, boşluk, "(5)" ve "5-" negatif yazımları kabul edilir. Tek ayraçlı ve üç haneli belirsiz durumlarda ("1.234") `culture` ondalık ayracı belirler (varsayılan tr-TR: nokta binlik). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
