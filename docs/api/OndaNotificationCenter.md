# OndaNotificationCenter

Bildirim merkezi: bildirim verisi ve olayları. Arayüzü [`OndaNotificationBell`](OndaNotificationBell.md) sağlar; bir ya da birden çok zil aynı merkeze bağlanabilir. `var center = new OndaNotificationCenter { ShowToastOnAdd = true }; bell.Center = center; center.Add(new OndaNotification("Yeni sipariş", "SS-2026-001187 onay bekliyor", OndaMessageKind.Info));`

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaNotificationBell ve OndaNotificationCenter](../kabuk-ve-gezinme.md#ondanotificationbell-ve-ondanotificationcenter)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` *(salt okunur)* | `OndaNotificationCollection` |  | Bildirimler (eklenme sırasıyla; panel zamana göre sıralar). |
| `MaxItems` | `int` | `100` | Listede tutulacak en çok bildirim sayısı (1..10.000). Aşılınca zamanı en eski olanlar atılır. |
| `Now` | `DateTime` |  | "Şimdi" kabul edilen an (gruplama ve göreli zaman için). Boşsa sistem saati; demo/test için sabitlenebilir. |
| `ShowToastOnAdd` | `bool` | `false` | true ise yeni eklenen bildirim ayrıca ekranın köşesinde [`OndaToast`](OndaToast.md) olarak da gösterilir. |
| `UnreadCount` *(salt okunur)* | `int` | `0` | Okunmamış bildirim sayısı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ActionClick` | `OndaNotificationEventArgs` | Kullanıcı bildirimin eylem düğmesine basınca (bildirim okundu olarak işaretlenmiştir). |
| `Added` | `OndaNotificationEventArgs` | Yeni bildirim eklenince (zil bu olayla sallanır). |
| `Changed` | `EventArgs` | Liste ya da bir bildirimin içeriği/okundu durumu değişince. |
| `ItemClick` | `OndaNotificationEventArgs` | Kullanıcı bir bildirime tıklayınca ya da Enter'a basınca (bildirim okundu olarak işaretlenmiştir). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Add(OndaNotification notification)` | Bildirim ekler. |
| `Clear()` | Bütün bildirimleri siler. |
| `MarkAllRead()` | Hepsini okundu yapar (tek bir [`Changed`](OndaNotificationCenter.md) olayı). |
| `MarkRead(OndaNotification notification, bool read = true)` | Bildirimi okundu (ya da okunmadı) yapar. |
| `Remove(OndaNotification notification) → bool` | Bildirimi listeden kaldırır; bulunamazsa false. |

## İlgili türler

### OndaNotificationEventArgs

Bildirim olaylarının verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Notification` | OndaNotification | İlgili bildirim. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
