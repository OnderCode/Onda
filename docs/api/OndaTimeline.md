# OndaTimeline

Etkinlik akışı: dikey çizgi üzerinde renkli düğümler, güne göre gruplama başlıkları ("Bugün", "Dün", "12 Kasım"), göreli zaman ("3 dk önce", "dün 14:20"), 3 satırdan uzun açıklamada "devamı" bağlantısı ve işlemi yapan kişi. Yalnız görünen satırlar çizilir (1.000+ kayıt akıcı); fare tekerleği/ok tuşlarıyla yumuşak kaydırılır. Yeni en güncel kayıt eklenince üstte kayarak belirir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaTimeline](../geri-bildirim.md#ondatimeline)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AccessibleListName` | `string` | `"Etkinlik akışı"` | Ekran okuyucudaki kontrol adı. |
| `AnimateNewItems` | `bool` | `true` | Yeni en güncel kayıt eklenince üstte kayarak belirsin mi? |
| `EmptyText` | `string` | `"Bu kayıtla ilgili işlemler gerçekleştikç…"` | Boş durum açıklaması. |
| `EmptyTitle` | `string` | `"Henüz etkinlik yok"` | Boş durum başlığı. |
| `Items` *(salt okunur)* | `OndaTimelineItemCollection` |  | Akıştaki etkinlik kayıtları. |
| `LessText` | `string` | `"Daha az göster"` | Açılmış açıklamanın altındaki bağlantı. |
| `MaxDescriptionLines` | `int` | `3` | Açıklamanın "devamı" bağlantısından önce gösterilen en çok satırı. |
| `MoreText` | `string` | `"Devamını göster"` | Uzun açıklamanın altındaki bağlantı (kapalıyken). |
| `NewestFirst` | `bool` | `true` | true: en güncel kayıt üstte (varsayılan). |
| `Now` | `DateTime` |  | "Şimdi" kabul edilen an (göreli zaman ve gün başlıkları için). Boşsa sistem saati; demo/test için sabitlenebilir. |
| `ShowUser` | `bool` | `true` | İşlemi yapan kişi satırı gösterilsin mi? |
| `TodayText` | `string` | `"Bugün"` | Bugünün grup başlığı. |
| `YesterdayText` | `string` | `"Dün"` | Dünün grup başlığı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ItemClick` | `OndaTimelineItemEventArgs` | Bir kayda tıklandı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `FormatDay(DateTime day, DateTime now, string today = null, string yesterday = null) → string` *(statik)* | Gün grup başlığı: "Bugün", "Dün", "12 Kasım" (yıl farklıysa "12 Kasım 2025"). today/yesterday verilmezse OndaStrings kullanılır. |
| `FormatFull(DateTime t) → string` *(statik)* | İpucu için tam zaman: "12 Kasım 2026 Perşembe, 14:20". |
| `FormatRelative(DateTime time, DateTime now) → string` *(statik)* | Göreli zaman: "şimdi", "3 dk önce", "2 sa önce", "bugün 14:20", "dün 14:20", "Salı 09:05", "12 Kasım 14:20". |
| `IsExpanded(OndaTimelineItem item) → bool` | Açıklaması açık mı? |
| `ScrollTo(OndaTimelineItem item)` | Kaydı görünür alana getirir (üstten biraz boşlukla). |
| `ScrollToTop()` | En üste kaydırır. |
| `ToggleExpanded(OndaTimelineItem item)` | Uzun açıklamayı açar/kapatır. |

## İlgili türler

### OndaTimelineItemEventArgs

Etkinlik olayı verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Item` | OndaTimelineItem | — |

> Bu sayfada yalnız `OndaTimeline` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
