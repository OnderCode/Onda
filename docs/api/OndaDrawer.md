# OndaDrawer

Kayan yan panel (detay çekmecesi): sahip formun kenarından kayarak açılır, arkası kararır, dışarı tıklama ya da Esc kapatır. Başlık, alt başlık, kaydırılabilir [`Content`](OndaDrawer.md) ve altta sabit düğme şeridi ([`AddButton`](OndaDrawer.md)) içerir. İç kenarından sürüklenerek boyutlanır. [`Pinned`](OndaDrawer.md) kipinde karartmasız, formun içeriğini daraltarak yanında durur (formdaki ana içerik `Dock = Fill` olmalı).

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaDrawer](../kabuk-ve-gezinme.md#ondadrawer)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `CloseOnEscape` | `bool` | `true` | Esc ile kapanır. |
| `CloseOnOutsideClick` | `bool` | `true` | Karartmaya (panelin dışına) tıklayınca kapanır. |
| `CloseText` | `string` | `"Kapat"` | Kapat düğmesinin adı. |
| `Content` *(salt okunur)* | [OndaPanel](OndaPanel.md) |  | İçerik alanı: kontrolleri buraya ekleyin; sığmazsa dikey kaydırılır. |
| `Height` | `int` | `360` | Alt çekmecede yükseklik (mantıksal piksel). |
| `IsOpen` *(salt okunur)* | `bool` | `false` | Açık mı (kapanış animasyonu bitene kadar true). |
| `MaxHeight` | `int` | `720` | En büyük yükseklik (alt çekmece). |
| `MaxWidth` | `int` | `960` | En büyük genişlik. |
| `MinHeight` | `int` | `160` | En küçük yükseklik (alt çekmece). |
| `MinWidth` | `int` | `320` | En küçük genişlik. |
| `PinText` | `string` | `"Sabitle"` | Sabitle düğmesinin adı. |
| `Pinned` | `bool` | `false` | true: karartmasız, formun içeriğini daraltarak yanında durur. |
| `Resizable` | `bool` | `true` | İç kenardan sürükleyerek (ya da Ctrl+ok) boyut değiştirme. |
| `ResizeText` | `string` | `"Boyutu ayarla"` | Boyutlandırma tutamacının erişilebilirlik adı. |
| `ShowCloseButton` | `bool` | `true` | Başlıktaki kapat düğmesi. |
| `ShowPinButton` | `bool` | `false` | Başlıkta sabitle/çöz düğmesi. |
| `Side` | `OndaDrawerSide` | `Right` | Açıldığı kenar. Açıkken değiştirilemez. |
| `Subtitle` | `string` | `""` | Başlığın altındaki ikincil satır. |
| `Title` | `string` | `""` | Başlık. |
| `UnpinText` | `string` | `"Sabitlemeyi kaldır"` | Sabitlemeyi kaldır düğmesinin adı. |
| `Width` | `int` | `480` | Sol/sağ çekmecede genişlik (mantıksal piksel). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Closed` | `EventArgs` | Panel kapanıp kaldırıldıktan sonra. |
| `Closing` | `CancelEventArgs` | Kapanmadan önce; `Cancel` ile engellenebilir (kaydedilmemiş değişiklik uyarısı). |
| `HeightChanged` | `EventArgs` | Alt çekmecede yükseklik değişince. |
| `PinnedChanged` | `EventArgs` | Sabitleme kipi değişince. |
| `Shown` | `EventArgs` | Panel görünür olunca. |
| `WidthChanged` | `EventArgs` | Genişlik kullanıcı (ya da kod) tarafından değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddButton(string text, OndaButtonKind kind = OndaButtonKind.Secondary, EventHandler onClick = null) → OndaButton` | Alt şeride düğme ekler (soldan sağa, şerit sağa yaslı). |
| `ClearButtons()` | Alt şeritteki bütün düğmeleri kaldırır. |
| `Close()` | Kapatır (önce [`Closing`](OndaDrawer.md); iptal edilirse açık kalır). |
| `Show(Form owner)` | Çekmeceyi `owner` formunun üzerinde kayarak açar. |

## İlgili türler

### OndaButtonKind

| Değer | Açıklama |
|---|---|
| `Primary` | Dolu ana renk; sayfanın asıl işlemi. |
| `Secondary` | Yüzey renginde, kenarlıklı yardımcı buton. |
| `Outline` | Saydam zemin, renkli kenarlık ve yazı. |
| `Ghost` | Kenarlıksız; yalnız üzerine gelince hafif zemin alır. |
| `Soft` | Rengin yumuşak, açık tonlu zemini. |
| `Danger` | Dolu kırmızı; silme gibi geri alınamaz işlemler. |
| `Success` | Dolu yeşil; onay ve başarı işlemleri. |
| `Warning` | Dolu turuncu; dikkat gerektiren işlemler. |

### OndaDrawerSide

Çekmecenin açıldığı kenar.

| Değer | Açıklama |
|---|---|
| `Right` | Sağ kenar (varsayılan). |
| `Left` | Sol kenar. |
| `Bottom` | Alt kenar; çekmecenin yüksekliği kullanılır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
