# OndaDateRangePicker

Tarih aralığı kutusu: "01.11.2026 – 30.11.2026". Yazarak ("1.11-30.11", "1.11.2026-30.11.2026") ya da açılır pencereden seçilir: solda hazır aralıklar, sağda yan yana iki ay takvimi. Alt+↓ / F4 açar; takvimde oklar gün değiştirir, Enter başlangıç/bitiş seçer, seçim bittikten sonra Enter uygular.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaDropDownBase](OndaDropDownBase.md) → [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaDateRangePicker](../girisler.md#ondadaterangepicker)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ApplyText` | `string` | `"Uygula"` | Açılır penceredeki onay düğmesinin yazısı. |
| `CalendarLabel` | `string` | `"Tarih aralığı takvimi"` | Takvimin erişilebilirlik adı. |
| `End` | `DateTime?` | `null` | Bitiş günü (dahil, saat 00:00). Aralık yoksa null. |
| `EndLabel` | `string` | `"bitiş"` | Bitiş gününün erişilebilirlik eki. |
| `InvalidRangeText` | `string` | `"Geçerli bir tarih aralığı girin (gg.aa.y…"` | Geçersiz aralık yazılınca gösterilen hata metni. |
| `MaxDate` | `DateTime?` | `null` | Seçilebilecek en geç gün; null ise sınır yok. |
| `MinDate` | `DateTime?` | `null` | Seçilebilecek en erken gün; null ise sınır yok. |
| `Preset` *(salt okunur)* | `OndaDateRangePreset?` | `null` | Seçili hazır aralık; elle seçilmişse Custom, aralık yoksa null. |
| `PresetsLabel` | `string` | `"Hazır aralıklar"` | Hazır aralık listesinin erişilebilirlik adı. |
| `ShowPresets` | `bool` | `true` | Açılır pencerenin solunda hazır aralıklar listesi gösterilsin mi. |
| `Start` | `DateTime?` | `null` | Başlangıç günü (saat 00:00). Aralık yoksa null. |
| `StartLabel` | `string` | `"başlangıç"` | Başlangıç gününün erişilebilirlik eki. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `RangeChanged` | `EventArgs` | Aralık değişince (seçimle, yazıyla ya da kodla). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Compute(OndaDateRangePreset preset, DateTime today) → ValueTuple<DateTime, DateTime>` *(statik)* | Hazır aralığın bugüne (today) göre başlangıç ve bitişi. Hafta Pazartesi başlar; ay, çeyrek ve yıl bütün olarak alınır. |
| `Detect(DateTime start, DateTime end, DateTime today) → OndaDateRangePreset?` *(statik)* | Aralık bir hazır aralıkla aynıysa onu döner (Custom hariç), değilse null. |
| `ParseRange(string text) → ValueTuple<DateTime, DateTime>?` *(statik)* | Aralık yazısını çözer. Ayırıcı "–", " - " ya da "-" olabilir; her iki taraf [`OndaDatePicker.Parse`](OndaDatePicker.md) kurallarıyla okunur ("1.11-30.11" bu yıl). Tek tarih tek günlük aralık olur. Başlangıç bitişten büyükse yer değiştirir. Çözülemezse null. |
| `PresetText(OndaDateRangePreset preset) → string` *(statik)* | Hazır aralığın listede görünen adı. |
| `SetPreset(OndaDateRangePreset preset)` | Hazır aralığı bugüne göre uygular (Custom: bir şey yapmaz). |
| `SetRange(DateTime? start, DateTime? end)` | Başlangıç ve bitişi birlikte ayarlar. Ters verilirse yer değiştirir; biri boşsa tek günlük aralık olur; Min/Max'a kırpılır. |

## İlgili türler

### OndaDateRangePreset

Hazır tarih aralıkları (rapor ekranlarındaki "Bu ay", "Son 30 gün" gibi).

| Değer | Açıklama |
|---|---|
| `Today` | Bugün. |
| `Yesterday` | Dün. |
| `ThisWeek` | Bu hafta. |
| `LastWeek` | Geçen hafta. |
| `ThisMonth` | Bu ay. |
| `LastMonth` | Geçen ay. |
| `Last7Days` | Bugün dahil son 7 gün. |
| `Last30Days` | Bugün dahil son 30 gün. |
| `ThisQuarter` | Bu çeyrek (3 aylık dönem). |
| `ThisYear` | Bu yıl. |
| `LastYear` | Geçen yıl. |
| `Custom` | Elle seçilen aralık (listede son öğe). |

> Bu sayfada yalnız `OndaDateRangePicker` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaDropDownBase](OndaDropDownBase.md), [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
