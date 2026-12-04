# OndaTreeNode

Ağaç düğümü. Hesap planı, klasör, menü gibi hiyerarşilerde kullanılır.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowDrag` | `bool` | `true` | true (varsayılan): düğüm sürüklenebilir (ağaçta [`OndaTreeView.AllowNodeDrag`](OndaTreeView.md) açıksa). |
| `AllowDrop` | `bool` | `true` | true (varsayılan): düğümün içine ve (ebeveyni olarak) çocuklarının arasına düğüm bırakılabilir. |
| `Badge` | `string` | `""` | Satırın sağında küçük rozet. Örn: bakiye, adet. |
| `CheckState` *(salt okunur)* | `OndaCheckState` | `Unchecked` | Üç durumlu görünüm: çocukların hepsi/hiçbiri/bir kısmı işaretli. |
| `Checked` | `bool` | `false` | İşaret. Ebeveyne atanınca bütün çocuklar da aynı değeri alır; çocuklar değişince ebeveyn güncellenir. |
| `Children` *(salt okunur)* | `OndaTreeNodeCollection` |  | Alt düğümler. |
| `Depth` *(salt okunur)* | `int` | `0` | Kökten bu düğüme kadar kaç düzey aşağıda. |
| `Expanded` | `bool` | `false` | Alt düğümler açık mı? (Arama sırasında eşleşenin ataları kendiliğinden açık görünür.) |
| `Icon` | `string` | `""` | Segoe Fluent Icons glifi (boş olabilir). |
| `Parent` *(salt okunur)* | [OndaTreeNode](OndaTreeNode.md) |  | Üst düğüm; kök düğümlerde null. |
| `Tag` | `object` |  | Düğmeye bağlanan kullanıcı verisi. |
| `Text` | `string` | `""` | Satırda görünen metin. |
| `Tree` *(salt okunur)* | [OndaTreeView](OndaTreeView.md) |  | Ağaç denetimi (kök düğüme bağlanmışsa). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTreeNode(string text, string icon = "", object tag = null)` | — |
| `Descendants() → IEnumerable<OndaTreeNode>` | Kendisi ve bütün alt düğümleri sırayla gezer. |

## İlgili türler

### OndaCheckState

Onay kutusunun üç durumu (ebeveynde çocukların bir kısmı işaretliyse ara durum).

| Değer | Açıklama |
|---|---|
| `Unchecked` | İşaretli değil. |
| `Checked` | İşaretli. |
| `Indeterminate` | Alt düğümlerin bir kısmı işaretli. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
