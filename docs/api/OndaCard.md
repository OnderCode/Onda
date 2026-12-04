# OndaCard

Başlıklı, yuvarlak köşeli kart. İçine kontrol bırakılabilir (designer destekli). [`Hoverable`](OndaCard.md) açıksa üzerine gelince yükselir, gölgesi derinleşir, kenarlığı vurgu rengine kayar; [`Clickable`](OndaCard.md) ile tıklanabilir (imleç, basılı hali, klavye) bir kart olur.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `Panel`  
**Kılavuz:** [kabuk-ve-gezinme › OndaCard](../kabuk-ve-gezinme.md#ondacard)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Clickable` | `bool` | `false` | Kart tıklanabilir: el imleci, basılı hali, Tab ile odak ve Enter/Boşluk ile `Click`. |
| `ContentTop` *(salt okunur)* | `int` | `16` | İçerik alanının başladığı Y (başlık varsa başlığın altı). |
| `Hoverable` | `bool` | `false` | Üzerine gelince 2 px yükselir, gölge derinleşir, kenarlık vurgu rengine kayar. Gölge payı için çizim 4 px içeri çekilir. |
| `Icon` | `string` | `""` | Başlığın solundaki ikon glifi. |
| `Title` | `string` | `""` | Kartın başlığı; boşsa başlık şeridi çizilmez. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
