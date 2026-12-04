# OndaSignaturePad

İmza alanı (teslim fişi, servis formu, sözleşme onayı): fare/kalem hareketi zaman damgalı noktalar olarak toplanır, çizgi orta nokta Bezier tekniğiyle yumuşatılır, kalınlık hıza göre değişir (hızlı → ince, yavaş → kalın). Çizim sırasında yalnız son parça çizilir; biten vuruşlar bir arka bitmapte önbelleklenir. PNG, SVG ve veritabanına yazılabilir kompakt metin ([`ToData`](OndaSignaturePad.md)) olarak dışa aktarılır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaSignaturePad](../girisler.md#ondasignaturepad)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CanUndo` *(salt okunur)* | `bool` | `false` | Geri alınabilecek bir şey var mı (son vuruş ya da son temizleme)? |
| `Caption` | `string` | `""` | Çizginin altındaki alt yazı. Örn: "Ad Soyad • 01.12.2026 14:20". |
| `ErrorText` *(salt okunur)* | `string` | `""` | Gösterilen hata metni (yoksa boş). |
| `ExportPenColor` | `Color` |  | Dışa aktarımda (PNG, SVG) kullanılan kalem rengi; varsayılan koyu lacivert, tema ne olursa olsun. |
| `HasError` *(salt okunur)* | `bool` | `false` | Hata var mı? |
| `Hint` | `string` | `""` | Boşken ortada görünen ipucu; boşsa [`OndaStrings.SignatureHint`](OndaStrings.md). |
| `IsEmpty` *(salt okunur)* | `bool` | `true` | Hiç vuruş yok mu? |
| `MaxPenWidth` | `float` | `3.4` | En kalın kalem kalınlığı (mantıksal piksel; yavaş çizgide). |
| `MinPenWidth` | `float` | `1.1` | En ince kalem kalınlığı (mantıksal piksel; hızlı çizgide). |
| `PenColor` | `Color` |  | Kalem rengi. Boşsa temanın metin rengi (koyu temada açık renk) kullanılır. |
| `ReadOnly` | `bool` | `false` | Salt okunur: çizilemez, düğmeler gizlenir (kayıtlı imzayı göstermek için). |
| `Required` | `bool` | `false` | Boş bırakılamaz: [`ValidateInput`](OndaSignaturePad.md) (ve [`OndaValidate.All`](OndaValidate.md)) boşsa hata gösterir. |
| `Strokes` *(salt okunur)* | `IReadOnlyList<OndaSignatureStroke>` |  | Vuruşlar (salt okunur). Koordinatlar mantıksal (96 DPI) birimdedir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SignatureChanged` | `EventArgs` | İmza içeriği değişince (vuruş bitti, geri alındı, temizlendi, veri yüklendi). |
| `StrokeCompleted` | `OndaStrokeEventArgs` | Bir vuruş tamamlanınca (fare bırakıldı). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | İmzayı siler. Hemen ardından [`Undo`](OndaSignaturePad.md) (ya da Ctrl+Z) silinen imzayı geri getirir. |
| `LoadData(string data)` | [`ToData`](OndaSignaturePad.md) çıktısını yükler (boş metin imzayı siler). Bozuk veride `FormatException` fırlatır. Koordinatlar mantıksal olduğundan imza her DPI'da ve her boyutta orantılı görünür. |
| `LoadStrokes(IEnumerable<OndaSignatureStroke> strokes, float width, float height)` | Vuruşları dışarıdan yükler (ör. bir imza tabletinden ya da başka bir sistemden gelen noktalar). Koordinatlar `width` × `height` mantıksal alana göredir; imza kontrol boyutuna orantılı sığdırılır. |
| `SavePng(string path, int width = 600, int height = 240)` | İmzayı saydam PNG olarak kaydeder (kırpılmış, kenar boşluklu, ortalanmış). |
| `SetError(string message)` | Hata metnini elle gösterir (boş: hatayı kaldırır). |
| `ToData() → string` | Veritabanında saklamak için kompakt metin ("OSG1." + base64; nokta farkları değişken uzunlukla). İmza boşsa boş metin. [`LoadData`](OndaSignaturePad.md) ile geri yüklenir. |
| `ToImage(int width, int height, bool transparent = true, bool trim = true) → Bitmap` | İmzayı bitmap olarak üretir. `trim` açıkken imza kırpılır, kenar boşluğuyla ortalanıp boyuta sığdırılır; kapalıyken bütün imza alanı sığdırılır. Kalem rengi [`ExportPenColor`](OndaSignaturePad.md)'dır; saydam değilse arka plan beyazdır. |
| `ToSvg() → string` | İmzayı SVG olarak üretir: her vuruş, hıza göre değişen kalınlığı koruyan dolu bir yol (`<path d="…">`), uçlar yuvarlak. Görünüm kutusu imzaya kırpılmıştır. |
| `Undo() → bool` | Son vuruşu geri alır; imza az önce temizlenmişse temizlenen imzayı geri getirir. Geri alınacak bir şey yoksa false döner. |
| `ValidateInput() → bool` | Zorunluysa ve boşsa hata gösterir. [`OndaValidate.All`](OndaValidate.md) bunu otomatik çağırır. |

## İlgili türler

### OndaStrokeEventArgs

Bir vuruş tamamlanınca gelen bilgi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Stroke` | OndaSignatureStroke | Tamamlanan vuruş. |

> Bu sayfada yalnız `OndaSignaturePad` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
