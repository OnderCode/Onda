# Onda Pro bileşenleri

Onda Pro, açık çekirdeğin (MIT) üstüne gelen vitrin bileşenlerinden oluşur: randevu takvimi, iş panosu, çapraz tablo, yönetici panosu, proje çizelgesi, grafik ve gösterge kartı, rapor tasarımcısı ile tabloya (OndaGrid) gruplama ve Excel dışa aktarma. Pro derlemesi açık sürümle aynı assembly adını (`Onda.WinForms`) taşır. Bu yüzden Pro DLL'ini açık sürümün yerine koymanız yeterlidir; kodunuz değişmez. Pro olmayan sürümde bu bileşenler yoktur.

Onda Pro hakkında bilgi için ondercode.com adresine bakın.

Bu sayfadaki örnekler `using Onda;` ile derlenir. Metinler varsayılan olarak Türkçedir ve `OndaStrings` üzerinden değiştirilir.

## İçindekiler

- [OndaScheduler](#ondascheduler) — randevu, vardiya ve rezervasyon takvimi
- [OndaKanban](#ondakanban) — iş panosu
- [OndaPivotGrid ve OndaPivot](#ondapivotgrid-ve-ondapivot) — çapraz tablo
- [OndaDashboard](#ondadashboard) — sürüklenebilir kutucuk panosu
- [OndaGantt](#ondagantt) — proje çizelgesi
- [OndaChart ve OndaStatCard](#ondachart-ve-ondastatcard) — grafik ve gösterge kartı
- [OndaReportDesigner](#ondareportdesigner) — fatura ve liste raporu tasarımcısı
- [OndaGrid: gruplama ve Excel](#ondagrid-gruplama-ve-excel)

---

## OndaScheduler

Randevu, vardiya ve oda rezervasyonu gibi zamanlı kayıtları gösterir. Gün, Hafta, Ay ve Kaynak (timeline) görünümleri vardır. Boş alanı sürükleyerek yeni kayıt başlatır, kartları sürükleyerek taşır ve alt kenarından süreyi değiştirir.

![OndaScheduler](images/sched-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var takvim = new OndaScheduler { Dock = DockStyle.Fill, View = OndaSchedulerView.Week, WorkWeek = true };

takvim.Resources.Add(new OndaResource("ayse", "Ayşe Demir", OndaScheduler.DefaultPalette[0]) { Subtitle = "Satış temsilcisi" });
takvim.Resources.Add(new OndaResource("mehmet", "Mehmet Kaya", OndaScheduler.DefaultPalette[1]) { Subtitle = "Saha teknisyeni" });

var pazartesi = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
takvim.Appointments.Add(new OndaAppointment(pazartesi.AddHours(10), pazartesi.AddHours(11), "Müşteri ziyareti", "ayse") { Subtitle = "Ege Yapı Malzemeleri" });
takvim.Appointments.Add(new OndaAppointment(pazartesi.AddDays(1).AddHours(14), pazartesi.AddDays(1).AddHours(16), "Kurulum", "mehmet") { Location = "Gebze depo" });

takvim.SlotSelected += (_, e) => Console.WriteLine($"Boş aralık: {e.Start:g} - {e.End:t}");
takvim.AppointmentChanging += (_, e) =>
{
    // Hafta sonuna taşımayı engelle
    if (e.NewStart.DayOfWeek == DayOfWeek.Sunday) e.Cancel = true;
};
Controls.Add(takvim);
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Appointments` | `ObservableCollection<OndaAppointment>` | boş | Randevular. Ekleme, çıkarma ve temizleme takvimi yeniler. |
| `Resources` | `ObservableCollection<OndaResource>` | boş | Kaynaklar (personel, oda). Kaynak görünümünde satır olurlar. |
| `View` | `OndaSchedulerView` | `Week` | `Day`, `Week`, `Month`, `Timeline`. |
| `Date` | `DateTime` | bugün | Görünen tarih. İçinde bulunduğu gün, hafta ya da ay gösterilir. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | Haftanın ilk günü. |
| `WorkWeek` | `bool` | `false` | Hafta görünümünde yalnız hafta içi günleri gösterir. |
| `DayStart` / `DayEnd` | `int` | `8` / `20` | Saat ızgarasının ilk ve son saati. |
| `WorkStart` / `WorkEnd` | `int` | `9` / `18` | Mesai saatleri. Dışı farklı zeminle gösterilir. |
| `SlotMinutes` | `int` | `30` | Seçim, taşıma ve süre değiştirmenin yapıştığı dilim (5–240 dk). |
| `HourHeight` | `int` | `60` | Gün ve Hafta görünümünde bir saatin yüksekliği. Ctrl+tekerlek ile değişir. |
| `ShowHeader` | `bool` | `true` | Yerleşik başlık çubuğu (Bugün, önceki/sonraki, görünüm seçici). |
| `ShowNowIndicator` | `bool` | `true` | Bugünde "şu an" çizgisini gösterir. |
| `TimelineScale` | `OndaTimelineScale` | `Hours` | Kaynak görünümünün yatay ölçeği: `Hours` (tek gün) ya da `Days`. |
| `TimelineDays` | `int` | `7` | `Days` ölçeğinde kaç gün gösterileceği (1–62). |
| `MonthMaxChips` | `int` | `3` | Ay görünümünde bir günde gösterilen en çok etkinlik. Fazlası "+N" bağlantısı olur. |
| `SelectedAppointment` | `OndaAppointment?` | `null` | Seçili randevu. |
| `VisibleRange` | `(DateTime Start, DateTime End)` | — | Görünür aralık (bitiş dahil değil). Salt okunur. |
| `Culture` | `CultureInfo` | `tr-TR` | Ay ve gün adları için kültür. |

Metinler (`TodayText`, `DayViewText`, `WeekViewText`, `MonthViewText`, `TimelineViewText`, `AllDayText`, `MoreFormat`, `EmptyTitle`, `EmptyHint`, `UnassignedText`, `ResourceHeaderText` vb.) `OndaStrings` değerlerinden gelir; tek tek de atanabilir.

Yöntemler: `GoToday()`, `Next()`, `Previous()`, `EnsureVisible(appointment)`, `ClearSlotSelection()`, `RefreshAppointments()`, `TryChangeAppointment(...)` ve `TryDeleteAppointment(appointment)`. İkisi de olayları işletir; iptal edilirse `false` döner. `OndaScheduler.DefaultPalette` açık ve koyu temada okunur sekiz kategori rengi verir.

**OndaAppointment**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Start`, `End` | `DateTime` | — | Başlangıç ve bitiş (bitiş dahil değil). Tüm gün etkinliğinde son günün ertesi gece yarısı. |
| `Title` | `string` | `""` | Başlık. |
| `Subtitle` | `string?` | `null` | İkinci satır (ör. müşteri adı). |
| `Location` | `string?` | `null` | Konum. Alt yazı yoksa onun yerine gösterilir. |
| `Color` | `Color?` | `null` | Renk. Boşsa kaynağın rengi, o da yoksa vurgu rengi kullanılır. |
| `ResourceId` | `object?` | `null` | `OndaResource.Id` ile eşleşir. |
| `AllDay` | `bool` | `false` | Tüm gün etkinliği. |
| `IsReadOnly` | `bool` | `false` | Kullanıcı taşıyamaz, uzatamaz, silemez. |
| `Tag` | `object?` | `null` | Kendi nesneniz. |

Randevu alanları değişince takvim kendini yeniler. Kurucu: `new OndaAppointment(start, end, title, resourceId)`.

**OndaResource**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Id` | `object?` | — | Kimlik. Randevunun `ResourceId` değeriyle eşleşir. |
| `Name` | `string` | `""` | Görünen ad. |
| `Subtitle` | `string?` | `null` | Adın altında küçük yazı (unvan, oda tipi). |
| `Color` | `Color` | boş | Kaynak rengi. Boşsa vurgu rengi kullanılır. |
| `Image` | `Image?` | `null` | Küçük avatar. Yoksa baş harfler gösterilir. |
| `Initials` | `string` | addan türetilir | Avatar baş harfleri. |
| `Visible` | `bool` | `true` | `false` ise kaynak ve randevuları her görünümde gizlenir (personel filtresi). |
| `Tag` | `object?` | `null` | Kendi nesneniz. |

Kurucu: `new OndaResource(id, name, color)`.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `SlotSelected` | Boş aralık sürüklenerek ya da çift tıklanarak seçildi. `Start`, `End`, `ResourceId`, `AllDay` taşır. |
| `AppointmentChanging` | Randevu taşınmadan ya da uzatılmadan önce. `Cancel` ile engellenir; `NewStart`, `NewEnd`, `NewResourceId` değiştirilebilir. `Kind` taşıma mı (`Move`) süre değişimi mi (`Resize`) olduğunu söyler. |
| `AppointmentChanged` | Randevu taşındı ya da süresi değişti. |
| `AppointmentActivated` | Çift tık ya da Enter. |
| `AppointmentDeleting` | Delete tuşu. `Cancel` verilmezse randevu koleksiyondan çıkarılır. |
| `SelectionChanged` | Seçili randevu değişti. |
| `ViewChanged` | Görünüm değişti. |
| `DateChanged` | Gösterilen tarih değişti. |

### Klavye

| Tuş | İşlev |
|---|---|
| Ok tuşları (randevu seçiliyken) | Randevuyu taşır: Gün/Hafta'da ↑↓ bir dilim, ←→ bir gün. Ay'da gün ve hafta. Kaynak görünümünde ↑↓ kaynak, ←→ zaman. |
| Shift + ↑↓ (Gün/Hafta) ya da Shift + ←→ (Kaynak) | Bitişi taşıyarak süreyi değiştirir. |
| ← / → (randevu seçili değilken) | Önceki / sonraki dönem. |
| Boşluk, Shift+Boşluk | Sonraki / önceki randevuyu seçer. |
| Enter | Seçili randevuyu açar (`AppointmentActivated`). Seçim yoksa seçili boş aralığı bildirir. |
| Delete | Seçili randevuyu siler. |
| Esc | Sürüklemeyi iptal eder; yoksa seçimi kaldırır. |
| T | Bugüne gider. |
| 1, 2, 3, 4 | Gün, Hafta, Ay, Kaynak görünümü. |
| PageUp / PageDown | Saat ızgarasını kaydırır. |

### İpuçları

- Çakışma ya da izin kuralını `AppointmentChanging` içinde uygulayın. Hem fare hem klavye hem `TryChangeAppointment` bu olaydan geçer. Yeni randevu eklerken (`SlotSelected` sonrası) aynı denetimi kendiniz yapın; çünkü `Appointments.Add` olay işletmez.
- Koleksiyon dışında (ör. `Tag` içindeki bir nesne üzerinden) randevu alanını değiştirdiyseniz yerleşim kendiliğinden yenilenir. Alanlar `OndaAppointment` özellikleri değilse `RefreshAppointments()` çağırın.
- Personel filtresi için kaynakların `Visible` özelliğini kapatın; randevuları silmeniz gerekmez.
- Otel planı gibi çok günlü kaynak görünümü için `View = Timeline`, `TimelineScale = Days` ve `TimelineDays = 14` kullanın.

---

## OndaKanban

Yatay dizilen kolonlarda kartları gösteren iş panosudur. Talep, görev ya da satış fırsatı gibi durumlu kayıtları kolonlar arasında sürükleyerek yönetirsiniz.

![OndaKanban](images/kanban-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var pano = new OndaKanban { Dock = DockStyle.Fill };
pano.Columns.Add(new OndaKanbanColumn("yeni", "Yeni", Color.FromArgb(120, 130, 148)));
pano.Columns.Add(new OndaKanbanColumn("onarim", "Onarımda", Color.FromArgb(140, 98, 198)) { WipLimit = 3 });
pano.Columns.Add(new OndaKanbanColumn("teslim", "Teslim edildi", Color.FromArgb(104, 120, 142)) { Collapsed = true });

pano.Cards.Add(new OndaKanbanCard("SRV-1021", "Dell OptiPlex 3080 açılmıyor", "yeni")
{
    Description = "Karaca Hukuk Bürosu · Güç ışığı yanıyor, görüntü yok",
    Assignee = "Murat Kaya",
    Priority = OndaKanbanPriority.Urgent,
    DueDate = DateTime.Today.AddDays(1),
    Tags = new[] { new OndaKanbanTag("Acil", Color.FromArgb(198, 80, 104)), new OndaKanbanTag("Kurumsal") },
});

pano.CardMoved += (_, e) => Console.WriteLine($"{e.Card.Id}: {e.FromColumnKey} -> {e.ToColumnKey}");
pano.CardMoveRejected += (_, e) => Console.WriteLine($"Reddedildi: {e.Reason}");
Controls.Add(pano);
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `Collection<OndaKanbanColumn>` | boş | Kolonlar (soldan sağa). |
| `Cards` | `Collection<OndaKanbanCard>` | boş | Bütün kartlar. Hangi kolonda olduğunu `ColumnKey` belirler. |
| `ColumnWidth` | `int` | `280` | Kolon genişliği (160–800). |
| `ColumnSpacing` | `int` | `12` | Kolonlar arası boşluk (0–64). |
| `EnforceWipLimit` | `bool` | `true` | Dolu WIP sınırına başka kolondan kart bırakılamaz. |
| `SearchText` | `string` | `""` | Arama. Türkçe harf duyarsızdır; kelimelerin hepsi kartın kimlik, başlık, açıklama, etiket ya da sorumlu metninde geçmelidir. |
| `SearchDimsInsteadOfHides` | `bool` | `false` | `true` ise eşleşmeyen kartlar gizlenmez, soluk gösterilir. |
| `Filter` | `Func<OndaKanbanCard, bool>?` | `null` | Ek süzgeç. `false` dönen kartlar arama gibi gizlenir. |
| `SelectedCard` | `OndaKanbanCard?` | `null` | Seçili kart. |
| `VisibleCardCount` | `int` | — | Süzgeçten geçen kart sayısı. Salt okunur. |

Kolon (`OndaKanbanColumn`): `Key`, `Title`, `Color`, `WipLimit` (0 = sınırsız), `Collapsed`, `AllowDrop` (varsayılan `true`; `false` ise başka kolondan kart bırakılamaz), `Tag`.

Kart (`OndaKanbanCard`): `Id`, `Title`, `Description` (en çok 2 satır), `Tags` (`OndaKanbanTag[]`; metinden örtük dönüşüm vardır), `Assignee` (baş harfleri avatarda görünür), `AssigneeName`, `AssigneeColor`, `DueDate`, `Priority` (`Low`, `Normal`, `High`, `Urgent`; `Normal`'de gösterge çizilmez), `ColumnKey`, `Order`, `Progress` (0–1, `null` ise çubuk yok), `CommentCount`, `AttachmentCount`, `Color` (sol şerit), `Tag`.

Yöntemler: `MoveCard(card, columnKey, index)` (taşındıysa `true`), `GetColumnCards(key)`, `GetVisibleCards(key)`, `FindColumn(key)`, `EnsureVisible(card)` ve `RefreshCards()`.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `AddCardRequested` | Kolon başlığındaki "+" düğmesine basıldı. Kartı siz eklersiniz. |
| `ColumnMenuRequested` | Kolonun "…" menüsü açılıyor. Öğe ekleyebilir ya da `Handled = true` ile kendi menünüzü gösterebilirsiniz. |
| `ColumnCollapsedChanged` | Kolon daraltıldı ya da genişletildi. |
| `CardMoving` | Kart taşınmadan önce. İş kuralı için `Cancel` verilebilir. Yerleşik kural ihlalleri buraya gelmez. |
| `CardMoved` | Kart taşındı ve sıralar yeniden numaralandı. |
| `CardMoveRejected` | Kilitli kolon ya da dolu WIP sınırı yüzünden taşıma reddedildi (`OndaKanbanRejectReason.ColumnLocked` / `WipLimit`). |
| `CardActivated` | Kart çift tıklandı ya da Enter'a basıldı. |
| `CardDeleting` | Delete'e basıldı. `Cancel` verilmezse kart panodan kaldırılır. |
| `SelectedCardChanged` | Seçili kart değişti. |

### Klavye

| Tuş | İşlev |
|---|---|
| Ok tuşları | Kartlar ve kolonlar arasında gezer. |
| Ctrl + ok tuşları | Seçili kartı taşır (← → kolon, ↑ ↓ sıra). |
| Home / End | Kolonun ilk / son kartı. |
| Enter | `CardActivated`. |
| Delete | Kartı siler (`CardDeleting` iptal edebilir). |
| Esc | Sürüklemeyi iptal eder. |

### İpuçları

- Yeni kartı en üste koymak için `Order = -1` verip `MoveCard(card, key, 0)` çağırın. Sıra `Order`, sonra eklenme sırasına göre belirlenir.
- "Teslim edildi kolonundan geri taşıma yok" gibi iş kurallarını `CardMoving` içinde `Cancel` ile uygulayın. WIP sınırı ve `AllowDrop` ise yerleşik kurallardır; bildirimleri `CardMoveRejected` verir.
- Kart özelliklerini (ör. etiketleri) kart üzerinden değiştirirseniz pano kendini yeniler. `Filter` koşulunuz dışarıdaki bir duruma bağlıysa değişince `RefreshCards()` çağırın.
- Pano, kolon başına kartları sanal çizer. Yüzlerce kart sorun çıkarmaz.

---

## OndaPivotGrid ve OndaPivot

Çok seviyeli satır ve kolon başlıkları, ara toplamlar, genel toplam, ısı haritası ve sürükle-bırak alan paneli olan çapraz tablodur. Hesabı `OndaPivot` motoru yapar; `OndaPivotGrid` yalnız çizer ve etkileşimi yönetir.

![OndaPivotGrid](images/pivot-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

class Satis
{
    public DateTime Tarih { get; set; }
    public string Bolge { get; set; } = "";
    public string Sehir { get; set; } = "";
    public string Kategori { get; set; } = "";
    public int Adet { get; set; }
    public decimal Tutar { get; set; }
}

var bolge = new OndaPivotField<Satis>("Bolge", "Bölge", s => s.Bolge);
var sehir = new OndaPivotField<Satis>("Sehir", "Şehir", s => s.Sehir);
var ceyrek = new OndaPivotField<Satis>("Ceyrek", "Tarih (Çeyrek)", s => s.Tarih) { Group = OndaPivotGroup.Quarter };
var adet = new OndaPivotField<Satis>("Adet", "Adet", s => s.Adet);
var tutar = new OndaPivotField<Satis>("Tutar", "Tutar", s => s.Tutar) { Unit = OndaPivotUnit.Money };

var pivot = new OndaPivotGrid { Dock = DockStyle.Fill, HeatMap = true, ShowFieldPanel = true };
pivot.SetSource(satislar, new OndaPivotField[] { bolge, sehir, ceyrek, adet, tutar });

pivot.Definition.Rows.Add(bolge);
pivot.Definition.Rows.Add(sehir);
pivot.Definition.Columns.Add(ceyrek);
pivot.Definition.Values.Add(new OndaPivotValue(tutar));
pivot.Definition.Values.Add(new OndaPivotValue(adet, OndaPivotAggregate.Average) { Caption = "Ortalama adet" });
pivot.Recompute();

pivot.CellActivated += (_, e) => MessageBox.Show($"{e.Text}: {e.SourceRows.Count} satır");
```

`Definition` değişince `Recompute()` çağırmanız gerekir. Hesaplama sonucu `pivot.Result` ile okunur. Motoru kontrol olmadan da kullanabilirsiniz: `OndaPivot.Compute(kaynak, tanim)`.

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Definition` | `OndaPivotDefinition` | boş | Hangi alanın nerede olduğu (aşağıya bakın). |
| `Fields` | `IList<OndaPivotField>` | boş | Kullanılabilir alanlar (alan panelindeki "Alanlar" listesi). |
| `HeatMap` | `bool` | `false` | Ara toplam ve toplam olmayan hücreleri değere göre renklendirir. |
| `ShowFieldPanel` | `bool` | `false` | Sağdaki alan panelini gösterir. Alanları paneldeki bölgelere sürükleyip tanımı değiştirirsiniz. |
| `Result` | `OndaPivotResult?` | `null` | Son hesaplanan sonuç. Ölçü tanımı yoksa `null`. |
| `CurrentLayout` | `OndaPivotLayout?` | `null` | Şu an çizilen düz görünüm. |
| `Texts` | `OndaPivotGridTexts` | Türkçe | Boş durum, panel başlıkları ve menü metinleri. |

Yöntemler: `SetSource<T>(kaynak, alanlar)`, `Recompute()`, `ExpandAll()` ve `CollapseAll()`.

**OndaPivotDefinition**

| Üye | Açıklama |
|---|---|
| `Rows` | Satır alanları. En çok 3 seviye (`MaxRowLevels`). |
| `Columns` | Kolon alanları. En çok 2 seviye (`MaxColumnLevels`). |
| `Values` | Ölçüler (`OndaPivotValue`). Hiç ölçü yoksa tablo boş kalır. |
| `Filters` | Süzgeçler (`OndaPivotFilter`: alan ve izin verilen anahtarlar). |
| `Collapsed` | Kapalı düğümlerin yol anahtarları. Yeniden hesapta korunur. |

**OndaPivotField**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Name` | `string` | — | Benzersiz ad. |
| `Caption` | `string` | `Name` | Ekranda görünen ad. |
| `Group` | `OndaPivotGroup` | `None` | `None`, `Year`, `Quarter`, `Month`, `Day`, `Range`. Tarih alanını yıl, çeyrek, ay ya da güne; sayı alanını sabit aralığa gruplar. |
| `RangeSize` | `decimal` | `1` | `Range` gruplamada aralık genişliği. |
| `KeyText` | `Func<object?, string?>?` | `null` | Anahtar metnini özelleştirir. `null` dönerse varsayılan biçim kullanılır. |
| `SortBy` | `OndaPivotSortBy` | `Key` | Düğümler anahtara (`Key`) ya da bir ölçünün toplamına (`Value`) göre sıralanır. |
| `SortDescending` | `bool` | `false` | Azalan sıra. |
| `SortMeasure` | `int` | `0` | Toplama göre sıralamada kullanılan ölçünün sırası. |
| `Unit` | `OndaPivotUnit` | `Number` | Bu alandan ölçü yapılınca varsayılan birim (`Money` ise ₺). |

**OndaPivotValue** (ölçü): `new OndaPivotValue(alan, toplama)`.

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Aggregate` | `OndaPivotAggregate` | `Sum` | `Sum`, `Count`, `Average`, `Min`, `Max`, `DistinctCount`. |
| `ShowAs` | `OndaPivotShowAs` | `Value` | `Value`, `PercentOfRow`, `PercentOfColumn`, `PercentOfGrand` (yüzde gösterimi). |
| `Caption` | `string?` | `null` | Başlık. Boşsa "Toplam Tutar" gibi üretilir. |
| `Unit` | `OndaPivotUnit` | alandan | Sayı ya da para. |
| `Decimals` | `int` | `-1` | Ondalık basamak. `-1` otomatik. |
| `Format` | `string?` | `null` | Özel .NET biçim dizesi. Verilirse birim ve basamak yok sayılır. |

### Olaylar

| Olay | Ne zaman |
|---|---|
| `CellActivated` | Hücreye çift tık ya da Enter (ayrıntıya inme). `Row`, `Column`, `Measure`, `Value`, `Text` ve o hücreye düşen kaynak satırları (`SourceRows`) taşır. |
| `DefinitionChanged` | Kullanıcı alan paneli, sıralama ya da aç/kapa ile tanımı değiştirdi. |

### Klavye

| Tuş | İşlev |
|---|---|
| Ok tuşları, PageUp, PageDown | Etkin hücreyi taşır. Shift ile seçimi genişletir. |
| Home / End | Satırın başı / sonu. Ctrl ile tablonun başı / sonu. |
| Enter | Ayrıntıya iner (`CellActivated`). |
| Ctrl + Boşluk | Alan panelini açar / kapatır. |
| Ctrl + C | Seçimi kopyalar. |
| Ctrl + A | Hepsini seçer. |
| Esc | Çoklu seçimi tek hücreye indirir. |

Fare: başlıktaki ok işareti düğümü açar ve kapatır; alan başlığına tıklamak sıralamayı döngüyle değiştirir: anahtara göre artan, anahtara göre azalan, toplama göre azalan, toplama göre artan, yeniden anahtara göre artan.

### İpuçları

- Aynı tarih alanından birden çok alan üretmek için farklı `Name` ve `Group` ile yeni `OndaPivotField` oluşturun (yıl, çeyrek, ay).
- Ayrıntıya inme penceresinde `e.SourceRows` ilk erişimde hesaplanır; satırları kendi türünüze `Cast<Satis>()` ile çevirin.
- Alan seçicileri (`Selector`) büyük kaynaklarda her hesapta çalışır. Ağır işlemleri seçicide yapmayın, kaynağa hazır değer koyun.
- Isı haritası ara toplam ve genel toplam hücrelerini boyamaz. Renkler tema ile birlikte değişir.

---

## OndaDashboard

Başlığından tutup sürüklenen, köşesinden boyutlandırılan kutucuklardan oluşan bir yönetici panosudur. Kutucuk içeriği herhangi bir denetim olabilir (grafik, gösterge kartı, tablo).

![OndaDashboard](images/tiles-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var pano = new OndaDashboard { Dock = DockStyle.Fill, Columns = 12, RowHeight = 72 };

pano.Tiles.Add(new OndaDashboardTile("satis", "Bugünkü satış")
{
    Col = 0, Row = 0, ColSpan = 4, RowSpan = 2, MinColSpan = 2, MinRowSpan = 2,
    Content = new OndaStatCard { Title = "Bugünkü satış", Prefix = "₺", Value = 184_250, Delta = 12.4 },
});
pano.Tiles.Add(new OndaDashboardTile("fatura", "Son faturalar")
{
    Col = 4, Row = 0, ColSpan = 8, RowSpan = 4, MinColSpan = 4, MinRowSpan = 3,
    Content = new OndaGrid { ShowFilterRow = false },
});

// Düzeni kaydet ve sonraki açılışta yükle
var dosya = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Uygulamam", "pano.txt");
if (File.Exists(dosya)) pano.LoadLayout(File.ReadAllText(dosya));
pano.LayoutChanged += (_, _) =>
{
    Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
    File.WriteAllText(dosya, pano.SaveLayout());
};
Controls.Add(pano);
```

`LoadLayout`, `LayoutChanged` olayını tetiklemez. Metin geçersizse `false` döner.

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `int` | `12` | Izgaranın kolon sayısı (1–24). |
| `RowHeight` | `int` | `72` | Bir ızgara satırının yüksekliği (mantıksal piksel). |
| `TileGap` | `int` | `12` | Kutucuklar arası boşluk. |
| `Locked` | `bool` | `false` | Kutucuklar taşınamaz, boyutlandırılamaz, kaldırılamaz. |
| `Responsive` | `bool` | `true` | Dar pencerede kolon sayısı azalır (12 → 6 → 1). Azalmış görünümde yerleşim düzenlenemez. |
| `MediumBreakpoint` | `int` | `880` | Bu genişliğin altında kolonlar yarıya iner. |
| `SmallBreakpoint` | `int` | `520` | Bu genişliğin altında tek kolona inilir. |
| `Tiles` | `OndaDashboardTileCollection` | boş | Kutucuklar. Kimliğe göre erişim: `pano.Tiles["satis"]`. |
| `HiddenTiles` | `IEnumerable<OndaDashboardTile>` | — | Kaldırılmış (gizli) kutucuklar. |
| `SelectedTile` | `OndaDashboardTile?` | `null` | Seçili kutucuk. |
| `FullscreenTile` | `OndaDashboardTile?` | — | Tam ekrandaki kutucuk. |
| `EffectiveColumns` | `int` | — | Şu an kullanılan kolon sayısı. |

**OndaDashboardTile**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Id` | `string` | boş (eklenirken üretilir) | Kalıcı kimlik. Kaydet/yükle bununla eşleşir. Panoya eklendikten sonra değişmez. |
| `Title`, `Icon` | `string` | `""` | Başlık ve ikon glifi. |
| `Col`, `Row` | `int` | `0` | Sol kolon ve üst satır (0 tabanlı). |
| `ColSpan`, `RowSpan` | `int` | `1` | Genişlik (kolon) ve yükseklik (satır). |
| `MinColSpan`, `MinRowSpan` | `int` | `1` | Boyutlandırmada inilebilecek en küçük değerler. |
| `Content` | `Control?` | `null` | Gövdede gösterilen denetim. Pano sahiplenir; atılırken yok edilir. |
| `Visible` | `bool` | `true` | `false` yapmak kutucuğu kaldırır; `true` geri getirir. |
| `AllowRemove` | `bool` | `true` | Menüdeki "Kaldır" açık mı. |
| `Tag` | `object?` | `null` | Kendi nesneniz. |

Yöntemler: `MoveTile`, `ResizeTile`, `ShowTile`, `HideTile`, `EnterFullscreen`, `ExitFullscreen`, `ShowMenu`, `CloseMenu`, `SaveLayout()` ve `LoadLayout(string?)`.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `LayoutChanged` | Kullanıcı (ya da `MoveTile`, `ResizeTile`, `ShowTile`, `HideTile`) yerleşimi değiştirdi. Sürükleme bitince bir kez. `LoadLayout` tetiklemez. |
| `TileRefreshRequested` | Kutucuk menüsünden "Yenile" seçildi. Kutucuğun kendi `RefreshRequested` olayı da çalışır. |
| `TileRemoved` | Kutucuk kaldırıldı (gizlendi). |
| `TileMenuOpening` | Kutucuk menüsü açılırken. `e.Menu` üzerine öğe ekleyebilir ya da `Cancel` verebilirsiniz. |
| `FullscreenChanged` | Tam ekrana girildi ya da çıkıldı. |
| `SelectedTileChanged` | Seçili kutucuk değişti. |

### Klavye

| Tuş | İşlev |
|---|---|
| Ok tuşları | En yakın kutucuğu seçer. |
| Ctrl + ok tuşları | Seçili kutucuğu taşır. |
| Ctrl + Shift + ok tuşları | Seçili kutucuğu boyutlandırır. |
| Home / End | İlk / son kutucuk. |
| Enter | Tam ekran aç / kapat. |
| Menü tuşu ya da Shift + F10 | Kutucuk menüsü. |
| Delete | Kutucuğu kaldırır. |
| Esc | Sürüklemeyi iptal eder ya da tam ekrandan çıkar. |

### İpuçları

- Kutucuk `Id` değerlerini sabit tutun. Kayıtlı düzen bu kimliklerle eşleşir; kayıtta olmayan kutucuk en alta eklenir, tanınmayan kimlikler yok sayılır.
- Kaldırılan kutucuğu geri getirmek için `HiddenTiles` listesinden bir menü kurup `ShowTile` çağırın.
- Kutucuk içeriğini saydam zeminli yapın; kart zeminini pano çizer.
- "Düzeni sıfırla" düğmesi için kutucukları ekledikten hemen sonra `SaveLayout()` değerini saklayın, düğmede `LoadLayout` ile geri yükleyin.

---

## OndaGantt

Solda görev ağacı, sağda gün, hafta ya da ay ölçekli zaman ekseni olan proje çizelgesidir. Çubukları sürükleyerek taşır, kenarından süreyi, alttaki tutamaçla ilerlemeyi değiştirirsiniz. Bağımlı görevler otomatik ileri itilir.

![OndaGantt](images/gantt-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var cizelge = new OndaGantt { Dock = DockStyle.Fill, TimeScale = OndaGanttScale.Week };

var baslangic = new DateTime(2026, 3, 2); // Pazartesi
var analiz = new OndaGanttTask("Hazırlık ve analiz", baslangic, 1);

var toplanti = OndaGanttTask.Milestone("Proje başlangıç toplantısı", baslangic);
var surec = new OndaGanttTask("Mevcut süreç analizi", baslangic.AddDays(1), 7) { Assignee = "Ayşe Demir", Progress = 1 };
var gereksinim = new OndaGanttTask("Gereksinim toplantıları", baslangic.AddDays(8), 9) { Assignee = "Mehmet Kaya", Progress = 0.4 };

analiz.AddChild(toplanti);
analiz.AddChild(surec);
analiz.AddChild(gereksinim);
surec.AddPredecessor(toplanti);
gereksinim.AddPredecessor(surec);

cizelge.Tasks.Add(analiz);

cizelge.TaskChanged += (_, e) =>
    Console.WriteLine($"{e.Task.Name}: {e.Change}, ileri itilen: {e.Affected.Count}");
Controls.Add(cizelge);
```

### Önemli özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Tasks` | `ObservableCollection<OndaGanttTask>` | boş | Kök görevler. Alt görevler `Children` ile gelir. |
| `TimeScale` | `OndaGanttScale` | `Day` | `Day`, `Week`, `Month`. Seçince gün genişliği o ölçeğin varsayılanına gelir. |
| `DayWidth` | `float` | `36` | Bir günün mantıksal piksel genişliği. Ctrl+tekerlekle değişir. |
| `AutoSchedule` | `bool` | `true` | Bir görev taşınır ya da uzarsa bağımlı görevleri ileri iter. |
| `AllowEdit` | `bool` | `true` | Çubuklar sürüklenip düzenlenebilir. |
| `ShowToolbar` | `bool` | `true` | Üstteki araç çubuğu (ölçek seçici, Bugün, yakınlaştırma, özet). |
| `ShowDependencies` | `bool` | `true` | Bağımlılık oklarını çizer. |
| `RowHeight` | `int` | `36` | Satır yüksekliği (28–64). |
| `ListWidth` | `int` | `440` | Sol görev listesinin genişliği (180–1200). Ayırıcıdan da sürüklenir. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | Haftanın ilk günü. |
| `WeekendDays` | `DayOfWeek[]` | Cumartesi, Pazar | Gölgelenen ve iş günü sayılmayan günler. |
| `SelectedTask` | `OndaGanttTask?` | `null` | Seçili görev. |

Yöntemler: `ExpandAll()`, `CollapseAll()`, `ScrollToTask(task)`, `ScrollToToday()` ve `RefreshTasks()`.

**OndaGanttTask**

| Üye | Açıklama |
|---|---|
| `new OndaGanttTask(ad, başlangıç, gün)` | Başlangıç gününden itibaren `gün` gün süren görev. Başlangıç ve bitiş günüyle de kurulabilir. |
| `OndaGanttTask.Milestone(ad, gün)` | Tek günlük kilometre taşı (elmas). |
| `Id`, `Name`, `Assignee`, `BarColor`, `Tag` | Kimlik, ad, sorumlu, çubuk rengi (boşsa ana göreve göre palet rengi), kendi nesneniz. |
| `Start`, `End`, `LastDay`, `Duration` | Tarihler. **`End` dahil değildir:** 1–5 Aralık görevi 4 gün sürer. |
| `Progress` | Tamamlanma, 0–1. |
| `IsMilestone`, `IsExpanded` | Kilometre taşı, ana görev altı açık mı. |
| `Parent`, `Children`, `Predecessors` | Üst görev, alt görevler, önce bitmesi gereken görevler. |
| `IsSummary`, `Depth` | Ana görev mi, ağaçtaki derinlik. |
| `AddChild`, `RemoveChild` | Alt görev ekler / çıkarır. Alt görevi olan görev ana göreve dönüşür. |
| `AddPredecessor`, `RemovePredecessor` | Bitiş → başlangıç bağımlılığı. Döngü ya da akrabalık varsa `false` döner. |
| `Shift(gün)` | Görevi (ana görevse yaprak alt görevlerini) kaydırır. |

**Ana görev:** alt görevi olan görevin `Start`, `End` ve `Progress` değerleri alt görevlerinden hesaplanır (ilerleme süreyle ağırlıklı ortalamadır). Bu özelliklere atama yok sayılır; taşımak için `Shift` kullanın.

### Olaylar

| Olay | Ne zaman |
|---|---|
| `TaskChanging` | Görev taşınmadan, uzatılmadan ya da ilerlemesi değişmeden önce. `Cancel` ile engellenir; `NewStart`, `NewEnd`, `NewProgress` değiştirilebilir. `Change` düzenleme türünü (`Moved`, `Resized`, `Progress`) verir. |
| `TaskChanged` | Görev taşındı, süresi ya da ilerlemesi değişti. `Affected`, bağımlılık yüzünden ileri itilen görevleri listeler. |
| `TaskActivated` | Çift tık ya da Enter. |
| `SelectionChanged` | Seçili görev değişti. |
| `TimeScaleChanged` | Ölçek değişti. |

### Klavye

| Tuş | İşlev |
|---|---|
| ↑ ↓, Home, End, PageUp, PageDown | Görev satırını seçer. |
| ← | Ana görevi kapatır; kapalıysa ya da alt görevse üst göreve geçer. |
| → | Ana görevi açar; açıksa ilk alt göreve geçer. |
| Ctrl + ← / → | Görevi bir gün geri / ileri taşır. |
| Ctrl + Shift + ← / → | Bitişi bir gün kaydırarak süreyi değiştirir. |
| Boşluk | Ana görevi açar / kapatır. |
| Enter | `TaskActivated`. |
| T | Bugüne gider. |
| + / − | Yakınlaştırır / uzaklaştırır. |
| Esc | Sürüklemeyi iptal eder. |

### İpuçları

- Çok görevli projelerde `TimeScale = Week` ile açın; 25–30 görev tek bakışta görünür.
- Bağımlılıkları kurarken `AddPredecessor` sonucunu denetleyin. Döngü oluşturan bağımlılık sessizce reddedilir (`false`).
- Toplu değişikliklerde (içe aktarma gibi) önce görevleri hazırlayıp sonra `Tasks` koleksiyonuna ekleyin. Her özellik değişimi çizelgeyi yeniler.
- Ana görevin tarihine doğrudan atama yapmayın; yok sayılır. Alt görevleri ya da `Shift` kullanın.

---

## OndaChart ve OndaStatCard

`OndaChart` çizgi, alan ve sütun grafiğidir; açılışta büyüme animasyonu oynar, fare üzerine gelince değer balonu çıkar. `OndaStatCard` sayarak artan değer, değişim yüzdesi ve mini grafik gösteren KPI kartıdır.

![OndaChart ve OndaStatCard](images/dash-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var kart = new OndaStatCard
{
    Title = "Bugünkü satış", Prefix = "₺", Value = 184_250, Delta = 12.4,
    Sparkline = new double[] { 12, 15, 13, 18, 17, 21, 19, 24, 23, 28 },
};

var iade = new OndaStatCard
{
    Title = "İade oranı", Prefix = "%", Value = 2.1m, Decimals = 1,
    Delta = -0.6, InverseDelta = true, IconColor = Color.FromArgb(245, 158, 11),
};

var grafik = new OndaChart { Title = "Aylık satış", Subtitle = "2025 ile 2026 karşılaştırması (₺)", ChartType = OndaChartType.Area };
grafik.Labels = new[] { "Oca", "Şub", "Mar", "Nis", "May", "Haz" };
grafik.Series.Add(new OndaSeries("2025", new double[] { 1.2e6, 1.4e6, 1.3e6, 1.8e6, 2.0e6, 2.2e6 }, Color.FromArgb(148, 163, 184)));
grafik.Series.Add(new OndaSeries("2026", new double[] { 1.5e6, 1.7e6, 1.9e6, 2.4e6, 2.6e6, 3.1e6 }));
```

### Önemli özellikler

**OndaChart**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ChartType` | `OndaChartType` | `Area` | `Line`, `Area`, `Bar`. |
| `Title`, `Subtitle` | `string` | `""` | Başlık ve alt başlık. |
| `Labels` | `string[]` | boş | X ekseni etiketleri. |
| `Series` | `List<OndaSeries>` | boş | Seriler: `new OndaSeries(ad, değerler, renk)`. Rengi boş bırakırsanız paletten seçilir. |
| `ShowLegend` | `bool` | `true` | Açıklama. |
| `ShowCard` | `bool` | `true` | Kart zemini ve kenarlığı. |
| `ValueFormat` | `Func<double, string>` | `OndaChart.Compact` | Eksen ve balon değer biçimi. Varsayılan "1,2 Mn" / "350 B" biçimindedir. |

Yöntem: `Replay()` büyüme animasyonunu baştan oynatır.

**OndaStatCard**

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Title` | `string` | `""` | Başlık. |
| `Icon`, `IconColor` | `string`, `Color` | `""`, vurgu rengi | İkon glifi ve rengi. |
| `Value` | `decimal` | `0` | Değer. Açılışta sayarak artar. |
| `Prefix`, `Suffix` | `string` | `""` | Değerin öncesi ve sonrası (ör. "₺", "%"). |
| `Decimals` | `int` | `0` | Ondalık basamak. |
| `Delta` | `double?` | `null` | Yüzde değişim (ör. `12.4`, `-3.1`). `null` ise gösterilmez. |
| `DeltaText` | `string` | `"geçen aya göre"` | Değişim rozetinin yanındaki açıklama. |
| `InverseDelta` | `bool` | `false` | Artış kötüyse (iade, hata) `true`; renkler ters döner. |
| `Sparkline` | `double[]?` | `null` | Mini eğilim grafiği değerleri. |

Yöntem: `Replay()` sayma animasyonunu baştan oynatır.

### İpuçları

- Büyük sayıları bire bölmek yerine `ValueFormat` ile biçimlendirin. Kategori sayıları için `v => v.ToString("N0")` yeterlidir.
- Para birimi gerekiyorsa `OndaStatCard` için `Prefix = "₺"`, grafik için `ValueFormat` kullanın.
- Her iki denetim de kart zeminini kendi çizer. Başka bir kartın içine koyacaksanız `OndaChart.ShowCard = false` yapın.
- Birden çok kart ve grafiği tek ekranda toplamak için [OndaDashboard](#ondadashboard) kutucuklarına yerleştirin.

---

## OndaReportDesigner
Fatura, irsaliye, teklif ve liste raporlarının tasarımcısı. Solda araçlar ve veri alanları, ortada milimetre cetvelli sayfa, sağda özellikler durur. Alanlar sayfaya sürüklenir, öğeler birbirine hizalanır, her işlem geri alınır. İsterseniz son kullanıcıya da açarsınız; kendi fatura şablonunu kendisi düzenler.

### Hızlı başlangıç
```csharp
using Onda;

// Tasarım: hazır fatura şablonundan başlayıp pencerede düzenletmek
var rapor = OndaReport.InvoiceTemplate();
if (OndaReportDesigner.ShowDialog(this, rapor, fatura.Kalemler, fatura))
    rapor.Save("fatura.ondarpt");          // JSON dosyası

// Basım: tasarımcı olmadan
OndaReport.Load("fatura.ondarpt").Preview(this, fatura.Kalemler, fatura);
```

İlk veri satırlardır (`IEnumerable` ya da `DataTable`), ikincisi başlık nesnesidir: satırda bulunmayan alanlar (fatura no, müşteri) orada aranır.

### Bantlar
Sayfa yukarıdan aşağıya şu sırayla basılır: rapor başı, sayfa başı, grup başı, satır, grup sonu, rapor sonu, sayfa sonu. Grup bantları `GroupField` doluysa çıkar.

### İfadeler
| İfade | Sonuç |
|---|---|
| `[Musteri]`, `[Fiyat:N2]` | Alanın değeri; iki noktadan sonrası biçimdir. |
| `{Sum:Tutar}`, `{Avg:…}`, `{Min:…}`, `{Max:…}`, `{Count}` | Bandın kapsamındaki toplam: grup sonunda grubun, rapor sonunda bütün raporun. |
| `{RunSum:Tutar}` | O satıra kadarki yürüyen toplam (devreden, nakli yekûn). |
| `{Words:Sum:Tutar}` | Tutarın Türkçe yazıyla karşılığı. |
| `{Row}`, `{Page}`, `{Pages}`, `{Date}`, `{Time}` | Satır ve sayfa numarası, basım tarihi ve saati. |

### Önemli üyeler
| Üye | Açıklama |
|---|---|
| `Report` | Düzenlenen rapor. |
| `DataSource`, `HeaderData` | Alan listesini dolduran ve önizlemede kullanılan örnek veri. |
| `IsDirty`, `Save()`, `SaveAs()`, `OpenFile()` | Dosya işlemleri; dosya uzantısı `.ondarpt`. |
| `SaveRequested` | Kaydı kendiniz yapmak için (ör. veritabanına); `e.Handled = true` verin. |
| `OndaReport.CreateDocument(veri, başlık)` | Yazdırılmaya hazır `OndaPrintDocument`. |
| `OndaReport.ToJson()`, `FromJson(metin)` | Raporu metin olarak saklamak için. |

### Klavye
| Tuş | İşlev |
|---|---|
| `Ctrl+S`, `Ctrl+Shift+S`, `Ctrl+O` | Kaydet, farklı kaydet, aç. |
| `Ctrl+P` | Önizleme. |
| `Ctrl+Z`, `Ctrl+Y` | Geri al, yinele. |
| `Ctrl+C`, `Ctrl+X`, `Ctrl+V`, `Ctrl+D`, `Ctrl+A` | Kopyala, kes, yapıştır, çoğalt, hepsini seç. |
| `Ctrl++`, `Ctrl+-`, `Ctrl+0` | Yakınlaştır, uzaklaştır, gerçek boyut. |

Sınırları: gruplama tek düzeydir; barkod, grafik ve alt rapor öğesi yoktur.

---

## OndaGrid: gruplama ve Excel

Pro derlemesi tabloya (OndaGrid) bir kolona göre gruplama ve görünen veriyi xlsx dosyasına aktarma ekler. Bu üyeler açık sürümde yoktur.

![OndaGrid gruplama](images/prod-acik.png)

### Hızlı başlangıç

```csharp
using Onda;

var tablo = new OndaGrid { Dock = DockStyle.Fill };
var kategori = new OndaGridColumn("Category", "Kategori", 120, OndaColumnKind.Badge) { ReadOnly = true };
tablo.Columns.Add(new OndaGridColumn("Name", "Ürün", 220));
tablo.Columns.Add(kategori);
tablo.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number) { ShowTotal = true });
tablo.Columns.Add(new OndaGridColumn("StockValue", "Stok değeri", 160, OndaColumnKind.Money) { ShowTotal = true });
tablo.DataSource = urunler;

tablo.GroupBy(kategori);                 // gruplamayı kaldırmak için GroupBy(null)
tablo.CollapseAll();
tablo.ExpandAll();

tablo.ExportExcel(@"C:\Raporlar\urunler.xlsx", "Ürünler");
// ya da kaydet penceresiyle:
string? yol = tablo.ExportExcelWithDialog("Urunler");
```

### Önemli özellikler

| Üye | Açıklama |
|---|---|
| `GroupBy(OndaGridColumn? kolon)` | Kolona göre gruplar (`null`: kaldırır). Gruplar kolon değerine göre sıralanır; boş değerler `OndaStrings.Current.EmptyGroup` metniyle ("(Boş)") toplanır. Grup başlığına tıklamak grubu daraltır ya da açar. |
| `GroupColumn` | Geçerli gruplama kolonu (`null` ise gruplama yok). |
| `ExpandAll()` / `CollapseAll()` | Bütün grupları açar / daraltır. |
| `ExportExcel(yol, sayfaAdı)` | Görünen satırları ve kolonları (süzgeç ve sıralama dahil) xlsx dosyasına yazar. Sayfa adı verilmezse `OndaStrings.Current.SheetName`. |
| `ExportExcelWithDialog(dosyaAdı)` | Kaydet penceresi açar, dosyayı yazar ve açar. Kaydedilen yolu döner; iptalde `null`. Varsayılan dosya adı `dosyaAdı_yyyyMMdd_HHmm.xlsx` olur. |

Grup başlık satırı grup adını, kayıt sayısını ve `ShowTotal = true` olan kolonların grup toplamlarını gösterir.

### İpuçları

- Grup toplamları için ilgili kolonlarda `ShowTotal = true` olmalıdır. Aynı ayar tablo altındaki genel toplamı da açar.
- Gruplama, tablonun o anki süzgeç ve sıralamasına göre çalışır. `ExportExcel` de aynı görünümü yazar; yani kullanıcı süzgeç uygulamışsa dışa aktarılan dosya süzülmüş veridir.
- `ExportExcelWithDialog` dosyayı varsayılan uygulamada açar. Sunucu ya da başsız ortamda `ExportExcel` kullanın.
- Gruplamayı kod tarafında kolon nesnesiyle yaparsınız; kolonu `Columns.Add` ederken değişkende tutun.

---

[← Kılavuz ana sayfası](README.md)
