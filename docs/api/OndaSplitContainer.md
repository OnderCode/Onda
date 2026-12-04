# OndaSplitContainer

Ayraç ve daraltma düğmesi olan iki bölmeli kap (sol|sağ ya da üst/alt).

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaSplitContainer](../kabuk-ve-gezinme.md#ondasplitcontainer)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AutoSaveKey` | `string` | `null` | Doluysa konum ve daraltma durumu kaydedilip açılışta geri yüklenir. |
| `CollapseText` | `string` | `"Paneli daralt"` | Daraltma düğmesi adı. |
| `DefaultSplitterDistance` | `int?` | `null` | Başlangıç konumu ve çift tıklayınca dönülen konum (mantıksal piksel); boşsa ortaya döner. [`SplitterDistance`](OndaSplitContainer.md) ayrıca verilmediyse ayraç bu konumda açılır. |
| `ExpandText` | `string` | `"Paneli genişlet"` | Açma düğmesi adı. |
| `FixedPanel` | `OndaFixedPanel` | `None` | Boyut değişince hangi bölme sabit kalır. |
| `LayoutFilePath` *(statik)* | `string` |  | Kalıcılık dosyasının yolu (boşsa %LOCALAPPDATA%\Onda\layout.txt). |
| `Orientation` | `Orientation` | `Vertical` | Vertical: sol\|sağ, Horizontal: üst/alt. |
| `Panel1` *(salt okunur)* | [OndaPanel](OndaPanel.md) |  | Sol (ya da üst) bölme. |
| `Panel1Collapsed` | `bool` | `false` | Panel1 daraltıldı mı. |
| `Panel1MinSize` | `int` | `120` | Panel1'in en küçük boyutu (mantıksal piksel). |
| `Panel2` *(salt okunur)* | [OndaPanel](OndaPanel.md) |  | Sağ (ya da alt) bölme. |
| `Panel2Collapsed` | `bool` | `false` | Panel2 daraltıldı mı. |
| `Panel2MinSize` | `int` | `120` | Panel2'nin en küçük boyutu (mantıksal piksel). |
| `ShowCollapseButton` | `bool` | `true` | Ayracın ortasındaki daraltma okunu gösterir. |
| `SplitterDistance` | `int` | `200` | Ayracın konumu (mantıksal piksel; DPI'a göre ölçeklenir). |
| `SplitterText` | `string` | `"Ayraç"` | Ayracın ekran okuyucudaki adı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `CollapsedChanged` | `EventArgs` | Bir bölme daraltılınca ya da açılınca. |
| `SplitterMoved` | `EventArgs` | Ayraç sürüklenince, klavyeyle ya da kodla değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `ResetSplitter()` | Ayracı varsayılan konuma (yoksa ortaya) döndürür. |

## İlgili türler

### OndaFixedPanel

Pencere büyüyüp küçülünce hangi bölmenin boyutunun sabit kalacağı.

| Değer | Açıklama |
|---|---|
| `None` | Hiçbiri sabit değil; boyut iki bölmeye orantılı dağılır. |
| `Panel1` | Birinci bölme (sol/üst) sabit kalır. |
| `Panel2` | İkinci bölme (sağ/alt) sabit kalır. |

> Bu sayfada yalnız `OndaSplitContainer` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
