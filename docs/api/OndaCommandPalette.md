# OndaCommandPalette

Ctrl+K komut paleti: sahibin üstünde açılan, yazdıkça süzen, klavyeyle kullanılan arama penceresi. `palette.Attach(form);` ile kısayol bağlanır, `Show(owner)` ile elle açılır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaCommandPalette](../kabuk-ve-gezinme.md#ondacommandpalette)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Commands` *(salt okunur)* | `List<OndaCommand>` |  | Statik komutlar. |
| `EmptyText` | `string` | `"Sonuç yok"` | Sonuç çıkmazsa gösterilen metin. |
| `FooterText` | `string` | `"↑↓ gezin    Enter seç    Esc kapat"` | Alt çubuktaki ipucu. |
| `IsOpen` *(salt okunur)* | `bool` | `false` | Palet açık mı. |
| `MaxResults` | `int` | `50` | En fazla gösterilecek sonuç sayısı. |
| `Placeholder` | `string` | `"Komut, sayfa ya da kayıt arayın…"` | Arama kutusu boşken görünen ipucu. |
| `Provider` | `Func<string, IEnumerable<OndaCommand>>` |  | Yazdıkça kayıt aramak için: yazılan metne göre ek komutlar döner. |
| `Recent` *(salt okunur)* | `IReadOnlyList<OndaCommand>` |  | Son kullanılan komutlar (en yenisi başta, en çok 5). |
| `RecentGroupText` | `string` | `"Son kullanılanlar"` | Son kullanılanların grup başlığı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Executed` | `OndaCommandEventArgs` | Bir komut seçilip çalıştırılınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Attach(Form form, Keys hotkey = Keys.K, Control)` | Kısayolu forma bağlar (form etkinken yakalanır). Form tutamacı oluştuktan sonra çağırın. |
| `Close()` | Paleti kapatır. |
| `Detach()` | Kısayol bağlantısını kaldırır. |
| `Search(IEnumerable<OndaCommand> commands, string text, IEnumerable<OndaCommand> recent = null, int maxResults = 50, string recentGroup = null) → IReadOnlyList<OndaPaletteItem>` *(statik)* | Komutları süzer ve sıralar. Arama boşsa önce son kullanılanlar (en çok 5), sonra bütün komutlar gelir; doluysa tüm sözcükler Text/Group/Keywords içinde geçmeli, Text başında eşleşenler grubunun başına çıkar. Grup sırası komut listesindeki ilk görünüşe göredir. |
| `Show(IWin32Window owner)` | Paleti sahibin üstünde açar; zaten açıksa dokunmaz. |

## İlgili türler

### OndaCommandEventArgs

[`Executed`](OndaCommandPalette.md) olayının verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Command` | OndaCommand | — |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
