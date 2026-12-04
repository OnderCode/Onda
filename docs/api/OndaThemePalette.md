# OndaThemePalette

Açık ya da koyu bir paletin 13 rengi (0xRRGGBB).

**Paket:** `Onda.Core`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Background` | `int` | `0` | Sayfa zemini. |
| `Border` | `int` | `0` | İnce kenarlık. |
| `BorderStrong` | `int` | `0` | Belirgin kenarlık. |
| `Danger` | `int` | `0` | Hata / tehlike. |
| `Info` | `int` | `0` | Bilgi. |
| `OnPrimary` | `int` | `0` | Vurgu renginin üstündeki yazı rengi. |
| `Primary` | `int` | `0` | Vurgu (birincil) rengi. |
| `Success` | `int` | `0` | Başarı. |
| `Surface` | `int` | `0` | Kart ve giriş yüzeyi. |
| `SurfaceAlt` | `int` | `0` | İkincil yüzey (başlık şeridi, salt okunur alan). |
| `Text` | `int` | `0` | Ana metin. |
| `TextMuted` | `int` | `0` | Soluk metin. |
| `Warning` | `int` | `0` | Uyarı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clone() → OndaThemePalette` | Kopyasını verir. |
| `ContrastIssues() → IReadOnlyList<OndaContrastIssue>` | Okunabilirlik denetimi: metin ve soluk metin zemin/yüzey üzerinde, vurgu üstü yazı vurgu üzerinde WCAG 4.5:1'in altındaysa uyarı listesine girer. |
| `DefaultDark() → OndaThemePalette` *(statik)* | Onda'nın varsayılan koyu paleti. |
| `DefaultLight() → OndaThemePalette` *(statik)* | Onda'nın varsayılan açık paleti. |
| `SameAs(OndaThemePalette other) → bool` | İki palet aynı renklere sahip mi. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
