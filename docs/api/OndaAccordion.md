# OndaAccordion

Açılır/kapanır bölümler: her bölüm bir kart; başlığa tıklayınca (Space/Enter) içerik yükseklik animasyonuyla açılır, ok döner. Uzun formları gruplamak içindir. [`SingleExpand`](OndaAccordion.md) ile aynı anda tek bölüm açık kalır; [`AllowReorder`](OndaAccordion.md) ile bölümler başlığından tutulup sürüklenerek yeniden sıralanır (tüm bölümler sürüklerken katlanır, bırakınca eski durumuna açılır). Sığmayan içerik dikey kaydırılır.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaAccordion](../kabuk-ve-gezinme.md#ondaaccordion)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AccessibleListName` | `string` | `"Açılır bölümler"` | Ekran okuyucudaki kontrol adı. |
| `AllowReorder` | `bool` | `true` | Bölümleri başlığından sürükleyerek (ya da Ctrl+Shift+↑/↓ ile) yeniden sıralamaya izin verir. |
| `CollapseActionText` | `string` | `"Kapat"` | Açık bölümün ekran okuyucudaki varsayılan eylemi. |
| `EmptyText` | `string` | `"Bölümler eklendiğinde burada gruplanmış …"` | Hiç bölüm yokken gösterilen açıklama. |
| `EmptyTitle` | `string` | `"Gösterilecek bölüm yok"` | Hiç bölüm yokken gösterilen başlık. |
| `ExpandActionText` | `string` | `"Aç"` | Kapalı bölümün ekran okuyucudaki varsayılan eylemi. |
| `FocusedIndex` | `int` | `-1` | Klavye odağındaki bölümün indeksi (başlık halkası). |
| `Sections` *(salt okunur)* | `OndaAccordionSectionCollection` |  | Akordeon bölümleri, yukarıdan aşağıya. |
| `SingleExpand` | `bool` | `false` | true: aynı anda yalnız bir bölüm açık kalır (biri açılınca diğerleri kapanır). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SectionExpandedChanged` | `OndaAccordionSectionEventArgs` | Bir bölüm açıldı ya da kapandı. |
| `SectionsReordered` | `OndaAccordionReorderedEventArgs` | Bölüm sırası değişti (sürükleme, klavye ya da [`MoveSection`](OndaAccordion.md)). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Collapse(int index)` | Bölümü kapatır. |
| `CollapseAll()` | Hepsini kapatır. |
| `Expand(int index)` | Bölümü açar. |
| `ExpandAll()` | Hepsini açar (SingleExpand açıksa yalnız ilkini). |
| `MoveSection(int oldIndex, int newIndex) → bool` | Bölümü `oldIndex`'ten `newIndex`'e taşır; SectionsReordered tetiklenir. |
| `Toggle(int index)` | Bölümü açıksa kapatır, kapalıysa açar. |

## İlgili türler

### OndaAccordionReorderedEventArgs

Bölüm sırası değişince: eski/yeni indeks ve taşınan bölüm.

| Özellik | Tür | Açıklama |
|---|---|---|
| `NewIndex` | int | — |
| `OldIndex` | int | — |
| `Section` | OndaAccordionSection | — |

### OndaAccordionSectionEventArgs

Bölüm olayı verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Section` | OndaAccordionSection | — |

> Bu sayfada yalnız `OndaAccordion` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
