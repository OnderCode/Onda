# OndaShellEntry

Kabuktaki bir sayfanın kaydı: menü öğesi, kısayolu ve (ilk açılışta oluşturulan) sayfası.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Badge` | `string` |  | Menü öğesinin sağındaki sayaç ("12"); null ya da boşsa çizilmez. |
| `Group` *(salt okunur)* | `string` |  | Sayfanın menüdeki grubu; grup yoksa boş. |
| `Icon` *(salt okunur)* | `string` |  | Simge (Segoe Fluent Icons glifi). |
| `InMenu` | `bool` |  | Menüde görünsün mü? Listeden açılan ayrıntı sayfaları için false verin: sayfa `Navigate` ile açılır ve başlığında geri düğmesi çıkar. |
| `Key` *(salt okunur)* | `string` |  | Sayfanın anahtarı ([`OndaShell.Navigate`](OndaShell.md) ile açmak için). |
| `Page` *(salt okunur)* | `Control` |  | Sayfanın kendisi; hiç açılmadıysa null. |
| `Shortcut` *(salt okunur)* | `Keys` |  | Sayfayı açan kısayol tuşu. |
| `Text` | `string` |  | Menüde ve komut paletinde görünen ad. |
| `Visible` | `bool` |  | Sayfa kullanılabilir mi? false ise menüden, paletten ve kısayollardan kalkar, `Navigate` açmaz. Kullanıcının yetkisi olmayan sayfaları gizlemek içindir (asıl yetki denetimi iş katmanında kalmalıdır). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
