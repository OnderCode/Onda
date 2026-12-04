# OndaTabs

Sekmeli kap: üstte çizilen sekme şeridi (kayan Primary çizgi, rozet, kapatma düğmesi, taşınca kaydırma okları), altında seçili sayfa. Ctrl+Tab / Ctrl+Shift+Tab ile gezilir; şerit odaktayken ←/→.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaTabs](../kabuk-ve-gezinme.md#ondatabs)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowTabReorder` | `bool` | `true` | Sekmelerin yerini fareyle (ya da Ctrl+Shift+←/→ ile) değiştirmeye izin verir. |
| `PageArea` *(salt okunur)* | `Rectangle` |  | Sayfa alanı (şeridin altı). |
| `SelectedIndex` | `int` | `-1` | Seçili sekmenin sırası (-1: sekme yok); aralık dışı değerler sınırlanır. |
| `SelectedTab` | [OndaTabPage](OndaTabPage.md) |  | Seçili sekme sayfası; atanan sayfa koleksiyonda yoksa yok sayılır. |
| `TabPages` *(salt okunur)* | `OndaTabPageCollection` |  | Sekme sayfaları. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SelectedIndexChanged` | `EventArgs` | Seçili sekme değişince. |
| `TabClosed` | `OndaTabPageEventArgs` | Sekme kapatıldıktan sonra. |
| `TabClosing` | `OndaTabClosingEventArgs` | Sekme kapatılmadan önce (iptal edilebilir). |
| `TabsReordered` | `OndaTabsReorderedEventArgs` | Sekme sırası değişti (sürükleme, klavye ya da [`MoveTab`](OndaTabs.md)). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `CloseTab(OndaTabPage page) → bool` | Sekmeyi kapatma isteği: önce TabClosing, iptal edilmediyse kaldırır ve sayfayı yok eder. |
| `MoveTab(int oldIndex, int newIndex) → bool` | Sekmeyi `oldIndex`'ten `newIndex`'e taşır; TabsReordered tetiklenir. |
| `SelectNext(int dir)` | Sonraki (+1) / önceki (-1) sekmeye döngüyle geçer. |

## İlgili türler

### OndaTabClosingEventArgs

Sekme kapanırken: `Cancel` true yapılırsa kapanmaz.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Page` | OndaTabPage | — |

### OndaTabPageEventArgs

Sekme olayı verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Page` | OndaTabPage | — |

### OndaTabsReorderedEventArgs

Sekme sırası değişince: eski/yeni indeks ve taşınan sayfa.

| Özellik | Tür | Açıklama |
|---|---|---|
| `NewIndex` | int | — |
| `OldIndex` | int | — |
| `Page` | OndaTabPage | — |

> Bu sayfada yalnız `OndaTabs` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
