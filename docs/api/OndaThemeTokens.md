# OndaThemeTokens

Tema belirteçleri: açık ve koyu palet, köşe yuvarlaklığı, yazı tipi ve yoğunluk. JSON dosyasına yazılıp okunabilir ([`ToJson`](OndaThemeTokens.md) / [`FromJson`](OndaThemeTokens.md)); WinForms'ta `OndaTheme.Apply(tokens)` ile uygulanır.

**Paket:** `Onda.Core`  
**Kılavuz:** [gelistirici-araclari › Tema dosyaları (OndaThemeTokens)](../gelistirici-araclari.md#tema-dosyaları-ondathemetokens)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Active` *(salt okunur)* | [OndaThemePalette](OndaThemePalette.md) |  | Etkin moddaki palet. |
| `Dark` | [OndaThemePalette](OndaThemePalette.md) |  | Koyu palet. |
| `Density` | `OndaDensity` | `Normal` | Satır / giriş yoğunluğu. |
| `FontFamily` | `string` | `"Segoe UI"` | Yazı tipi ailesi. |
| `FontSize` | `float` | `9.75` | Temel yazı boyutu, punto (6–24). |
| `IsDark` | `bool` | `false` | Etkin mod koyu mu. |
| `Light` | [OndaThemePalette](OndaThemePalette.md) |  | Açık palet. |
| `Name` | `string` | `"Onda"` | Temanın adı (dosyada görünür). |
| `Radius` | `int` | `8` | Köşe yuvarlaklığı, piksel (0–20). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clone() → OndaThemeTokens` | Kopyasını verir. |
| `Default() → OndaThemeTokens` *(statik)* | Onda'nın varsayılan teması. |
| `DensityScale(OndaDensity d) → float` *(statik)* | Yoğunluğun yükseklik çarpanı: sıkı 0.85, normal 1, ferah 1.15. |
| `FromJson(string json) → OndaThemeTokens` *(statik)* | JSON'u okur ve belirteçleri verir; asla özel durum fırlatmaz. Eksik ya da geçersiz değerler varsayılanda kalır, bilinmeyen anahtarlar yok sayılır. Hiç okunamıyorsa (sözdizimi bozuk) varsayılan tema döner. |
| `SameAs(OndaThemeTokens o) → bool` | İki tema aynı mı. |
| `ToJson() → string` | Girintili JSON; renkler "#RRGGBB". |
| `TryFromJson(string json, out OndaThemeTokens tokens) → bool` *(statik)* | [`FromJson`](OndaThemeTokens.md) gibi okur ama sözdizimi bozuksa (ya da kök bir nesne değilse) false döner. Yorum satırları, sondaki virgül ve tek tırnak kabul edilir. |

## İlgili türler

### OndaDensity

Bileşenlerin satır ve giriş yüksekliği yoğunluğu.

| Değer | Açıklama |
|---|---|
| `Compact` | Sıkı: daha çok satır sığar. |
| `Normal` | Varsayılan. |
| `Comfortable` | Ferah: dokunmatik ekranlar ve büyük monitörler için. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
