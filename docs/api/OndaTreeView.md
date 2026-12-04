# OndaTreeView

Sanal çizimli ağaç: aç/kapa okları, onay kutuları (üç durumlu), Türkçe duyarsız arama ve vurgulama, ince kaydırma çubuğu, tam klavye desteği. Hesap planı, klasör, yetki ağacı için.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaTreeView](../kabuk-ve-gezinme.md#ondatreeview)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowNodeDrag` | `bool` | `false` | Düğümler fareyle (ve Ctrl+↑/↓/←/→ ile) sürüklenip yeniden düzenlenebilir. |
| `CheckBoxes` | `bool` | `false` | Her satırın başında onay kutusu gösterir. |
| `EmptyText` | `string` | `"Aramaya uyan kayıt yok"` | Aramada sonuç çıkmazsa gösterilen metin. |
| `FilterText` | `string` | `""` | Arama metni. Türkçe harf duyarsız; eşleşen düğümler ve ataları görünür, eşleşen kısım vurgulanır. |
| `Indent` | `int` | `20` | Her düzeyin sağa girinti miktarı (mantıksal px, en az 8). |
| `Nodes` *(salt okunur)* | `OndaTreeNodeCollection` |  | Kök düğümler. |
| `RowHeight` | `int` | `32` | Satır yüksekliği (mantıksal px, en az 20). |
| `SelectedNode` | [OndaTreeNode](OndaTreeNode.md) |  | Seçili düğüm; atanınca görünür alana kaydırılır ve [`SelectedNodeChanged`](OndaTreeView.md) tetiklenir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `NodeActivated` | `OndaTreeNodeEventArgs` | Çift tık ya da Enter. |
| `NodeChecked` | `OndaTreeNodeEventArgs` | Bir düğümün işareti değişti (ebeveyne atamada yalnız o ebeveyn için). |
| `NodeDragging` | `OndaTreeNodeDragEventArgs` | Sürükleme sırasında hedef/konum her değişince (iptal edilebilir: Cancel = oraya bırakılamaz). |
| `NodeDropped` | `OndaTreeNodeDropEventArgs` | Düğüm yeni yerine taşındıktan sonra. |
| `SelectedNodeChanged` | `EventArgs` | Seçili düğüm değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AllNodes() → IEnumerable<OndaTreeNode>` | Ağacın bütün düğümleri (derinlik öncelikli). |
| `BeginUpdate()` | Toplu değişiklik başlar; [`EndUpdate`](OndaTreeView.md) çağrılana kadar yeniden hesaplama ve çizim ertelenir. |
| `CheckedNodes() → IEnumerable<OndaTreeNode>` | İşaretli bütün düğümler (yaprak ve ebeveyn). |
| `CollapseAll()` | Bütün düğümleri kapatır; seçili düğüm gizlenirse seçim kök düğüme taşınır. |
| `EndUpdate()` | [`BeginUpdate`](OndaTreeView.md) ile başlayan toplu değişikliği bitirir ve görünümü yeniler. |
| `EnsureVisible(OndaTreeNode node)` | Atalarını açıp düğümü görünür alana kaydırır (arama süzgeci o düğümü gizliyorsa görünmez kalır). |
| `ExpandAll()` | Alt düğümü olan bütün düğümleri açar. |
| `Find(Func<OndaTreeNode, bool> predicate) → OndaTreeNode` | Koşulu sağlayan ilk düğüm; yoksa null. |

## İlgili türler

### OndaTreeNodeDragEventArgs

Düğüm sürüklenirken hedef/konum her değişince: `Cancel` true yapılırsa oraya bırakılamaz.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Node` | OndaTreeNode | — |
| `Position` | OndaTreeDropPosition | — |
| `Target` | OndaTreeNode | — |

### OndaTreeNodeDropEventArgs

Düğüm taşındıktan sonra: eski/yeni ebeveyn (null = kök) ve indeksler.

| Özellik | Tür | Açıklama |
|---|---|---|
| `NewIndex` | int | — |
| `NewParent` | OndaTreeNode | — |
| `Node` | OndaTreeNode | — |
| `OldIndex` | int | — |
| `OldParent` | OndaTreeNode | — |
| `Position` | OndaTreeDropPosition | — |
| `Target` | OndaTreeNode | — |

### OndaTreeNodeEventArgs

Düğme/olay bilgisi: ilgili ağaç düğümü.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Node` | OndaTreeNode | — |

> Bu sayfada yalnız `OndaTreeView` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
