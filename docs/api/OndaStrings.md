# OndaStrings

Onda bileşenlerinin ekranda gösterdiği bütün metinler. Varsayılan, ilk erişimde işletim sisteminin arayüz diline (`CultureInfo.CurrentUICulture`) göre seçilir: "tr" ise Türkçe, değilse İngilizce. Uygulama başında tek satırla değiştirilebilir: `OndaStrings.Current = OndaStrings.English(); // hazır İngilizce OndaStrings.Current = OndaStrings.Turkish().With(s => s.Save = "Kaydet ve kapat"); // tek metni değiştir` WinForms ve Blazor bileşenleri aynı metinleri kullanır.

**Paket:** `Onda.Core`  
**Kılavuz:** [tema-ve-yerellestirme › OndaStrings](../tema-ve-yerellestirme.md#ondastrings)

## Özellikler

| Metin | Türkçe varsayılan |
|---|---|
| `A11yMenu` | Başlığı olmayan menünün erişilebilirlik adı. "Menü" |
| `A11yTable` | Adı verilmemiş tablonun erişilebilirlik adı. "Tablo" |
| `A11yTabs` | Sekme kontrolünün erişilebilirlik adı. "Sekmeler" |
| `A11yToolbar` | Araç çubuğunun erişilebilirlik adı. "Araç çubuğu" |
| `A11yTree` | Ağaç görünümünün erişilebilirlik adı. "Ağaç" |
| `AccordionCollapse` | "Kapat" |
| `AccordionEmptyText` | "Bölümler eklendiğinde burada gruplanmış olarak listelenir." |
| `AccordionEmptyTitle` | "Gösterilecek bölüm yok" |
| `AccordionExpand` | "Aç" |
| `AccordionListName` | "Açılır bölümler" |
| `ActionClick` | Erişilebilirlik varsayılan eylem adı: tıklama. "Tıkla" |
| `ActionCollapse` | Erişilebilirlik varsayılan eylem adı: daraltma. "Daralt" |
| `ActionExpand` | Erişilebilirlik varsayılan eylem adı: genişletme. "Genişlet" |
| `ActionOpen` | Erişilebilirlik varsayılan eylem adı: açma. "Aç" |
| `ActionRun` | Erişilebilirlik varsayılan eylem adı: çalıştırma. "Çalıştır" |
| `ActionSelect` | Erişilebilirlik varsayılan eylem adı: seçme. "Seç" |
| `ActionToggle` | Erişilebilirlik varsayılan eylem adı: grubu aç/kapat. "Aç/kapat" |
| `AddressDistrict` | Adres kutusu: ilçe alanının başlığı. "İlçe" |
| `AddressDistrictFirst` | Adres kutusu: il seçilmeden ilçe alanında görünen ipucu. "Önce il seçin" |
| `AddressDistrictPlaceholder` | Adres kutusu: ilçe alanı boşken görünen ipucu. "İlçe seçin veya yazın" |
| `AddressLine` | Adres kutusu: cadde, sokak, numara alanının başlığı. "Adres" |
| `AddressLinePlaceholder` | Adres kutusu: adres satırı boşken görünen ipucu. "Cadde, sokak, bina ve daire no" |
| `AddressNeighborhood` | Adres kutusu: mahalle/semt alanının başlığı. "Mahalle / Semt" |
| `AddressNeighborhoodPlaceholder` | Adres kutusu: mahalle alanı boşken görünen ipucu. "Mahalle adı" |
| `AddressNeighborhoodSuffix` | Biçimlenmiş adres metninde mahalle adından sonra gelen ek. "Mah." |
| `AddressPostalCode` | Adres kutusu: posta kodu alanının başlığı. "Posta kodu" |
| `AddressPostalInvalid` | Posta kodu 5 haneli ve geçerli bir il koduyla başlamıyorsa hata metni. "Geçerli bir posta kodu girin (5 hane)." |
| `AddressPostalMismatchFormat` | Posta kodu seçili ille uyuşmuyorsa hata metni; {0} = il adı. "Bu posta kodu {0} iline ait değil." |
| `AddressPostalPlaceholder` | Adres kutusu: posta kodu boşken görünen ipucu. "5 haneli" |
| `AddressProvince` | Adres kutusu: il alanının başlığı. "İl" |
| `AddressProvincePlaceholder` | Adres kutusu: il alanı boşken görünen ipucu. "İl seçin veya yazın" |
| `AllFiles` | "Tüm dosyalar" |
| `AppAlreadyRunningFormat` | Program başka bir yetkiyle açıkken ikinci kez başlatılınca: {0} = uygulamanın adı. "{0} zaten açık." |
| `AppErrorClose` | Hata penceresinden programı kapatan düğme. "Programı kapat" |
| `AppErrorContinue` | Hata penceresini kapatıp programa dönen düğme. "Devam et" |
| `AppErrorCopied` | Kopyalama düğmesinin, kopyalandıktan sonraki metni. "Kopyalandı" |
| `AppErrorCopy` | Hata ayrıntısını panoya kopyalayan düğme. "Ayrıntıyı kopyala" |
| `AppErrorMessage` | Beklenmeyen hata penceresinin açıklaması. "Program bir sorunla karşılaştı. Devam edebilirsiniz; sorun sürerse ayrıntıyı kopyalayıp destek için iletin." |
| `AppErrorTitle` | Beklenmeyen hata penceresinin başlığı. "Beklenmeyen hata" |
| `AppLogFormat` | Hata penceresinde günlük dosyasının yeri: {0} = tam yol. "Günlük: {0}" |
| `AppStartErrorMessage` | Program açılırken oluşan hatanın açıklaması (devam edilemez). "Program açılamadı. Ayrıntıyı kopyalayıp destek için iletebilirsiniz." |
| `AppStarting` | Açılış ekranının ilk durum yazısı. "Başlatılıyor…" |
| `Apply` | "Uygula" |
| `AvatarGroupMoreFormat` | Avatar grubundaki "+N" yuvarlağının ipucu: {0} kalan kişi sayısı. "{0} kişi daha" |
| `AvatarPresenceAway` | "Uzakta" |
| `AvatarPresenceBusy` | "Meşgul" |
| `AvatarPresenceOffline` | "Çevrimdışı" |
| `AvatarPresenceOnline` | "Çevrimiçi" |
| `Back` | "Geri" |
| `Cancel` | "Vazgeç" |
| `ChangesFormat` | {0}: kaydedilmemiş değişiklik sayısı. "{0:N0} değişiklik" |
| `ChartMillionSuffix` | Grafik ekseni: milyon kısaltması. " Mn" |
| `ChartThousandSuffix` | Grafik ekseni: bin kısaltması. " B" |
| `Clear` | "Temizle" |
| `Close` | "Kapat" |
| `CloseWithEsc` | "Kapat (Esc)" |
| `CodeCut` | Sağ tık menüsünde "Kes". "Kes" |
| `CodeEditorName` | Kod düzenleyicinin ekran okuyucu adı. "Kod düzenleyici" |
| `CodeFindPlaceholder` | Bul kutusundaki ipucu metni. "Bul" |
| `CodeGoToPlaceholder` | Satıra git kutusundaki ipucu; {0} = son satır numarası. "Satıra git (1–{0})" |
| `CodeMatchCaseTip` | Büyük/küçük harf duyarlılığı düğmesinin ipucu. "Büyük/küçük harf duyarlı" |
| `CodeNextTip` | Sonraki eşleşme düğmesinin ipucu. "Sonraki eşleşme" |
| `CodeNoResults` | Bul çubuğunda eşleşme yokken görünen metin. "Sonuç yok" |
| `CodePaste` | Sağ tık menüsünde "Yapıştır". "Yapıştır" |
| `CodePreviousTip` | Önceki eşleşme düğmesinin ipucu. "Önceki eşleşme" |
| `CodeRedo` | Sağ tık menüsünde "Yinele". "Yinele" |
| `CodeReplace` | Tek eşleşmeyi değiştiren düğmenin yazısı. "Değiştir" |
| `CodeReplaceAll` | Bütün eşleşmeleri değiştiren düğmenin yazısı. "Tümü" |
| `CodeReplaceAllTip` | Bütün eşleşmeleri değiştiren düğmenin ipucu. "Tümünü değiştir" |
| `CodeReplacePlaceholder` | Değiştir kutusundaki ipucu metni. "Değiştir" |
| `CodeSelectAll` | Sağ tık menüsünde "Tümünü seç". "Tümünü seç" |
| `CodeToggleReplaceTip` | Değiştirme satırını açıp kapatan düğmenin ipucu. "Değiştirmeyi aç/kapat" |
| `CollapseMenu` | "Menüyü daralt" |
| `CollapsePanel` | "Paneli daralt" |
| `ColorPickerCustom` | Renk seçici: uygulamanın eklediği özel renkler başlığı. "Özel renkler" |
| `ColorPickerEyedropper` | Renk seçici: damlalık düğmesinin ipucu. "Ekrandan renk al" |
| `ColorPickerEyedropperHint` | Renk seçici: damlalık açıkken ekranda görünen yönerge. "Rengi almak için tıklayın · Esc ile vazgeçin" |
| `ColorPickerInvalid` | Renk seçici: geçersiz renk yazıldığında hata metni. "Geçerli bir renk girin (örn. #2563EB)" |
| `ColorPickerName` | Renk seçici: ekran okuyucular için kontrol adı. "Renk seçici" |
| `ColorPickerOpacity` | Renk seçici: saydamlık alanının adı. "Saydamlık" |
| `ColorPickerPlaceholder` | Renk seçici: renk yokken kutuda görünen ipucu. "Renk seçin" |
| `ColorPickerRecent` | Renk seçici: son kullanılan renkler başlığı. "Son kullanılanlar" |
| `ColorPickerSwatches` | Renk seçici: hazır renkler başlığı. "Hazır renkler" |
| `Confirm` | "Onay" |
| `Copy` | "Kopyala" |
| `CultureName` | Takvim, pano, Gantt ve pivot gibi bileşenlerin ay ve gün adlarını, sayılarını yazdığı kültür. Metinleri başka bir dile çeviriyorsanız bunu da o dile alın (ör. "de-DE"). "tr-TR" |
| `Current` *(statik)* | [OndaStrings](OndaStrings.md) |  | Bileşenlerin kullandığı metinler. İlk erişimde arayüz diline göre seçilir. |
| `DashboardA11yName` | "Pano" |
| `DashboardEmptyHint` | "Kutucuk eklediğinizde burada görünür." |
| `DashboardEmptyTitle` | "Panoda kutucuk yok" |
| `DashboardMenuExitFullscreen` | "Tam ekrandan çık" |
| `DashboardMenuFullscreen` | "Tam ekran" |
| `DashboardMenuRefresh` | "Yenile" |
| `DashboardMenuRemove` | "Kaldır" |
| `DashboardTileA11yFormat` | {0}: başlık, {1}: sütun, {2}: satır. "{0}, {1}. sütun, {2}. satır" |
| `DateMaxFormat` | {0}: en geç tarih. "Tarih {0:dd.MM.yyyy} veya öncesi olmalı." |
| `DateMinFormat` | {0}: en erken tarih. "Tarih {0:dd.MM.yyyy} veya sonrası olmalı." |
| `DayNames` | `string[]` |  | Pazardan başlayarak 7 gün adı (DayOfWeek sırası). |
| `DayNamesShort` | `string[]` |  | Pazartesiden başlayarak 7 kısa gün adı. |
| `Delete` | "Sil" |
| `DeleteConfirm` | "Seçili kayıt silinsin mi? Bu işlem geri alınamaz." |
| `DeleteConfirmTitle` | "Silme onayı" |
| `DesignAppearance` | Tasarımcı akıllı etiketi: görünüm başlığı. "Görünüm" |
| `DesignBehavior` | Tasarımcı akıllı etiketi: davranış başlığı. "Davranış" |
| `DesignBindFields` | Tasarımcı: alan üretirken BindingSource oluşturup bağla. "Alanları BindingSource ile bağla" |
| `DesignClearColumns` | Tasarımcı: bütün kolonları kaldır. "Kolonları temizle" |
| `DesignDarkTheme` | Tasarımcı: koyu temada göster. "Koyu temada göster" |
| `DesignData` | Tasarımcı akıllı etiketi: veri başlığı. "Veri" |
| `DesignDataClass` | Tasarımcı: veri sınıfı seçimi. "Veri sınıfı" |
| `DesignDockFill` | Tasarımcı: üst kapsayıcıyı doldur. "Üst kapsayıcıyı doldur" |
| `DesignEditColumns` | Tasarımcı: kolon düzenleyicisini aç. "Kolonları düzenle…" |
| `DesignGenerateColumns` | Tasarımcı: sınıftan kolon üret. "Sınıftan kolonları üret" |
| `DesignGenerateFields` | Tasarımcı: sınıftan form alanları üret. "Sınıftan form alanlarını üret" |
| `DesignLayout` | Tasarımcı akıllı etiketi: yerleşim başlığı. "Yerleşim" |
| `DesignLightTheme` | Tasarımcı: açık temada göster. "Açık temada göster" |
| `DesignMoveDown` | Tasarımcı: form yerleşiminde aşağı taşı. "Formda aşağı taşı" |
| `DesignMoveUp` | Tasarımcı: form yerleşiminde yukarı taşı. "Formda yukarı taşı" |
| `DesignNoIcon` | Tasarımcı: simge listesinde "simge yok" seçeneği. "(yok)" |
| `DesignPickClassFirst` | Tasarımcı: sınıf seçilmeden üretim istendiğinde. "Önce "Veri sınıfı" listesinden bir sınıf seçin. Liste, projede derlenmiş public sınıfları gösterir (projeyi bir kez derleyin)." |
| `DesignPreview` | Tasarımcı akıllı etiketi: tasarım önizlemesi başlığı. "Tasarım önizlemesi (yalnız tasarımcıda)" |
| `DesignSampleData` | Tasarımcı: grid'i örnek satırlarla göster. "Örnek satırlarla göster" |
| `DesignSampleText` | Tasarımcı: örnek veri metni. "Örnek" |
| `DesignUndoColumns` | Tasarımcı: akıllı etiket işlemi geri alma adı (kolon üretimi). "Onda kolonları" |
| `DesignUndoFields` | Tasarımcı: akıllı etiket işlemi geri alma adı (form alanları). "Onda form alanları" |
| `DesignUndock` | Tasarımcı: yerleştirmeyi kaldır. "Yerleştirmeyi kaldır" |
| `Download` | "İndir" |
| `DrawerClose` | "Kapat" |
| `DrawerPin` | "Sabitle" |
| `DrawerResize` | "Boyutu ayarla" |
| `DrawerUnpin` | "Sabitlemeyi kaldır" |
| `Edit` | "Düzenle" |
| `EmptyGroup` | "(Boş)" |
| `EmptyStateTitle` | OndaEmptyState varsayılan başlığı. "Henüz kayıt yok" |
| `Error` | "Hata" |
| `Excel` | "Excel" |
| `ExcelExportedFormat` | {0}: aktarılan kayıt sayısı. "{0:N0} kayıt Excel'e aktarıldı." |
| `ExcelReady` | "Excel hazır" |
| `ExpandMenu` | "Menüyü genişlet" |
| `ExpandPanel` | "Paneli genişlet" |
| `Export` | "Dışa aktar" |
| `ExportVisibleRows` | "Görünen satırları Excel'e aktar" |
| `FileDropMaxSize` | {0}: en büyük dosya boyutu. "en fazla {0}" |
| `FileDropPick` | "seçin" |
| `FileDropText` | "Dosyaları buraya sürükleyin ya da " |
| `FileNotFound` | "Dosya bulunamadı" |
| `FileTooLarge` | {0}: en büyük dosya boyutu. "Dosya çok büyük (en fazla {0})" |
| `FileTooMany` | {0}: en fazla dosya sayısı. "En fazla {0} dosya eklenebilir" |
| `FileTypeRejected` | "Bu dosya türü desteklenmiyor" |
| `Filter` | "Filtrele" |
| `FilterHint` | "Filtre" |
| `FilteredRecordsFormat` | {0}: görünen, {1}: toplam kayıt. "{0:N0} / {1:N0} kayıt" |
| `FindCountFormat` | Sonuç sayısı. {0} = sayı. "{0} sonuç" |
| `FindHiddenFormat` | Bulunan yer ekranda gösterilemiyor. {0} = alan. "{0} şu an ekranda gösterilemiyor." |
| `FindNone` | Aranan metin pencerede yok. "Sonuç yok" |
| `FindPlaceholder` | Pencerede arama kutusunun silik yazısı ve ekran okuyucudaki adı. "Bu pencerede ara" |
| `Finish` | "Bitir" |
| `FixInvalidFields` | "Kırmızı işaretli alanları düzeltin." |
| `FolderRejected` | "Klasörler eklenemez" |
| `GanttA11yName` | "Gantt" |
| `GanttAssigneeHeader` | "Sorumlu" |
| `GanttCollapse` | "Daralt" |
| `GanttDay` | "Gün" |
| `GanttDayUnit` | "gün" |
| `GanttDurationHeader` | "Süre" |
| `GanttEmptyText` | "Zaman çizelgesine görev ekleyin; çubukları sürükleyerek planlayın." |
| `GanttEmptyTitle` | "Henüz görev yok" |
| `GanttExpand` | "Genişlet" |
| `GanttMonth` | "Ay" |
| `GanttSummaryFormat` | {0}: görev sayısı, {1}: tamamlanma yüzdesi. "{0} görev · %{1} tamamlandı" |
| `GanttTaskHeader` | "Görev" |
| `GanttToday` | "Bugün" |
| `GanttTodayTip` | "Bugüne git" |
| `GanttWeek` | "Hafta" |
| `GanttWorkDayUnit` | "iş günü" |
| `GanttZoomInTip` | "Yakınlaştır" |
| `GanttZoomOutTip` | "Uzaklaştır" |
| `GanttZoomShortcut` | "Ctrl + tekerlek" |
| `GridAutoFit` | Grid başlık menüsü: kolonu içeriğe göre genişlet. "Genişliği içeriğe sığdır" |
| `GridClearFilters` | Grid başlık menüsü: filtreleri temizle. "Filtreleri temizle" |
| `GridClearSort` | Grid başlık menüsü: sıralamayı kaldır. "Sıralamayı kaldır" |
| `GridColumns` | Grid başlık menüsü: kolon seçicinin başlığı ve alt menüsü. "Kolonlar" |
| `GridFreezeColumn` | Grid başlık menüsü: kolonu sabitle / sabitlemeyi kaldır. "Buraya kadar sabitle" |
| `GridHideColumn` | Grid başlık menüsü: bu kolonu gizle. "Bu kolonu gizle" |
| `GridResetLayout` | Grid başlık menüsü: varsayılan düzene dön. "Varsayılan düzene dön" |
| `GridSelectedFormat` | Grid alt çubuğu: çoklu seçimde seçili satır sayısı. {0}: sayı. "{0:N0} seçili" |
| `GridShowAllColumns` | Grid kolon seçici: hepsini göster. "Hepsini göster" |
| `GridSortAscending` | Grid başlık menüsü: artan sırala. "Artan sırala" |
| `GridSortDescending` | Grid başlık menüsü: azalan sırala. "Azalan sırala" |
| `GridUnfreeze` | Grid başlık menüsü: sabitlemeyi kaldır. "Sabitlemeyi kaldır" |
| `HeatmapDateFormat` | Tarih metni. {0} = gün, {1} = ay adı, {2} = yıl, {3} = haftanın günü. "{0} {1} {2} {3}" |
| `HeatmapLess` | Lejanttaki "az" ucu. "Az" |
| `HeatmapMore` | Lejanttaki "çok" ucu. "Çok" |
| `HeatmapName` | Takvim ısı haritasının erişilebilirlik adı. "Takvim ısı haritası" |
| `HeatmapNextMonth` | Ay görünümünde sonraki ay düğmesinin adı. "Sonraki ay" |
| `HeatmapNoValueFormat` | Değeri olmayan gün için ipucu. {0} = tarih. "Kayıt yok · {0}" |
| `HeatmapPreviousMonth` | Ay görünümünde önceki ay düğmesinin adı. "Önceki ay" |
| `HeatmapRangeFormat` | Aralık metni. {0} = başlangıç, {1} = bitiş (kısa tarihler). "{0} – {1}" |
| `HeatmapSummaryFormat` | Özet (yıl görünümü). {0} = toplam, {1} = birim. "Son bir yılda {0} {1}" |
| `HeatmapSummaryMonthFormat` | Özet (ay görünümü). {0} = toplam, {1} = birim, {2} = ay ve yıl. "{2} ayında {0} {1}" |
| `HeatmapSummaryRangeFormat` | Özet (belirli tarih aralığı). {0} = toplam, {1} = birim, {2} = aralık. "{2} arasında {0} {1}" |
| `HeatmapTooltipFormat` | Gün ipucu. {0} = değer, {1} = birim, {2} = tarih. "{0} {1} · {2}" |
| `HeatmapUnit` | Değerlerin varsayılan birimi ("12 kayıt"); `OndaCalendarHeatmap.ValueUnit` verilmezse kullanılır. "kayıt" |
| `ImportBadValueFormat` | Çevrilemeyen değer iletisi. {0}: değer, {1}: hedef tür adı. "'{0}' değeri {1} olarak okunamadı." |
| `ImportButtonFormat` | İçe aktar düğmesi. {0}: aktarılacak satır sayısı. "İçe aktar ({0} satır)" |
| `ImportColumnFormat` | Başlığı olmayan sütunun adı. {0}: sıra numarası. "Sütun {0}" |
| `ImportDropHint` | Dosya seçme alanının yönergesi. "CSV ya da Excel (.xlsx) dosyasını bırakın veya seçin" |
| `ImportErrorLineFormat` | Tek hata satırı. {0}: satır no, {1}: sütun, {2}: ileti. "Satır {0}, {1}: {2}" |
| `ImportErrorSummaryFormat` | Hatalı satır özeti. {0}: hatalı satır sayısı. "{0} satırda hata var; bu satırlar aktarılmaz." |
| `ImportFileFilter` | Dosya seçme penceresinin süzgeci. "Tablo dosyaları (*.csv;*.txt;*.xlsx)\|*.csv;*.txt;*.xlsx\|Tüm dosyalar (*.*)\|*.*" |
| `ImportFileInfoFormat` | Dosya özeti. {0}: satır, {1}: sütun. "{0} satır, {1} sütun" |
| `ImportInvalid` | Doğrulama kuralı iletisi (özel ileti verilmediyse). "Geçersiz değer." |
| `ImportMappingTitle` | Eşleştirme bölümünün başlığı. "Sütun eşleştirme" |
| `ImportNoRows` | Dosyada veri yok iletisi. "Dosyada aktarılacak satır yok." |
| `ImportPreviewFormat` | Önizleme bölümünün başlığı. {0}: gösterilen satır, {1}: toplam satır. "Önizleme (ilk {0} / {1} satır)" |
| `ImportReadFailedFormat` | Dosya okunamadı iletisi. {0}: ayrıntı. "Dosya okunamadı: {0}" |
| `ImportRequired` | Zorunlu alan boş iletisi. "Bu alan boş bırakılamaz." |
| `ImportSheet` | Excel sayfası seçicisinin etiketi. "Sayfa" |
| `ImportSkipColumn` | Eşleştirme listesinde "bu sütunu alma" seçeneği. "(atla)" |
| `ImportTargetHint` | Hedef alan seçicisinin ipucu. "Alan seç" |
| `ImportTitle` | İçe aktarma penceresinin başlığı. "İçe aktar" |
| `ImportTypeBool` | Evet/Hayır türünün adı. "evet/hayır" |
| `ImportTypeDate` | Tarih türünün adı. "tarih" |
| `ImportTypeInteger` | Tam sayı türünün adı. "tam sayı" |
| `ImportTypeNumber` | Ondalıklı sayı türünün adı. "sayı" |
| `ImportTypeOther` | Diğer türlerin adı. "değer" |
| `ImportTypeText` | Metin türünün adı. "metin" |
| `ImportUnsupported` | Desteklenmeyen dosya türü iletisi. "Bu dosya türü desteklenmiyor. CSV, TXT ya da XLSX seçin." |
| `Info` | "Bilgi" |
| `InvalidDate` | "Geçerli bir tarih girin (gg.aa.yyyy)." |
| `InvalidEmail` | "Geçerli bir e-posta adresi girin." |
| `InvalidIban` | "Geçerli bir IBAN girin." |
| `InvalidInteger` | "Tam sayı girin." |
| `InvalidNumber` | "Geçerli bir sayı girin." |
| `InvalidPhone` | "Geçerli bir telefon numarası girin." |
| `InvalidRange` | "Geçerli bir tarih aralığı girin (gg.aa.yyyy – gg.aa.yyyy)." |
| `InvalidTckn` | "Geçerli bir T.C. kimlik numarası girin." |
| `InvalidTime` | "Geçerli bir saat girin (örn. 09:30)" |
| `InvalidVkn` | "Geçerli bir vergi numarası girin." |
| `KanbanBlocked` | "Buraya bırakılamaz" |
| `KanbanBoardA11yName` | "İş panosu" |
| `KanbanColumnA11yFormat` | "{0}, {1} kart" |
| `KanbanDueFormat` | "son tarih {0}" |
| `KanbanEmptyBoard` | "Henüz kolon eklenmedi" |
| `KanbanEmptyHint` | "Buraya sürükleyin" |
| `KanbanEmptyTitle` | "Kart yok" |
| `KanbanNoMatch` | "Eşleşen kart yok" |
| `KanbanPositionFormat` | "{0} kolonunda {1}/{2}" |
| `KanbanPriorityHigh` | "Yüksek öncelik" |
| `KanbanPriorityLow` | "Düşük öncelik" |
| `KanbanPriorityUrgent` | "Acil öncelik" |
| `KanbanWipFull` | "Limit dolu" |
| `LinkClipboardEmpty` | Panoda bu programın bağlantısı yok. "Panoda bir kayıt bağlantısı yok." |
| `LinkCopied` | Kayıt bağlantısı panoya kopyalandı (bildirim başlığı). "Bağlantı kopyalandı" |
| `LinkCopyFailed` | Panoya yazılamadı. "Pano şu an kullanılamıyor, yeniden deneyin." |
| `LinkHintFormat` | Şeridin alt satırı. {0} = kısayol. "Kayıt bağlantısı  ·  {0}" |
| `LinkNoFieldFormat` | Kayıt açıldı ama alan bu ekranda yok. {0} = alan. "{0} alanı bu ekranda bulunamadı." |
| `LinkNoScreenFormat` | Kayıt yalnız listeden gösterilebiliyor ve liste açık değil. {0} = kayıt. "{0} için açık bir liste yok. Listeyi açıp yeniden deneyin." |
| `LinkNotFoundFormat` | Kayıt yok ya da kullanıcı açamıyor. {0} = kayıt. "{0} bulunamadı ya da açma yetkiniz yok." |
| `LinkNothing` | İmlecin bulunduğu yerde bağlantısı alınacak kayıt yok. "Burada bağlantısı alınacak bir kayıt yok." |
| `LinkOpen` | Şeritteki düğme: kaydı açar. "Aç" |
| `LinkScopeFormat` | Bağlantı başka firmadan (ya da şubeden, yıldan). {0} = bağlantınınki, {1} = açık olan. "Bağlantı “{0}” için, açık olan “{1}”." |
| `LinkScopeNone` | Bağlantıda ya da programda firma belirtilmemiş. "belirtilmemiş" |
| `LinkUnknown` | Metin bu programın tanıdığı bir bağlantı değil. "Bu bağlantı tanınmadı." |
| `LinkUnsaved` | Kayıt daha kaydedilmediği için bağlantısı yok. "Kayıt henüz kaydedilmedi. Önce kaydedin." |
| `ListFileName` | "Liste" |
| `Loading` | "Yükleniyor" |
| `LookupPlaceholder` | "Seçin veya yazıp arayın…" |
| `MaskIncomplete` | Maskeli giriş kutusu: maske tam doldurulmadığında gösterilen hata. "Alanı eksiksiz doldurun." |
| `MentionCounterFormat` | Etiketleme kutusu: karakter sayacı; {0} yazılan, {1} en çok. "{0} / {1}" |
| `MentionName` | Etiketleme kutusu: ekran okuyucular için kontrol adı. "Yorum kutusu" |
| `MentionNoResults` | Etiketleme kutusu: öneri listesinde eşleşme yoksa görünen metin. "Eşleşen sonuç yok" |
| `MentionPlaceholder` | Etiketleme kutusu: boşken görünen ipucu. "Yorum yazın… @ ile kişi, # ile kayıt etiketleyin" |
| `MentionSend` | Etiketleme kutusu: gönder düğmesinin metni. "Gönder" |
| `MentionSendTip` | Etiketleme kutusu: gönder düğmesinin ipucu (kısayol dahil). "Gönder (Ctrl+Enter)" |
| `MonthNames` | `string[]` |  | Ocak'tan başlayarak 12 ay adı. |
| `MonthNamesShort` | `string[]` |  | Ocak'tan başlayarak 12 kısa ay adı. |
| `New` | "Yeni" |
| `Next` | "İleri" |
| `No` | "Hayır" |
| `NoMatches` | "Aramaya uyan kayıt yok" |
| `NoMatchesForFormat` | {0}: arama metni. "“{0}” için sonuç bulunamadı." |
| `NoMatchingTime` | "Eşleşen saat yok" |
| `NoRecords` | "Kayıt bulunamadı" |
| `NoResults` | "Sonuç yok" |
| `NotifBellName` | Zil düğmesinin ekran okuyucu adı (okunmamış yokken). "Bildirimler" |
| `NotifBellNameFormat` | Zil düğmesinin ekran okuyucu adı; {0} yerine okunmamış sayısı gelir. "Bildirimler, {0} okunmamış" |
| `NotifEmptyText` | Hiç bildirim yokken açıklama. "Yeni bir gelişme olduğunda burada görünecek." |
| `NotifEmptyTitle` | Hiç bildirim yokken başlık. "Yeni bildirim yok" |
| `NotifEmptyUnreadText` | Okunmamış sekmesi boşken açıklama. "Hepsini okudunuz." |
| `NotifEmptyUnreadTitle` | Okunmamış sekmesi boşken başlık. "Okunmamış bildirim yok" |
| `NotifGroupEarlier` | Daha eski bildirimlerin grup başlığı. "Daha önce" |
| `NotifGroupThisWeek` | Son bir haftanın grup başlığı. "Bu hafta" |
| `NotifGroupToday` | Bugünün grup başlığı. "Bugün" |
| `NotifGroupYesterday` | Dünün grup başlığı. "Dün" |
| `NotifListName` | Bildirim listesinin ekran okuyucu adı. "Bildirim listesi" |
| `NotifMarkAllRead` | "Tümünü okundu say" bağlantısı. "Tümünü okundu say" |
| `NotifMarkRead` | Satırdaki "okundu işaretle" düğmesinin ipucu. "Okundu işaretle" |
| `NotifMarkUnread` | Satırdaki "okunmadı işaretle" düğmesinin ipucu. "Okunmadı işaretle" |
| `NotifRemove` | Satırdaki "kaldır" düğmesinin ipucu. "Kaldır" |
| `NotifTabAll` | "Tümü" sekmesi. "Tümü" |
| `NotifTabUnreadFormat` | "Okunmamış" sekmesi; {0} yerine okunmamış sayısı gelir. "Okunmamış ({0})" |
| `NotifTitle` | Bildirim panelinin başlığı. "Bildirimler" |
| `NotifUnreadState` | Okunmamış satırın ekran okuyucu eki. "okunmamış" |
| `NumericFilterHint` | "örn. >1000" |
| `Ok` | "Tamam" |
| `OperationFailed` | "İşlem yapılamadı" |
| `PageLoadFailed` | Sayfa ilk kez yüklenemediğinde görünen başlık. "Sayfa yüklenemedi" |
| `PageRefreshFailed` | Açık sayfa yenilenemediğinde görünen bildirimin başlığı (eski veriler ekranda kalır). "Veriler yenilenemedi" |
| `PaletteFooter` | "↑↓ gezin    Enter seç    Esc kapat" |
| `PalettePlaceholder` | "Komut, sayfa ya da kayıt arayın…" |
| `PeekBlank` | Kayıt kartında boş değerin yazılışı. "—" |
| `PeekFailed` | Kayıt kartında alınamayan değer. "Alınamadı" |
| `PeekHintClose` | Kartın alt satırı: kapatma. "Esc: kapat" |
| `PeekHintMove` | Kartın alt satırı: ok tuşlarıyla gezinme. "↑ ↓ gez" |
| `PeekHintOpen` | Kartın alt satırı: tam kaydı açma. "Enter: aç" |
| `PeekHintRelease` | Kartın alt satırı: tuş basılı tutulurken. "Bırakınca kapanır" |
| `PeekLoading` | Kayıt kartında henüz gelmemiş değer (ekran okuyucu için). "yükleniyor" |
| `PeekMoreFormat` | Karta sığmayan alanlar. {0} = sayı. "+{0} alan daha" |
| `PeekTodayNote` | Tablo geçmişteyken bugünkü bilgileri gösteren kartın notu. "Karttaki bilgiler bugüne ait" |
| `PercentFormat` | Yüzde yazımı: Türkçede %25, İngilizcede 25%. "%{0}" |
| `PieOther` | Pasta/halka grafik: sığmayan küçük dilimlerin toplandığı dilimin adı. "Diğer" |
| `PieTotal` | Pasta/halka grafik: ortadaki toplam yazısının altındaki açıklama. "Toplam" |
| `PivotA11yName` | "Pivot" |
| `PivotAverage` | "Ortalama" |
| `PivotClearSelection` | "Temizle" |
| `PivotClosePanel` | "Alan panelini kapat" |
| `PivotColumnsTitle` | "Kolonlar" |
| `PivotCount` | "Adet" |
| `PivotDistinctCount` | "Benzersiz" |
| `PivotDropHere` | "Alanı buraya bırakın" |
| `PivotDropToRemove` | "Kaldırmak için buraya bırakın" |
| `PivotEmptyHint` | "Alan panelini Ctrl+Boşluk ile açabilirsiniz." |
| `PivotEmptyText` | "Satırlar ve Değerler bölgelerine alan sürükleyerek özet tabloyu oluşturun." |
| `PivotEmptyTitle` | "Pivot tablosu boş" |
| `PivotFieldPanelA11yName` | "Alan paneli" |
| `PivotFieldsTitle` | "Alanlar" |
| `PivotFiltersTitle` | "Filtreler" |
| `PivotGrandTotal` | "Genel toplam" |
| `PivotMax` | "En çok" |
| `PivotMin` | "En az" |
| `PivotNoData` | "Gösterilecek veri yok" |
| `PivotNoDataText` | "Filtreler tüm kayıtları eledi ya da kaynak boş." |
| `PivotPercentOfColumn` | "kolon %" |
| `PivotPercentOfGrand` | "genel %" |
| `PivotPercentOfRow` | "satır %" |
| `PivotQuarterFormat` | "Ç{0} {1}" |
| `PivotRowsTitle` | "Satırlar" |
| `PivotSelectAll` | "Tümünü seç" |
| `PivotSelectedCountFormat` | "{0:N0} / {1:N0} seçili" |
| `PivotShowAsHeader` | "Göster" |
| `PivotShowAsPercentOfColumn` | "Kolon toplamının %'si" |
| `PivotShowAsPercentOfGrand` | "Genel toplamın %'si" |
| `PivotShowAsPercentOfRow` | "Satır toplamının %'si" |
| `PivotShowAsValue` | "Değer" |
| `PivotSum` | "Toplam" |
| `PivotSummarizeHeader` | "Özetle" |
| `PivotValuesTitle` | "Değerler" |
| `PostcardAddTitle` | Başlık boşken önizlemede görünen yazı; resme çizilmez. "Başlık ekle" |
| `PostcardColumns` | Kolon listesinin adı. "Resimdeki kolonlar" |
| `PostcardCopied` | Resim panoya kondu. "Resim kopyalandı. Mesaja Ctrl+V ile yapıştırın." |
| `PostcardCopy` | Resmi panoya kopyalayan düğme. "Resmi kopyala" |
| `PostcardCopyFailed` | Pano başka programda. "Pano şu an kullanılıyor, yeniden deneyin." |
| `PostcardDenied` | Program paylaşmaya izin vermedi. "Bu kayıtların paylaşılmasına izin verilmiyor." |
| `PostcardEditTitle` | Başlığın ipucu. "Başlığı değiştir (F2)" |
| `PostcardFileName` | Başlık boşsa önerilen dosya adı. "Kayıtlar" |
| `PostcardFilter` | Kaydetme penceresinin dosya türü süzgeci. "PNG resmi (*.png)\|*.png" |
| `PostcardHiddenFormat` | Kolon çıkarıldı (ekran okuyucu). {0} = kolon. "{0} resimden çıkarıldı" |
| `PostcardHideFormat` | Resimdeki bir kolonun ipucu. {0} = kolon. "{0}: resimden çıkar" |
| `PostcardInfoFormat` | Önizlemenin alt satırı. {0} = "12 kayıt", {1} ve {2} = genişlik ve yükseklik. "{0}  ·  {1} × {2} piksel" |
| `PostcardLastColumn` | Son kolon çıkarılmak istendi. "Resimde en az bir kolon kalmalı." |
| `PostcardLockedFormat` | Programın paylaşıma kapattığı kolon. {0} = kolon. "{0} paylaşıma kapalı" |
| `PostcardMixedAsk` | Karışık seçimde kopyalamadan önce sorulan soru. "Yine de paylaşılsın mı?" |
| `PostcardMixedFormat` | Seçimde birden çok değer var. {0} = sayı, {1} = kolon, {2} = değerler. "Seçimde {0} farklı {1} var: {2}" |
| `PostcardMoreFormat` | Resme sığmayan kayıtlar. {0} = sayı. "+{0} kayıt daha" |
| `PostcardNoColumns` | Bütün kolonlar paylaşıma kapalı. "Bu tabloda paylaşılabilecek kolon yok." |
| `PostcardNothing` | Seçili kayıt yok. "Önce tablodan kayıt seçin." |
| `PostcardPastFormat` | Tablo geçmişteyken resme yazılan not. {0} = tarih ve saat. "{0} tarihindeki durum" |
| `PostcardSave` | Resmi dosyaya kaydeden düğme. "PNG kaydet" |
| `PostcardSavedFormat` | Resim dosyaya yazıldı. {0} = dosya adı. "{0} kaydedildi" |
| `PostcardShownFormat` | Kolon geri kondu (ekran okuyucu). {0} = kolon. "{0} resme eklendi" |
| `PostcardTotalFormat` | Toplam satırı. {0} = "12 kayıt". "Toplam ({0})" |
| `PostcardWindow` | Resim önizleme penceresinin başlığı. "Resim olarak paylaş" |
| `Print` | "Yazdır" |
| `PrintActualSize` | Gerçek boyut (yüzde yüz) yakınlaştırma. "%100" |
| `PrintFailedFormat` | Yazdırma ya da PDF kaydı başarısız olunca. {0}: hata iletisi. "Yazdırılamadı: {0}" |
| `PrintFitPage` | Sayfanın tamamını gösteren yakınlaştırma. "Sayfaya sığdır" |
| `PrintFitWidth` | Sayfayı pencere genişliğine sığdıran yakınlaştırma. "Genişliğe sığdır" |
| `PrintLandscape` | Yatay sayfa yönü. "Yatay" |
| `PrintNextPageTip` | Sonraki sayfa düğmesinin ipucu. "Sonraki sayfa (PageDown)" |
| `PrintNoPdfPrinter` | PDF yazıcısı bulunamadığında gösterilen uyarı. "Bu bilgisayarda “Microsoft Print to PDF” yazıcısı bulunamadı. Yazdır düğmesiyle başka bir PDF yazıcısı seçebilirsiniz." |
| `PrintNoPrinter` | Hiç yazıcı kurulu değilken gösterilen uyarı. "Bu bilgisayarda kurulu bir yazıcı yok. Belgeyi PDF olarak kaydedebilirsiniz." |
| `PrintPageOfFormat` | Sayfa altbilgisindeki sayfa numarası. {0}: sayfa, {1}: toplam sayfa. "Sayfa {0} / {1}" |
| `PrintPdfFilter` | PDF kayıt penceresinin dosya türü süzgeci. "PDF dosyası (*.pdf)\|*.pdf" |
| `PrintPdfSavedFormat` | PDF kaydedilince gösterilen bildirim. {0}: dosya adı. "PDF kaydedildi: {0}" |
| `PrintPortrait` | Dikey sayfa yönü. "Dikey" |
| `PrintPrevPageTip` | Önceki sayfa düğmesinin ipucu. "Önceki sayfa (PageUp)" |
| `PrintPreviewTitle` | Baskı önizleme penceresinin başlığı (belgenin başlığı yoksa). "Baskı önizleme" |
| `PrintSavePdf` | "PDF olarak kaydet" düğmesi ve kayıt penceresinin başlığı. "PDF olarak kaydet" |
| `PrintUntitled` | Belgenin başlığı boşsa önizleme penceresinde ve PDF dosya adında kullanılan ad. "Adsız belge" |
| `PrintZoomFormat` | Yakınlaştırma yüzdesi. {0}: yüzde sayısı. "%{0}" |
| `Question` | "Soru" |
| `RangeCalendar` | "Tarih aralığı takvimi" |
| `RangeCustom` | "Özel" |
| `RangeEnd` | "bitiş" |
| `RangeLast30Days` | "Son 30 gün" |
| `RangeLast7Days` | "Son 7 gün" |
| `RangeLastMonth` | "Geçen ay" |
| `RangeLastWeek` | "Geçen hafta" |
| `RangeLastYear` | "Geçen yıl" |
| `RangePlaceholder` | "gg.aa.yyyy – gg.aa.yyyy" |
| `RangePresets` | "Hazır aralıklar" |
| `RangeStart` | "başlangıç" |
| `RangeThisMonth` | "Bu ay" |
| `RangeThisQuarter` | "Bu çeyrek" |
| `RangeThisWeek` | "Bu hafta" |
| `RangeThisYear` | "Bu yıl" |
| `RangeYesterday` | "Dün" |
| `RatingName` | Derecelendirme kontrolünün erişilebilirlik adı. "Puan" |
| `RecentGroup` | "Son kullanılanlar" |
| `RecordsFormat` | {0}: kayıt sayısı. "{0:N0} kayıt" |
| `RecordsSuffix` | "kayıt" |
| `Redo` | Yinele düğmesi ve menü metni. "Yinele" |
| `RedoFormat` | Yinele ipucu: {0} = adımın adı. "Yinele: {0}" |
| `Refresh` | "Yenile" |
| `Remove` | "Kaldır" |
| `ReportAlign` | Rapor: hizala. "Hizala" |
| `ReportAlignBottom` | Rapor hizalama: alt. "Alt" |
| `ReportAlignBottoms` | Rapor: alt kenarları hizala. "Alt kenarları hizala" |
| `ReportAlignCenter` | Rapor hizalama: orta. "Orta" |
| `ReportAlignCenters` | Rapor: yatay ortaları hizala. "Ortaları hizala" |
| `ReportAlignLeft` | Rapor hizalama: sol. "Sol" |
| `ReportAlignLefts` | Rapor: sol kenarları hizala. "Sol kenarları hizala" |
| `ReportAlignMiddle` | Rapor hizalama: dikey orta. "Orta" |
| `ReportAlignMiddles` | Rapor: dikey ortaları hizala. "Dikey ortaları hizala" |
| `ReportAlignRight` | Rapor hizalama: sağ. "Sağ" |
| `ReportAlignRights` | Rapor: sağ kenarları hizala. "Sağ kenarları hizala" |
| `ReportAlignTop` | Rapor hizalama: üst. "Üst" |
| `ReportAlignTops` | Rapor: üst kenarları hizala. "Üst kenarları hizala" |
| `ReportBandDetail` | Rapor bandı: ayrıntı. "Ayrıntı" |
| `ReportBandDetailHint` | Rapor bandı ipucu: ayrıntı. "her satır için" |
| `ReportBandDetailInfo` | Rapor bandı açıklaması: ayrıntı. "Her veri satırı için bir kez basılır." |
| `ReportBandEveryPage` | Rapor bandı ipucu: her sayfada. "her sayfada" |
| `ReportBandGroupFooter` | Rapor bandı: grup sonu. "Grup sonu" |
| `ReportBandGroupFooterInfo` | Rapor bandı açıklaması: grup sonu. "Her grubun sonunda: grup toplamları." |
| `ReportBandGroupHeader` | Rapor bandı: grup başı. "Grup başı" |
| `ReportBandGroupHeaderInfo` | Rapor bandı açıklaması: grup başı. "Her grubun başında: grup adı." |
| `ReportBandPageFooter` | Rapor bandı: sayfa altı. "Sayfa altı" |
| `ReportBandPageFooterInfo` | Rapor bandı açıklaması: sayfa altı. "Her sayfanın altında: sayfa no, nakli yekûn." |
| `ReportBandPageHeader` | Rapor bandı: sayfa üstü. "Sayfa üstü" |
| `ReportBandPageHeaderInfo` | Rapor bandı açıklaması: sayfa üstü. "Her sayfanın üstünde: kolon başlıkları, devreden toplam." |
| `ReportBandReportFooter` | Rapor bandı: rapor sonu. "Rapor sonu" |
| `ReportBandReportFooterInfo` | Rapor bandı açıklaması: rapor sonu. "Raporun sonunda bir kez: genel toplam, yazıyla tutar, imzalar." |
| `ReportBandReportHeader` | Rapor bandı: rapor başı. "Rapor başı" |
| `ReportBandReportHeaderInfo` | Rapor bandı açıklaması: rapor başı. "Raporun başında bir kez: logo, firma ve müşteri bilgileri." |
| `ReportBringToFront` | Rapor: öne getir. "Öne getir" |
| `ReportCarriedTotal` | Rapor: sayfa altı yürüyen toplam etiketi. "Nakli yekûn:" |
| `ReportChooseImage` | Rapor: resim seç. "Resim seç…" |
| `ReportColAmount` | Fatura şablonu kolonu: tutar. "Tutar" |
| `ReportColProduct` | Fatura şablonu kolonu: ürün. "Ürün / hizmet" |
| `ReportColQuantity` | Fatura şablonu kolonu: miktar. "Miktar" |
| `ReportColUnit` | Fatura şablonu kolonu: birim. "Birim" |
| `ReportColUnitPrice` | Fatura şablonu kolonu: birim fiyat. "Birim fiyat" |
| `ReportColVat` | Fatura şablonu kolonu: KDV. "KDV" |
| `ReportCopy` | Rapor: kopyala. "Kopyala" |
| `ReportCut` | Rapor: kes. "Kes" |
| `ReportDelete` | Rapor: sil. "Sil" |
| `ReportDesignerTitle` | Rapor tasarımcısı penceresinin başlığı. "Rapor tasarımcısı" |
| `ReportDiscardQuestion` | Rapor: kaydedilmemiş değişiklik sorusu. "Kaydedilmemiş değişiklikler kaybolacak. Devam edilsin mi?" |
| `ReportDistribute` | Rapor: yatay eşit dağıt. "Yatay eşit dağıt" |
| `ReportDuplicate` | Rapor: çoğalt. "Çoğalt" |
| `ReportEditText` | Rapor: metni yerinde düzenle. "Metni düzenle" |
| `ReportExpressionHint` | Rapor: ifade yardımı. "[Alan] · [Alan:N2] · {Sum:Alan} · {Count} · {Row} · {Page} / {Pages} · {Date} · {RunSum:Alan} · {Words:Sum:Alan}" |
| `ReportFieldHint` | Rapor araç ipucu: veri alanı. "Ayrıntı bandına bırakınca kolon başlığı sayfa üstüne de eklenir." |
| `ReportFieldNumberHint` | Rapor araç ipucu: sayısal veri alanı. "Ayrıntıya bırakınca değer, alt bantlara bırakınca toplam ({Sum}) olur." |
| `ReportFieldsHeader` | Rapor araç kutusu: veri alanları başlığı. "Veri alanları" |
| `ReportFileFilter` | Rapor dosyası aç/kaydet süzgeci. "Onda raporu (*.ondarpt)\|*.ondarpt\|Bütün dosyalar (*.*)\|*.*" |
| `ReportFitBand` | Rapor: bant yüksekliğini içeriğe sığdır. "Yüksekliği içeriğe sığdır" |
| `ReportGrandTotal` | Fatura şablonu: genel toplam. "Genel toplam" |
| `ReportGroupTotal` | Rapor: grup toplamı etiketi. "Grup toplamı" |
| `ReportHeaderFieldsHeader` | Rapor araç kutusu: başlık nesnesi alanları başlığı. "Başlık alanları" |
| `ReportHideBand` | Rapor: bandı gizle. "Bandı gizle" |
| `ReportImageFilter` | Rapor resmi seçme süzgeci. "Resimler (*.png;*.jpg;*.jpeg;*.bmp;*.gif)\|*.png;*.jpg;*.jpeg;*.bmp;*.gif" |
| `ReportImageInvalid` | Rapor resmi okunamazsa. "Bu dosya resim olarak okunamadı." |
| `ReportImageTooLarge` | Rapor resmi çok büyükse. "Resim 4 MB'tan büyük. Rapor dosyasına gömüleceği için daha küçük bir resim seçin." |
| `ReportInvoiceCustomer` | Fatura şablonu: müşteri başlığı. "SAYIN" |
| `ReportInvoiceDate` | Fatura şablonu: tarih. "Tarih" |
| `ReportInvoiceDue` | Fatura şablonu: vade. "Vade" |
| `ReportInvoiceNo` | Fatura şablonu: fatura no. "Fatura no" |
| `ReportInvoiceTaxNo` | Fatura şablonu: vergi no. "Vergi no" |
| `ReportInvoiceTaxOffice` | Fatura şablonu: vergi dairesi. "Vergi dairesi" |
| `ReportInvoiceTitle` | Fatura şablonu: başlık. "Fatura" |
| `ReportItemsSelectedFormat` | Rapor: çoklu seçim başlığı ({0} = sayı). "{0} öğe seçili" |
| `ReportLandscape` | Rapor: yatay sayfa. "Yatay" |
| `ReportLoadError` | Rapor dosyası okunamayınca. "Rapor dosyası okunamadı." |
| `ReportMarginBottom` | Rapor: alt kenar boşluğu. "Alt boşluk" |
| `ReportMarginLeft` | Rapor: sol kenar boşluğu. "Sol boşluk" |
| `ReportMarginRight` | Rapor: sağ kenar boşluğu. "Sağ boşluk" |
| `ReportMarginTop` | Rapor: üst kenar boşluğu. "Üst boşluk" |
| `ReportMultiEditHint` | Rapor: çoklu düzenleme ipucu. "Değişiklik seçili bütün öğelere uygulanır." |
| `ReportNew` | Rapor: yeni. "Yeni" |
| `ReportNewBlank` | Rapor: boş rapor. "Boş rapor" |
| `ReportNewInvoice` | Rapor: hazır fatura şablonu. "Fatura şablonu" |
| `ReportNoBands` | Rapor yüzeyinde bant yokken. "Görünür bant yok. Sağdaki rapor ayarlarından bantları açın." |
| `ReportNoMatches` | Rapor araç kutusu araması boşsa. "Eşleşen araç ya da alan yok." |
| `ReportNone` | Rapor: seçim yok. "(yok)" |
| `ReportOpen` | Rapor: aç. "Aç" |
| `ReportOrder` | Rapor: öne/arkaya menüsü. "Sıra" |
| `ReportPageFormat` | Rapor: sayfa numarası ifadesi. "Sayfa {Page} / {Pages}" |
| `ReportPaste` | Rapor: yapıştır. "Yapıştır" |
| `ReportPortrait` | Rapor: dikey sayfa. "Dikey" |
| `ReportPreview` | Rapor önizleme düğmesi. "Önizle" |
| `ReportPropAltBackColor` | Rapor özelliği: çift satır zemini. "Çift satır zemini" |
| `ReportPropBackColor` | Rapor özelliği: zemin. "Zemin" |
| `ReportPropBandHeight` | Rapor özelliği: bant yüksekliği. "Yükseklik (mm)" |
| `ReportPropBold` | Rapor özelliği: kalın. "Kalın" |
| `ReportPropBorderColor` | Rapor özelliği: kenarlık rengi. "Kenarlık rengi" |
| `ReportPropBorderWidth` | Rapor özelliği: kenarlık kalınlığı. "Kenarlık (mm)" |
| `ReportPropCanGrow` | Rapor özelliği: içeriğe göre uzasın. "İçeriğe göre uzasın" |
| `ReportPropFont` | Rapor özelliği: yazı tipi. "Yazı tipi" |
| `ReportPropFontSize` | Rapor özelliği: yazı boyutu. "Boyut (pt)" |
| `ReportPropForeColor` | Rapor özelliği: yazı rengi. "Yazı rengi" |
| `ReportPropFormat` | Rapor özelliği: biçim. "Biçim" |
| `ReportPropGroupField` | Rapor özelliği: gruplama alanı. "Gruplama alanı" |
| `ReportPropGroupPageBreak` | Rapor özelliği: grup sayfa sonu. "Her grup yeni sayfada" |
| `ReportPropHeight` | Rapor özelliği: yükseklik. "Yükseklik" |
| `ReportPropItalic` | Rapor özelliği: eğik. "Eğik" |
| `ReportPropLineColor` | Rapor özelliği: çizgi rengi. "Çizgi rengi" |
| `ReportPropLineWidth` | Rapor özelliği: çizgi kalınlığı. "Kalınlık (mm)" |
| `ReportPropName` | Rapor özelliği: ad. "Rapor adı" |
| `ReportPropRadius` | Rapor özelliği: köşe yuvarlaklığı. "Köşe (mm)" |
| `ReportPropSortDescending` | Rapor özelliği: azalan sıralama. "Büyükten küçüğe" |
| `ReportPropSortField` | Rapor özelliği: sıralama alanı. "Sıralama alanı" |
| `ReportPropStretch` | Rapor özelliği: resmi uzat. "Kutuyu doldur (oranı boz)" |
| `ReportPropText` | Rapor özelliği: metin. "Metin" |
| `ReportPropUnderline` | Rapor özelliği: altı çizili. "Altı çizili" |
| `ReportPropWidth` | Rapor özelliği: genişlik. "Genişlik" |
| `ReportPropWordWrap` | Rapor özelliği: satır kaydır. "Satır kaydır" |
| `ReportRemoveImage` | Rapor: resmi kaldır. "Resmi kaldır" |
| `ReportReportHint` | Rapor ayarları alt başlığı. "Öğe seçili değil: sayfa ve rapor ayarları." |
| `ReportSameHeight` | Rapor: aynı yükseklik. "Aynı yükseklik" |
| `ReportSameWidth` | Rapor: aynı genişlik. "Aynı genişlik" |
| `ReportSampleCompany` | Fatura şablonu: örnek firma adı. "Örnek Ticaret A.Ş." |
| `ReportSampleCompanyAddress` | Fatura şablonu: örnek firma adresi. "Atatürk Cad. No: 1, Merkez · 0212 000 00 00" |
| `ReportSave` | Rapor: kaydet. "Kaydet" |
| `ReportSaveAs` | Rapor: farklı kaydet. "Farklı kaydet" |
| `ReportSaved` | Rapor kaydedilince bildirim. "Rapor kaydedildi." |
| `ReportSearchFields` | Rapor araç kutusu arama ipucu. "Araç ya da alan ara" |
| `ReportSectionBand` | Rapor özellik bölümü: bant. "Bant" |
| `ReportSectionBands` | Rapor özellik bölümü: bantlar. "Bantlar" |
| `ReportSectionContent` | Rapor özellik bölümü: içerik. "İçerik" |
| `ReportSectionFill` | Rapor özellik bölümü: zemin ve kenarlık. "Zemin ve kenarlık" |
| `ReportSectionFont` | Rapor özellik bölümü: yazı. "Yazı biçimi" |
| `ReportSectionGroupSort` | Rapor özellik bölümü: gruplama. "Gruplama ve sıralama" |
| `ReportSectionImage` | Rapor özellik bölümü: resim. "Resim" |
| `ReportSectionLine` | Rapor özellik bölümü: çizgi. "Çizgi" |
| `ReportSectionPage` | Rapor özellik bölümü: sayfa. "Sayfa" |
| `ReportSectionPosition` | Rapor özellik bölümü: konum. "Konum ve boyut (mm)" |
| `ReportSectionReport` | Rapor özellik bölümü: rapor. "Rapor" |
| `ReportSendToBack` | Rapor: arkaya gönder. "Arkaya gönder" |
| `ReportSignDeliveredBy` | Fatura şablonu: teslim eden. "Teslim eden" |
| `ReportSignReceivedBy` | Fatura şablonu: teslim alan. "Teslim alan" |
| `ReportSpecialHeader` | Rapor araç kutusu: özel alanlar başlığı. "Özel alanlar" |
| `ReportSubtotal` | Fatura şablonu: ara toplam. "Ara toplam" |
| `ReportToolBox` | Rapor öğesi: kutu. "Kutu" |
| `ReportToolCount` | Rapor özel alanı: kayıt sayısı. "Kayıt sayısı" |
| `ReportToolDate` | Rapor özel alanı: tarih. "Tarih" |
| `ReportToolImage` | Rapor öğesi: resim. "Resim" |
| `ReportToolImageHint` | Rapor araç ipucu: resim. "Logo ya da kaşe; rapor dosyasına gömülür." |
| `ReportToolLine` | Rapor öğesi: çizgi. "Çizgi" |
| `ReportToolPageNumber` | Rapor özel alanı: sayfa no. "Sayfa no" |
| `ReportToolRowNumber` | Rapor özel alanı: sıra no. "Sıra no" |
| `ReportToolRowNumberHint` | Rapor araç ipucu: sıra no. "Ayrıntı bandında 1, 2, 3…" |
| `ReportToolText` | Rapor öğesi: metin. "Metin" |
| `ReportToolTextHint` | Rapor araç ipucu: metin. "Çift tıklayıp yazın; [Alan] ve {Sum:Alan} ifadeleri kullanılabilir." |
| `ReportToolWords` | Rapor özel alanı: yazıyla tutar. "Yazıyla tutar" |
| `ReportToolWordsHint` | Rapor araç ipucu: yazıyla tutar. "Toplamı yazıyla yazar: "Yalnız bin iki yüz Türk lirası…"" |
| `ReportToolsHeader` | Rapor araç kutusu: araçlar başlığı. "Araçlar" |
| `ReportUndoAdd` | Rapor geri alma adı: ekle. "Öğe ekle" |
| `ReportUndoBandHeight` | Rapor geri alma adı: bant yüksekliği. "Bant yüksekliği" |
| `ReportUndoDelete` | Rapor geri alma adı: sil. "Sil" |
| `ReportUndoDuplicate` | Rapor geri alma adı: çoğalt. "Çoğalt" |
| `ReportUndoMove` | Rapor geri alma adı: taşı. "Taşı" |
| `ReportUndoPaste` | Rapor geri alma adı: yapıştır. "Yapıştır" |
| `ReportUndoProperty` | Rapor geri alma adı: özellik. "Özellik" |
| `ReportUndoResize` | Rapor geri alma adı: boyutlandır. "Boyutlandır" |
| `ReportUndoText` | Rapor geri alma adı: metin. "Metin" |
| `ReportUntitled` | Rapor: adı boş raporun önizleme başlığı. "Adsız rapor" |
| `ReportVatTotal` | Fatura şablonu: KDV toplamı. "KDV" |
| `ReportWordsCurrency` | Yazıyla tutar: ana para birimi. "Türk lirası" |
| `ReportWordsMinus` | Yazıyla tutar: eksi. "eksi" |
| `ReportWordsPrefix` | Yazıyla tutarın başı. "Yalnız" |
| `ReportWordsSubunit` | Yazıyla tutar: alt birim. "kuruş" |
| `ReportWordsZero` | Yazıyla tutar: sıfır. "sıfır" |
| `ReportZoom` | Rapor: yakınlaştırma. "Yakınlaştırma" |
| `ReportZoomFit` | Rapor: genişliğe sığdır. "Genişliğe sığdır" |
| `Required` | "Bu alan zorunludur." |
| `Retry` | "Tekrar dene" |
| `RewindAddedFormat` | Kayıt ekleme. {0} = kayıt. "{0} eklendi" |
| `RewindBackToNow` | Bugüne dönen düğme ve menü öğesi. "Şimdiye dön" |
| `RewindBlank` | Boş değerin yazılışı. "(boş)" |
| `RewindCellFormat` | Geçmişteki hücrenin ipucu. {0} = o anki değer, {1} = bugünkü değer. "O an: {0} Şimdi: {1}" |
| `RewindCellNext` | Menü: hücrenin sonraki değişikliği. "Bu hücrenin sonraki değişikliği" |
| `RewindCellPrevious` | Menü: hücrenin önceki değişikliği. "Bu hücrenin önceki değişikliği" |
| `RewindChangedByFormat` | İpucunda, değeri sonradan değiştiren. {0} = zaman ve kişi. "Değiştiren: {0}" |
| `RewindCountFormat` | Günlükteki değişiklik sayısı. {0} = sayı. "{0} değişiklik" |
| `RewindEmpty` | Günlük boşken. "Henüz değişiklik kaydı yok" |
| `RewindName` | Geçmiş çubuğunun erişilebilirlik adı. "Tablo geçmişi" |
| `RewindNext` | Sonraki değişiklik düğmesi. "Sonraki değişiklik" |
| `RewindNow` | Çubuğun sağ ucu ve bugünkü hâl. "Şimdi" |
| `RewindPrevious` | Önceki değişiklik düğmesi. "Önceki değişiklik" |
| `RewindRemovedFormat` | Kayıt silme. {0} = kayıt. "{0} silindi" |
| `RewindRestoreFormat` | Menü: hücreyi o anki değerine döndürür. {0} = değer. "Bu değeri geri getir: {0}" |
| `RewindServerMode` | Tablo sunucu kipindeyken. "Sunucu kipinde geçmiş gösterilemez" |
| `RewindUpdatedFormat` | Alan değişikliği. {0} = kayıt, {1} = alan, {2} = eski değer, {3} = yeni değer. "{0} · {1}: {2} → {3}" |
| `RichAlignCenter` | Ortala düğmesinin ipucu. "Ortala" |
| `RichAlignLeft` | Sola hizala düğmesinin ipucu. "Sola hizala" |
| `RichAlignRight` | Sağa hizala düğmesinin ipucu. "Sağa hizala" |
| `RichBold` | Kalın düğmesinin ipucu. "Kalın (Ctrl+B)" |
| `RichBullet` | Madde işareti düğmesinin ipucu. "Madde işaretli liste" |
| `RichEditorName` | Zengin metin düzenleyicisi: ekran okuyucu adı. "Zengin metin düzenleyici" |
| `RichFontLarger` | Yazıyı büyüt düğmesinin ipucu. "Yazıyı büyüt" |
| `RichFontSmaller` | Yazıyı küçült düğmesinin ipucu. "Yazıyı küçült" |
| `RichItalic` | İtalik düğmesinin ipucu. "İtalik (Ctrl+I)" |
| `RichRedo` | Yinele düğmesinin ipucu. "Yinele (Ctrl+Y)" |
| `RichStrikeout` | Üstü çizili düğmesinin ipucu. "Üstü çizili" |
| `RichTextColor` | Yazı rengi seçicisinin ipucu. "Yazı rengi" |
| `RichUnderline` | Altı çizili düğmesinin ipucu. "Altı çizili (Ctrl+U)" |
| `RichUndo` | Geri al düğmesinin ipucu. "Geri al (Ctrl+Z)" |
| `RowReorderBlocked` | "Sıralama, filtre veya arama açıkken satırlar yeniden sıralanamaz." |
| `Save` | "Kaydet" |
| `SaveFailed` | "Kaydedilemedi" |
| `SchedulerAllDay` | "Tüm gün" |
| `SchedulerCalendar` | "Takvim" |
| `SchedulerDayView` | "Gün" |
| `SchedulerEmptyHint` | "Eklemek için boş bir zaman aralığını sürükleyerek seçin." |
| `SchedulerEmptyTitle` | "Bu dönemde randevu yok" |
| `SchedulerMonthView` | "Ay" |
| `SchedulerMoreFormat` | "+{0} daha" |
| `SchedulerNext` | "Sonraki" |
| `SchedulerPrevious` | "Önceki" |
| `SchedulerResourceHeader` | "Kaynaklar" |
| `SchedulerTimelineView` | "Kaynak" |
| `SchedulerUnassigned` | "Atanmamış" |
| `SchedulerWeekView` | "Hafta" |
| `Search` | "Ara" |
| `SearchPlaceholder` | "Ara…" |
| `Searching` | Uzaktan aramalı OndaLookup/OndaComboBox: sonuç beklenirken listede görünen yazı. "Aranıyor…" |
| `SelectFiles` | "Dosya seç" |
| `SelectPlaceholder` | "Seçin" |
| `Send` | "Gönder" |
| `ServerLoadFailed` | Sunucu modu: sağlayıcı hata verince grid'de görünen başlık. "Veriler yüklenemedi" |
| `ServerLoadingPage` | Sunucu modu: sayfa beklenirken alt bilgide kayıt sayısının yanına eklenen yazı. "sayfa yükleniyor…" |
| `ServerRetry` | Sunucu modu: hata satırındaki yeniden deneme düğmesi. "Yeniden dene" |
| `ServerRowLoading` | Sunucu modu: ekran okuyucu için yüklenmemiş satırın adı. "Satır yükleniyor" |
| `Settings` | "Ayarlar" |
| `SheetName` | "Sayfa1" |
| `ShellBack` | Ayrıntı sayfasındaki geri düğmesinin ipucu ve ekran okuyucu adı. "Geri (Alt+Sol)" |
| `ShellCommandsGroup` | Komut paletinde kabuk komutlarının grubu. "Komutlar" |
| `ShellPagesGroup` | Komut paletinde sayfaların grubu. "Sayfalar" |
| `SignatureEmptyState` | İmza alanı boşken ekran okuyucuya bildirilen değer (ve salt okunur boş alanın yazısı). "İmzalanmadı" |
| `SignatureHint` | İmza alanı boşken ortada görünen ipucu. "Buraya imzalayın" |
| `SignatureName` | İmza alanının ekran okuyucu adı. "İmza alanı" |
| `SignatureRequired` | Zorunlu imza alanı boş bırakılınca gösterilen hata. "Lütfen imzalayın." |
| `SignatureSignedState` | İmza atılmışken ekran okuyucuya bildirilen değer. "İmzalandı" |
| `SplitButtonMore` | Bölünmüş düğme: ok düğmesinin ipucu ve ekran okuyucu adı. "Diğer seçenekler" |
| `Splitter` | "Ayraç" |
| `StampDoneFormat` | Kaşe basıldı. {0} = kaşe. "{0} kaşesi basıldı." |
| `StampLoadFailed` | Kaşeler okunamadı. "Kaşeler okunamadı." |
| `StampMenuFormat` | Kaşe menüsünün başlığı. {0} = kayıt. "Kaşe: {0}" |
| `StampMoreFormat` | Tabloda sığmayan kaşelerin sayısı. {0} = sayı. "+{0}" |
| `StampNoneAllowed` | Kullanıcının bu kayda basabileceği kaşe yok. "Bu kayda basabileceğiniz bir kaşe yok." |
| `StampNothing` | İmleç kaşe basılabilecek bir kayıtta değil. "Kaşe basmak için bir kaydın üstüne gelin." |
| `StampPlaceHint` | Kaşe taşınırken tuşları hatırlatan satır. "Tıkla ya da Enter: bas  ·  Esc: vazgeç" |
| `StampReadFormat` | Kaşenin okunuşu (ipucu ve ekran okuyucu). {0} = kaşe, {1} = basan ve tarih. "{0} kaşesi: {1}" |
| `StampRefusedFormat` | Program kaşeye izin vermedi, nedenini de söylemedi. {0} = kaşe. "{0} kaşesi bu kayda basılamaz." |
| `StampRemoveFormat` | Basılmış kaşeyi kaldıran menü satırı. {0} = kaşe, {1} = basan ve tarih. "Kaldır: {0} ({1})" |
| `StampRemovedFormat` | Kaşe kaldırıldı. {0} = kaşe. "{0} kaşesi kaldırıldı." |
| `StampSaveFailed` | Kaşe saklanamadı. "Kaşe kaydedilemedi, yeniden deneyin." |
| `StampThereFormat` | Basılmış, kullanıcının kaldıramadığı kaşenin menü satırı. {0} = kaşe, {1} = basan ve tarih. "{0} ({1})" |
| `StampUnsaved` | Kayıt henüz anahtar almadı. "Kaşe basmak için önce kaydı kaydedin." |
| `StatCardDeltaText` | Gösterge kartı: değişim yüzdesinin yanındaki açıklama. "geçen aya göre" |
| `StatusFlowCurrent` | Durum akışı: süren adımın durum metni. "Sürüyor" |
| `StatusFlowDone` | Durum akışı: tamamlanan adımın durum metni. "Tamamlandı" |
| `StatusFlowFailed` | Durum akışı: hata veren adımın durum metni. "Başarısız" |
| `StatusFlowName` | Durum akışı: ekran okuyucular için kontrol adı. "İş akışı" |
| `StatusFlowPending` | Durum akışı: sırası gelmemiş adımın durum metni. "Bekliyor" |
| `StatusFlowSkipped` | Durum akışı: atlanan adımın durum metni. "Atlandı" |
| `StepAnnouncementFormat` | Ekran okuyucunun okuduğu adım metni: {0} sıra, {1} toplam, {2} adım adı. "Adım {0} / {1}: {2}" |
| `StickyAdd` | Alana bir not daha ekleyen düğme. "Not ekle" |
| `StickyDone` | Notu kaldıran düğme. "Tamam" |
| `StickyDoneHint` | Notu kaldıran düğmenin ipucu. "İş bitti, not herkesten kalkar" |
| `StickyEdit` | Notu değiştiren düğme. "Düzenle" |
| `StickyEditFormat` | Değiştirilen notun başlığı. {0} = alan. "{0}: notu düzenle" |
| `StickyForever` | Not kaldırılana kadar durur. "Süresiz" |
| `StickyKeys` | Not yazarken tuşları hatırlatan satır. "Enter kaydeder, Shift+Enter yeni satır" |
| `StickyLoadFailed` | Notlar okunamadı. "Notlar okunamadı." |
| `StickyMonth` | Not bir ay durur. "1 ay" |
| `StickyMoreFormat` | Sığmayan notlar. {0} = sayı. "{0} not daha" |
| `StickyNewFormat` | Yeni notun başlığı. {0} = alan. "{0}: yeni not" |
| `StickyNone` | Pencerede not yok. "Bu pencerede not yok." |
| `StickyNothing` | İmleç not bırakılabilecek bir yerde değil. "Not bırakmak için bir kaydın alanına gelin." |
| `StickyReadFormat` | Notun ekran okuyucudaki adı. {0} = alan, {1} = metin, {2} = yazan ve zaman. "{0} notu: {1} ({2})" |
| `StickyRemoved` | Not kaldırıldı. "Not kaldırıldı." |
| `StickySaveFailed` | Not saklanamadı. "Not kaydedilemedi, yeniden deneyin." |
| `StickyTabFormat` | Notu olan sekmenin ekran okuyucudaki eki. {0} = sayı. "{0} not" |
| `StickyTextName` | Not kutusunun adı (ekran okuyucu). "Not" |
| `StickyTomorrow` | Not yarın akşama kadar durur. "Yarın" |
| `StickyUnsaved` | Kayıt henüz anahtar almadı. "Not bırakmak için önce kaydı kaydedin." |
| `StickyUntilFormat` | Notun son günü. {0} = tarih. "{0} gününe kadar" |
| `StickyUntilName` | Süre seçiminin adı (ekran okuyucu). "Not ne zamana kadar dursun" |
| `StickyWeek` | Not bir hafta durur. "1 hafta" |
| `Success` | "Başarılı" |
| `SupportedFiles` | "Desteklenen dosyalar" |
| `TagBoxCreateFormat` | {0}: yazılan metin. "“{0}” oluştur" |
| `TagBoxEnterKey` | Öneri listesindeki Enter tuşu ipucu. "Enter" |
| `TagBoxInputName` | "Etiket ekle" |
| `TagBoxListName` | "Etiketler" |
| `TagBoxMaxReachedFormat` | {0}: en fazla etiket sayısı. "En fazla {0} etiket eklenebilir" |
| `TagBoxNoMatch` | "Eşleşen etiket yok" |
| `TagBoxPlaceholder` | "Etiket ekle…" |
| `TagBoxRemove` | "Kaldır" |
| `ThemeContrastLow` | Tema düzenleyici: düşük kontrast uyarısı; {0} = ölçülen oran. "Düşük kontrast ({0}:1) — en az 4,5:1 önerilir" |
| `ThemeCopied` | JSON panoya kopyalanınca. "Tema JSON'u panoya kopyalandı" |
| `ThemeFileFilter` | Tema dosyası aç/kaydet penceresinin süzgeci. "Onda teması (*.json)\|*.json" |
| `ThemeLoadFailed` | Dosya geçerli bir tema değilse. "Dosya geçerli bir Onda teması değil" |
| `ThemeSaved` | Tema dosyaya yazılınca. "Tema dosyaya kaydedildi" |
| `TimePlaceholder` | "ss:dd" |
| `TimeRangeFormat` | {0}: en erken, {1}: en geç saat. "Saat {0} ile {1} arasında olmalı" |
| `TimelineDateFormat` | Yıl göstermeyen tarih: {0} gün, {1} ay adı. "{0} {1}" |
| `TimelineDateYearFormat` | Yıllı tarih: {0} gün, {1} ay adı, {2} yıl. "{0} {1} {2}" |
| `TimelineEmptyText` | "Bu kayıtla ilgili işlemler gerçekleştikçe burada sıralanır." |
| `TimelineEmptyTitle` | "Henüz etkinlik yok" |
| `TimelineFullDateFormat` | İpucundaki tam tarih: {0} gün, {1} ay adı, {2} yıl, {3} gün adı, {4} saat. "{0} {1} {2} {3}, {4}" |
| `TimelineHoursAgoFormat` | {0}: saat. "{0} sa önce" |
| `TimelineJustNow` | "şimdi" |
| `TimelineLess` | "Daha az göster" |
| `TimelineListName` | "Etkinlik akışı" |
| `TimelineMinutesAgoFormat` | {0}: dakika. "{0} dk önce" |
| `TimelineMore` | "Devamını göster" |
| `TimelineToday` | "Bugün" |
| `TimelineTodayAtFormat` | {0}: saat (örn. 14:20). "bugün {0}" |
| `TimelineYesterday` | "Dün" |
| `TimelineYesterdayAtFormat` | {0}: saat (örn. 14:20). "dün {0}" |
| `ToastOverflowFormat` | {0}: gizlenen bildirim sayısı. "+{0} bildirim" |
| `ToastOverflowHint` | "Kapatmak için tıklayın" |
| `Today` | "Bugün" |
| `ToggleTheme` | "Açık / koyu tema" |
| `Total` | "Toplam" |
| `TourBack` | Ürün turu: önceki adıma dönen düğme. "Geri" |
| `TourFinish` | Ürün turu: son adımdaki bitirme düğmesi. "Bitir" |
| `TourName` | Ürün turu: ekran okuyucular için pencere adı. "Ürün turu" |
| `TourNext` | Ürün turu: sonraki adıma geçen (birincil) düğme. "İleri" |
| `TourSkip` | Ürün turu: turu erken kapatan bağlantı. "Turu atla" |
| `TourStepFormat` | Ürün turu: ilerleme metni; {0} geçerli adım, {1} toplam adım. "{0} / {1}" |
| `TrailBlank` | Boş değerin yazılışı. "(boş)" |
| `TrailBlocked` | Yer, önde duran pencere kapanmadan açılamaz. "Önce öndeki pencereyi kapatın." |
| `TrailEmpty` | Dönülecek yer yokken gösterilen bildirim. "Henüz değiştirdiğiniz bir yer yok." |
| `TrailFilteredFormat` | Kayıt tablodaki filtre yüzünden görünmüyor. {0} = kayıt. "{0} şu anki filtrede görünmüyor." |
| `TrailGoneFormat` | Kayıt silinmiş ya da artık açılamıyor. {0} = kayıt. "{0} artık bulunamıyor." |
| `TrailHiddenFormat` | Alan var ama ekranda gösterilemiyor. {0} = alan. "{0} alanı şu an ekranda görünmüyor." |
| `TrailHintHeld` | Listenin alt satırı: kısayolun tuşları basılı tutulurken. "↑ ↓ seç  ·  Bırakınca gider" |
| `TrailHintOpen` | Listenin alt satırı: liste açık dururken. "↑ ↓ seç  ·  Enter: git  ·  Esc: kapat" |
| `TrailOff` | İşaretsiz onay kutusunun değeri. "Kapalı" |
| `TrailOn` | İşaretli onay kutusunun değeri. "Açık" |
| `TrailOpenFailed` | Kayıt açılırken hata oluştu (bildirim başlığı). "Kayıt açılamadı" |
| `TrailStay` | Listenin ilk satırı: hiçbir yere gitmeden kapatır. "Burada kal" |
| `TrailTitle` | Son yerler listesinin başlığı. "Nerede kalmıştım?" |
| `Undo` | "Geri al" |
| `UndoChangeFormat` | Bir alanın değişikliğinin adı: {0} = alanın başlığı (örn. "Ünvan değişikliği"). "{0} değişikliği" |
| `UndoFormat` | Geri al ipucu: {0} = adımın adı (örn. "Geri al: Ünvan değişikliği"). "Geri al: {0}" |
| `UndoHistoryEmpty` | Geri al/yinele geçmişi boşken gösterilen metin. "Henüz değişiklik yok" |
| `UndoRowMove` | Tablo satırının sürükleyerek taşınmasının adı. "Satır taşıma" |
| `UnsavedChanges` | "Kaydedilmemiş değişiklikler var. Çıkılsın mı?" |
| `Upload` | "Yükle" |
| `Value` | "Değer" |
| `Warning` | "Uyarı" |
| `WriteFailed` | "Değer yazılamadı" |
| `Yes` | "Evet" |

## Metotlar

| Metot | Açıklama |
|---|---|
| `English() → OndaStrings` *(statik)* | İngilizce metinlerin yeni bir kopyası. |
| `Format(string format, params object[] args) → string` *(statik)* | Biçim metnini o anki kültürle doldurur. |
| `GetCulture() → CultureInfo` | [`CultureName`](OndaStrings.md) karşılığı. Programın kültürü aynı dildeyse o kullanılır (ör. en-GB); böylece kullanıcının bölge ayarı korunur ama metinle tarih ayrı dillerde çıkmaz. |
| `ImportColumnName(int number) → string` | "Sütun N" adını üretir. |
| `Turkish() → OndaStrings` *(statik)* | Türkçe metinlerin yeni bir kopyası. |
| `UseTurkish()` *(statik)* | Metinleri, işletim sistemi dili ne olursa olsun Türkçeye alır (`Current = Turkish()` kısayolu). |
| `With(Action<OndaStrings> change) → OndaStrings` | Kopyayı değiştirip döner: `OndaStrings.Turkish().With(s => s.Save = "Kaydet ve kapat")`. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
