# OndaPeekCard<T>

`T` türündeki kayıtların kartı: başlık, alt başlık, durum etiketi ve satırlar. Yöntemler art arda yazılabilir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaPeekCard](OndaPeekCard.md)

## Metotlar

| Metot | Açıklama |
|---|---|
| `Badge(Func<T, string> text, OndaFormatTone tone) → OndaPeekCard<T>` | Başlığın yanındaki renkli durum etiketi. Metin boş dönerse etiket çizilmez. |
| `Badge(Func<T, string> text, Func<T, OndaFormatTone> tone) → OndaPeekCard<T>` | Rengi de kayda göre değişen durum etiketi. |
| `Line(string label, Func<T, object> value, string format = null) → OndaPeekCard<T>` | Bir satır ekler. |
| `LineAsync<TValue>(string label, Func<T, CancellationToken, Task<TValue>> value, string format = null) → OndaPeekCard<T>` | Değeri sonradan gelen satır (veritabanı ya da servis). Gelene kadar yerinde iskelet durur. Kart başka kayda geçince ya da kapanınca istek iptal edilir; geç gelen sonuç başka kaydın kartına yazılmaz. |
| `Subtitle(Func<T, string> text) → OndaPeekCard<T>` | Başlığın altındaki küçük yazı (kayıt numarası gibi). Boş dönerse yer kaplamaz. |

## İlgili türler

### OndaFormatTone

Koşullu biçim tonu: renk temadan alınır, açık ve koyu temada okunur kalır.

| Değer | Açıklama |
|---|---|
| `None` | Ton yok (yalnız açık renkler/kalınlık). |
| `Primary` | Tema ana rengi. |
| `Success` | Başarı (yeşil). |
| `Warning` | Uyarı (sarı/turuncu). |
| `Danger` | Tehlike (kırmızı). |
| `Info` | Bilgi (mavi). |
| `Muted` | Soluk yazı, zemin yok (pasif kayıtlar için). |

> Bu sayfada yalnız `OndaPeekCard` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaPeekCard](OndaPeekCard.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
