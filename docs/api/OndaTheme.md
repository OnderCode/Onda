# OndaTheme

Onda tema motoru. `OndaTheme.Apply(OndaThemeMode.Dark, Color.Purple)` ile açık olan bütün ekranlar anında yeni temaya geçer.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [tema-ve-yerellestirme › OndaTheme](../tema-ve-yerellestirme.md#ondatheme)  
**Kılavuz:** [tema-ve-yerellestirme › Renk paleti (OndaTheme.Colors)](../tema-ve-yerellestirme.md#renk-paleti-ondathemecolors)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Accent` *(salt okunur)* *(statik)* | `Color` |  | Geçerli vurgu (ana) rengi. |
| `Animations` *(statik)* | `bool` |  | Geçiş animasyonları (toast, diyalog, kart, anahtar, onay kutusu, giriş odağı, iskelet) açık mı? Kapalıyken ya da Windows'ta animasyon efektleri kapalıyken (erişilebilirlik) her şey anında olur. |
| `Colors` *(salt okunur)* *(statik)* | [OndaPalette](OndaPalette.md) |  | Geçerli renk paleti; bileşenler renklerini buradan alır. |
| `Density` *(statik)* | `OndaDensity` |  | Satır / giriş yoğunluğu belirteci. Bileşenlerin varsayılan ölçüleri değişmez; [`DensityScale`](OndaTheme.md) ile kendi yerleşiminize uygulayabilirsiniz. |
| `DensityScale` *(salt okunur)* *(statik)* | `float` |  | [`Density`](OndaTheme.md) için yükseklik çarpanı (sıkı 0,85; normal 1; ferah 1,15). |
| `Font` *(salt okunur)* *(statik)* | `Font` |  | Varsayılan yazı tipi (9,75 pt). |
| `FontHeader` *(salt okunur)* *(statik)* | `Font` |  | Sayfa üst başlığı için iri kalın yazı tipi (18 pt). |
| `FontMono` *(salt okunur)* *(statik)* | `Font` |  | Sabit genişlikli (Consolas) yazı tipi; kod ve numaralar için. |
| `FontSemibold` *(salt okunur)* *(statik)* | `Font` |  | Varsayılan boyutta kalın yazı tipi. |
| `FontSemiboldLarge` *(salt okunur)* *(statik)* | `Font` |  | Büyük boyutta kalın yazı tipi. |
| `FontSemiboldSmall` *(salt okunur)* *(statik)* | `Font` |  | Küçük boyutta kalın yazı tipi. |
| `FontSmall` *(salt okunur)* *(statik)* | `Font` |  | Küçük yazı tipi (8,25 pt); ipucu ve ikincil metinler için. |
| `FontTitle` *(salt okunur)* *(statik)* | `Font` |  | Başlıklar için kalın yazı tipi (11,25 pt). |
| `FontValue` *(salt okunur)* *(statik)* | `Font` |  | Büyük sayısal değerler için iri kalın yazı tipi (istatistik kartları). |
| `IconFamily` *(salt okunur)* *(statik)* | `string` |  | Windows 11'de Segoe Fluent Icons, Windows 10'da Segoe MDL2 Assets. |
| `IconFont` *(salt okunur)* *(statik)* | `Font` |  | Simge yazı tipi (Segoe Fluent Icons), orta boy. |
| `IconFontLarge` *(salt okunur)* *(statik)* | `Font` |  | Simge yazı tipi, büyük boy. |
| `IconFontSmall` *(salt okunur)* *(statik)* | `Font` |  | Simge yazı tipi, küçük boy. |
| `Mode` *(salt okunur)* *(statik)* | `OndaThemeMode` |  | Geçerli tema kipi (açık/koyu); değiştirmek için [`Apply`](OndaTheme.md) ya da [`Toggle`](OndaTheme.md) kullanılır. |
| `Radius` *(statik)* | `int` |  | Köşe yuvarlaklığı (piksel). Değişince bütün ekranlar güncellenir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Changed` *(statik)* | `EventArgs` | Tema veya vurgu rengi değiştiğinde tetiklenir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Apply(OndaThemeTokens tokens)` | Tema belirteçlerini (iki palet, köşe yuvarlaklığı, yazı tipi, yoğunluk) uygular; açık ekranlar anında güncellenir. Sonraki [`Toggle`](OndaTheme.md) belirteçlerin öbür paletine geçer. |
| `Apply(OndaThemeMode mode, Color? accent = null)` | Temayı ve isteğe bağlı vurgu rengini uygular; vurgu verilirse özel belirteç paleti bırakılır. Açık ekranlar [`Changed`](OndaTheme.md) ile anında güncellenir. |
| `Export() → OndaThemeTokens` | Şu anki temanın belirteçleri (Apply ile geri uygulanabilir, JSON'a yazılabilir). |
| `LoadFile(string path) → bool` | JSON tema dosyasını okuyup uygular. Dosya okunamaz ya da geçerli bir tema değilse false döner ve tema değişmez. |
| `SaveFile(string path)` | Şu anki temayı JSON dosyasına yazar (UTF-8). |
| `Toggle()` | Açık ve koyu tema arasında geçiş yapar. |

## İlgili türler

### OndaDensity

Bileşenlerin satır ve giriş yüksekliği yoğunluğu.

| Değer | Açıklama |
|---|---|
| `Compact` | Sıkı: daha çok satır sığar. |
| `Normal` | Varsayılan. |
| `Comfortable` | Ferah: dokunmatik ekranlar ve büyük monitörler için. |

### OndaThemeMode

| Değer | Açıklama |
|---|---|
| `Light` | Açık tema. |
| `Dark` | Koyu tema. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
