# OndaCalendarHeatmap

Yıllık yoğunluk takvimi (GitHub katkı grafiği tarzı): günlük satış, sipariş, devam ya da giriş sayısı gibi değerleri 5 seviyeli renk ölçeğiyle gösterir. Üstte ay etiketleri, altta özet ve lejant; üzerine gelince ipucu, tıklama, sürükleyerek aralık seçimi ve tam klavye desteği vardır. [`Mode`](OndaCalendarHeatmap.md) ile tek aylık büyük takvim görünümüne geçilir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaCalendarHeatmap](../geri-bildirim.md#ondacalendarheatmap)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Accent` | `Color` |  | Tek renkli ölçeğin vurgu rengi (boşsa tema vurgusu). Açıktan koyuya 4 ton üretilir. |
| `AllowRangeSelect` | `bool` | `false` | Sürükleyerek tarih aralığı seçmeye ([`RangeSelected`](OndaCalendarHeatmap.md)) izin ver. |
| `AutoFit` | `bool` | `true` | Hücre boyutu genişliğe sığacak şekilde 8–18 px arasında ayarlanır (yıl görünümü). |
| `CellGap` | `int` | `3` | Hücreler arası boşluk (mantıksal px; 1–8). |
| `CellSize` | `int` | `12` | Hücre boyutu (mantıksal px; 6–40). [`AutoFit`](OndaCalendarHeatmap.md) kapalıyken ya da ay görünümünde alt sınır olarak kullanılır. |
| `ColorScale` | `Color[]` |  | 5 renk: [0] boş hücre, [1]–[4] açıktan koyuya. Okunca geçerli ölçeği verir; null atamak varsayılana döner. |
| `EndDate` | `DateTime` |  | Yıl görünümünün son günü (dahil). Atanmazsa [`Today`](OndaCalendarHeatmap.md). |
| `Mode` | `OndaHeatmapMode` | `Year` | Görünüm: yıl ya da tek ay. |
| `SelectedDate` | `DateTime?` |  | Seçili (klavye imlecinin bulunduğu) gün; yoksa null. |
| `SelectedFrom` *(salt okunur)* | `DateTime?` |  | Seçili aralığın ilk günü (aralık yoksa null). |
| `SelectedTo` *(salt okunur)* | `DateTime?` |  | Seçili aralığın son günü (aralık yoksa null). |
| `ShowFooter` | `bool` | `true` | Altta özet ve lejant satırı. |
| `StartDate` | `DateTime` |  | Yıl görünümünün ilk günü. Atanmazsa bitişten 53 hafta (53 sütun) geriye, Pazartesiye hizalı. |
| `SummaryFormat` | `string` | `null` | Özet metin kalıbı ({0} toplam, {1} birim, {2} dönem). Null ise [`OndaStrings`](OndaStrings.md). |
| `Thresholds` | `double[]` |  | Seviye sınırları: 1.–3. seviyenin üst sınırı (3 değer, artan); bunun üstü 4. seviye. Null ise sıfır olmayan değerlerin dörtte bir dilimleri (quantile) kullanılır. |
| `Today` | `DateTime` |  | "Bugün" (testlerde sabitlemek için). Atanmazsa `Today`. |
| `TooltipFormat` | `string` | `null` | İpucu kalıbı ({0} değer, {1} birim, {2} tarih). Null ise [`OndaStrings`](OndaStrings.md). |
| `Total` *(salt okunur)* | `double` | `0` | Görüntülenen aralıktaki değerlerin toplamı (negatifler sayılmaz). |
| `ValueFormatter` | `Func<DateTime, double, string>` |  | İpucu metnini tamamen üreten işlev (tarih, değer → metin). Verilirse [`TooltipFormat`](OndaCalendarHeatmap.md) yok sayılır. |
| `ValueUnit` | `string` | `null` | Değerin birimi ("sipariş", "TL"). Null ise [`OndaStrings.HeatmapUnit`](OndaStrings.md); boş metin birimi gizler. |
| `Values` *(salt okunur)* | `IDictionary<DateTime, double>` |  | Günlük değerler (anahtarın yalnız tarih kısmı esastır). Eleman ekleyip çıkarmak görünümü günceller. |
| `ViewMonth` | `DateTime` |  | Ay görünümünde gösterilen ay (herhangi bir günü). Atanmazsa bu ay. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `DayClick` | `OndaHeatmapDayEventArgs` | Bir güne tıklanınca (ya da seçili günde Enter'a basılınca). |
| `RangeSelected` | `OndaHeatmapRangeEventArgs` | Sürükleyerek tarih aralığı seçilince ([`AllowRangeSelect`](OndaCalendarHeatmap.md)). |
| `SelectedDateChanged` | `EventArgs` | [`SelectedDate`](OndaCalendarHeatmap.md) değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Clear()` | Bütün değerleri siler. |
| `ClearSelection()` | Gün ve aralık seçimini kaldırır. |
| `GetLevel(DateTime date) → int` | Günün renk seviyesi (0 = boş, 1–4 = koyulaşan). |
| `GetValue(DateTime date) → double` | Günün değeri (veri yoksa 0). |
| `Replay()` | Giriş dalgasını yeniden oynatır. |
| `SetValues(IEnumerable<KeyValuePair<DateTime, double>> values)` | Bütün değerleri verilenlerle değiştirir. Aynı güne birden çok değer gelirse toplanır; hücreler soldan sağa dalgayla belirir. |

## İlgili türler

### OndaHeatmapMode

Takvim ısı haritasının görünümü.

| Değer | Açıklama |
|---|---|
| `Year` | Yıllık görünüm: sütun = hafta, satır = gün (GitHub katkı grafiği gibi). |
| `Month` | Tek ay: büyük hücreli, gün numaralı takvim. |

### OndaHeatmapDayEventArgs

Bir güne tıklanınca gelen veri.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Date` | DateTime | Tıklanan gün (saat kısmı yok). |
| `Value` | double | Günün değeri (veri yoksa 0). |

### OndaHeatmapRangeEventArgs

Sürükleyerek seçilen tarih aralığı.

| Özellik | Tür | Açıklama |
|---|---|---|
| `From` | DateTime | İlk gün. |
| `To` | DateTime | Son gün (dahil). |
| `Total` | double | Aralıktaki değerlerin toplamı. |

> Bu sayfada yalnız `OndaCalendarHeatmap` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
