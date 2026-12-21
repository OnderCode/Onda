# OndaGridColumn

OndaGrid kolonu. Tasarımcıda grid'in "Columns" özelliğinden ya da akıllı etiketten düzenlenir.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [tablo › Önemli özellikler (OndaGridColumn)](../tablo.md#önemli-özellikler-ondagridcolumn)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Align` | `HorizontalAlignment?` | `null` | Hücre yazısının hizası; boşsa kolon türüne göre belirlenir (sayılar sağa, onay kutusu ortaya). |
| `BadgeColor` | `Func<object, Color>` |  | Badge kolonunda değere göre renk. |
| `Band` | `string` | `""` | Bant başlığı: yan yana duran ve aynı bandı taşıyan kolonların üstünde ortak bir başlık çizilir ("Adres" → İl, İlçe). Boşsa kolon bantsızdır. |
| `Caption` | `string` | `""` | Kolon başlığında görünen yazı. |
| `Field` | `string` | `""` | Bağlanan özellik/kolon adı. Boşsa satırın kendisi (string listeleri için). |
| `Fill` | `bool` | `false` | Kolon, grid genişledikçe artan alanı doldurur (birden çok Fill kolonu eşit paylaşır). Width bu durumda en küçük genişliktir. |
| `FilterText` | `string` | `""` | Filtre satırındaki metin. Sayısal kolonlarda >1000, <=50, =0 gibi ifadeler de çalışır. |
| `Filterable` | `bool` | `true` | Kolonun filtre satırında filtre yazılabilir. |
| `Format` | `string` | `null` | .NET biçim dizesi. Örn: "N2", "dd.MM.yyyy", "P0". |
| `Formatter` | `Func<object, string>` |  | Hücre metnini tamamen özelleştirmek için. |
| `Kind` | `OndaColumnKind` | `Text` | Kolonun veri türü; gösterimi ve hizayı belirler. |
| `MergeCells` | `bool` | `false` | Alt alta aynı metni taşıyan hücreleri tek hücre gibi gösterir. Soldaki birleşik kolonların sınırını aşmaz (iki ayrı ildeki "Merkez" ilçesi birleşmez). Sunucu kipinde ve ok/tutamak taşıyan ilk kolonda etkisizdir. |
| `MinWidth` | `int` | `48` | Kolonun sürüklenerek daraltılabileceği en küçük genişlik (piksel). |
| `ProgressColor` | `Func<double, Color>` |  | Progress kolonunda orana (0..1) göre renk. |
| `ProgressMax` | `double` | `100` | Progress kolonunda en büyük değer (varsayılan 100). |
| `ReadOnly` | `bool` | `false` | Grid düzenlenebilirken (AllowEdit) bu kolon kilitli kalsın. |
| `ShowTotal` | `bool` | `false` | Alt satırda toplamı göster (sayısal kolonlar). |
| `Sortable` | `bool` | `true` | Başlığa tıklayınca kolona göre sıralanabilir. |
| `Visible` | `bool` | `true` | Kolon görünür mü. |
| `Width` | `int` | `120` | Kolon genişliği (piksel). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaGridColumn(string field, string caption, int width = 120, OndaColumnKind kind = OndaColumnKind.Text)` | — |

## İlgili türler

### OndaColumnKind

OndaGrid kolonunun veri türü; gösterim ve hizayı belirler.

| Değer | Açıklama |
|---|---|
| `Text` | Düz metin. |
| `Number` | Sayı: sağa yaslı, binlik ayraçlı. |
| `Money` | Tutar: sağa yaslı, iki ondalık ve para birimi simgesi. |
| `Date` | Tarih (saat varsa saatiyle). |
| `Check` | Onay kutusu (bool); ortalı, tek tıkla değişir. |
| `Badge` | Renkli rozet olarak çizilen metin. |
| `Progress` | İlerleme çubuğu (değer 0 ile ProgressMax arasında). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
