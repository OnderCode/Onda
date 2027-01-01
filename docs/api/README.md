# API başvurusu

Onda'nın açık çekirdeğindeki (MIT) her kontrol, bileşen ve yardımcı sınıfın bütün özellikleri, olayları ve metotları. Sayfalar koddaki XML belgelerinden `tools/Onda.DocGen` ile üretilir; nasıl kullanılacağını örneklerle anlatan bölümler için [kılavuza](../README.md) bakın.

```powershell
dotnet build src/Onda.WinForms -c Release
dotnet run --project tools/Onda.DocGen -c Release
```

## Kontroller (50)

| Tür | Açıklama |
|---|---|
| [OndaAccordion](OndaAccordion.md) | Açılır/kapanır bölümler: her bölüm bir kart; başlığa tıklayınca (Space/Enter) içerik yükseklik animasyonuyla açılır, ok döner. |
| [OndaAddressPicker](OndaAddressPicker.md) | Türkiye adres girişi: il (aramalı), ilçe (ile göre dolar), mahalle/semt, adres satırı ve posta kodu. |
| [OndaAvatar](OndaAvatar.md) | Kişi avatarı: baş harfler (Türkçe büyük harf), addan kararlı renk, isteğe bağlı fotoğraf ve durum noktası. |
| [OndaAvatarGroup](OndaAvatarGroup.md) | Üst üste binen avatarlar: sığmayan kişiler "+3" yuvarlağında toplanır. |
| [OndaBadge](OndaBadge.md) | Durum etiketi: yumuşak dolgulu hap, isteğe bağlı baş noktası (yanıp sönen), sayılı (bildirim) ve yalnız nokta biçimleri. |
| [OndaButton](OndaButton.md) | Modern buton: 8 görünüm, hazır işlem tipleri (Action), şekil, boyut, degrade, rozet, klavye kısayolu, dalga (ripple) efekti ve yükleniyor (Busy) durumu. |
| [OndaCalendar](OndaCalendar.md) | Türkçe, pazartesi başlangıçlı ay takvimi. |
| [OndaCalendarHeatmap](OndaCalendarHeatmap.md) | Yıllık yoğunluk takvimi (GitHub katkı grafiği tarzı): günlük satış, sipariş, devam ya da giriş sayısı gibi değerleri 5 seviyeli renk ölçeğiyle gösterir. |
| [OndaCard](OndaCard.md) | Başlıklı, yuvarlak köşeli kart. |
| [OndaCheckBox](OndaCheckBox.md) | Yuvarlak köşeli onay kutusu. |
| [OndaCodeEditor](OndaCodeEditor.md) | Sıfırdan çizilen kod düzenleyici: satır numaraları, sözdizimi renklendirme (SQL, JSON, C#, XML), geri al/yinele, otomatik girinti ve parantez kapatma, bul/değiştir (Ctrl+F / Ctrl+H), satıra git (Ctrl+G), otomatik tamamlama (Ctrl+Space) ve tanılar (dalgalı alt çizgi). |
| [OndaColorPicker](OndaColorPicker.md) | Renk seçici giriş alanı: kutuda renk örneği ve hex kodu (yazılabilir: #2563EB, 2563EB, #26E); açılır panelde doygunluk/parlaklık karesi, ton çubuğu, isteğe bağlı saydamlık ([`OndaColorPicker.AllowAlpha`](OndaColorPicker.md)), hex/RGB/HSL kutuları, hazır renkler, [`OndaColorPicker.CustomColors`](OndaColorPicker.md), son kullanılanlar ve ekrandan renk alan damlalık. |
| [OndaComboBox](OndaComboBox.md) | Yazılamayan, sadece seçilen açılır liste. |
| [OndaDatePicker](OndaDatePicker.md) | Türkçe takvimli tarih kutusu. |
| [OndaDateRangePicker](OndaDateRangePicker.md) | Tarih aralığı kutusu: "01.11.2026 – 30.11.2026". |
| [OndaEmptyState](OndaEmptyState.md) | Tasarlanmış boş durum: halelenmiş büyük ikon, başlık, açıklama ve isteğe bağlı birincil/ikincil düğme. |
| [OndaFileDrop](OndaFileDrop.md) | Sürükle-bırak dosya alanı: kesikli kenarlı bırakma bölgesi ve altında eklenen dosyaların listesi. |
| [OndaFormLayout](OndaFormLayout.md) | Form yerleşimi: etiket + alan çiftlerini elle hizalamadan düzgün bir form ekranı kurar (DevExpress LayoutControl'ün sade karşılığı). |
| [OndaGrid](OndaGrid.md) | Sanal çizimli veri tablosu: filtre satırı, çoklu kelime arama (vurgulu), sıralama, satır içi düzenleme ve değişiklik takibi, toplamlar, rozet/ilerleme/onay hücreleri, yumuşak kaydırma ve kolon boyutlandırma. |
| [OndaLabel](OndaLabel.md) | Temaya uyan yazı. Style ile başlık, alt yazı vb. |
| [OndaListView](OndaListView.md) | Hazır liste ekranı: başlık, arama kutusu, Yeni / Düzenle / Sil / Excel düğmeleri ve altında [`OndaGrid`](OndaGrid.md). |
| [OndaLookup](OndaLookup.md) | Aramalı, çok kolonlu açılır seçim kutusu. |
| [OndaMentionBox](OndaMentionBox.md) | Yorum/not kutusu: çok satırlı yazı alanı; `@` ile kişi, `#` ile kayıt önerisi (Türkçe katlamalı arama), seçilen etiket metinde çip olarak görünür ve tek parça silinir. |
| [OndaNotificationBell](OndaNotificationBell.md) | Bildirim zili: sağ üstte okunmamış sayısı rozeti ("9+"), yeni bildirim gelince sallanan zil, tıklayınca (ya da Enter/Boşluk/↓ ile) açılan bildirim paneli. |
| [OndaNumericUpDown](OndaNumericUpDown.md) | Sayı girişi: sağda ▲▼ düğmeleri (basılı tutunca hızlanır), ↑/↓ ±Increment, PageUp/PageDown ±Increment×10, fare tekerleği (odaktayken) ±Increment, Home/End = Minimum/Maximum. |
| [OndaPage](OndaPage.md) | Uygulama sayfası: başlık, alt başlık, sağ üstte işlem düğmeleri ve [`OndaPage.Content`](OndaPage.md) içerik alanı. |
| [OndaPanel](OndaPanel.md) | Titremesiz, temaya uyan düz kapsayıcı. |
| [OndaProgress](OndaProgress.md) | İlerleme göstergesi: çubuk ya da halka, belirsiz (indeterminate) animasyon, yüzde yazısı, değer değişince yumuşak geçiş ve durum renkleri. |
| [OndaRadio](OndaRadio.md) | Seçenek düğmesi. Aynı kapsayıcıda ve aynı GroupName'deki radiolardan yalnızca biri seçili olur. |
| [OndaRating](OndaRating.md) | Yıldız puanlama: yarım yıldız (isteğe bağlı), üzerine gelince önizleme, klavye (ok tuşları, Home/End, rakamlar) ve salt okunur mod. |
| [OndaRewind](OndaRewind.md) | Tablonun geçmişini gösteren zaman çubuğu. |
| [OndaRichTextEditor](OndaRichTextEditor.md) | Zengin metin düzenleyici: üstte araç çubuğu (kalın, italik, altı çizili, üstü çizili, yazı boyutu, yazı rengi, madde işareti, hizalama, geri al/yinele), altta `RichTextBox`. |
| [OndaSegmented](OndaSegmented.md) | Kayan göstergeli sekme/segment seçici. |
| [OndaSideMenu](OndaSideMenu.md) | ERP yan menüsü: marka alanı, gruplu menü, rozetler, kayarak daralma, kullanıcı kartı ve tek tıkla açık/koyu tema düğmesi. |
| [OndaSignaturePad](OndaSignaturePad.md) | İmza alanı (teslim fişi, servis formu, sözleşme onayı): fare/kalem hareketi zaman damgalı noktalar olarak toplanır, çizgi orta nokta Bezier tekniğiyle yumuşatılır, kalınlık hıza göre değişir (hızlı → ince, yavaş → kalın). |
| [OndaSkeleton](OndaSkeleton.md) | Yükleme iskeleti: içerik gelene kadar kartın/metnin yerini tutan, üstünden ışık süzülen gri şekiller. |
| [OndaSplitButton](OndaSplitButton.md) | Bölünmüş düğme: solda ana eylem, sağdaki ok ile açılan menü ("Kaydet ▾ → Kaydet ve kapat / Kaydet ve yeni"). |
| [OndaSplitContainer](OndaSplitContainer.md) | Ayraç ve daraltma düğmesi olan iki bölmeli kap (sol\|sağ ya da üst/alt). |
| [OndaStatusFlow](OndaStatusFlow.md) | İş akışı durum şeridi (Teklif → Onay → Sevk → Fatura → Kapandı): her adımda ikon, ad ve tarih/kişi alt yazısı; durumlar Tamamlandı / Sürüyor / Bekliyor / Atlandı / Başarısız. |
| [OndaSwitch](OndaSwitch.md) | Animasyonlu açma/kapama anahtarı (toggle switch). |
| [OndaTabPage](OndaTabPage.md) | Sekme sayfası: [`OndaTabs`](OndaTabs.md) içine eklenir, alanı sekme şeridinin altını doldurur. |
| [OndaTabs](OndaTabs.md) | Sekmeli kap: üstte çizilen sekme şeridi (kayan Primary çizgi, rozet, kapatma düğmesi, taşınca kaydırma okları), altında seçili sayfa. |
| [OndaTagBox](OndaTagBox.md) | Etiket / çip girişi (Linear, Notion tarzı): çipler satır satır sarılır, yazdıkça öneri listesi açılır, Enter ya da virgül yeni etiket oluşturur, çipler sürüklenerek yeniden sıralanır. |
| [OndaTextBox](OndaTextBox.md) | Akıllı giriş kutusu: türe göre (TCKN, VKN, IBAN, telefon, e-posta, tutar…) tuş filtresi, otomatik biçimlendirme ve doğrulama. |
| [OndaTimePicker](OndaTimePicker.md) | Saat girişi. Hızlı yazım: "9" → 09:00, "930" → 09:30, "9:5" → 09:05, "21.15" → 21:15. |
| [OndaTimeline](OndaTimeline.md) | Etkinlik akışı: dikey çizgi üzerinde renkli düğümler, güne göre gruplama başlıkları ("Bugün", "Dün", "12 Kasım"), göreli zaman ("3 dk önce", "dün 14:20"), 3 satırdan uzun açıklamada "devamı" bağlantısı ve işlemi yapan kişi. |
| [OndaToolbar](OndaToolbar.md) | ERP düğme şeridi: düz (ghost) düğmeler, ayırıcı, sağa yaslı boşluk, açılır menülü düğme. |
| [OndaTreeView](OndaTreeView.md) | Sanal çizimli ağaç: aç/kapa okları, onay kutuları (üç durumlu), Türkçe duyarsız arama ve vurgulama, ince kaydırma çubuğu, tam klavye desteği. |
| [OndaWizard](OndaWizard.md) | Adım adım sihirbaz: üstte numaralı adım göstergesi (tamamlanan onay işareti, aktif vurgulu, gelecek soluk), ortada o adımın paneli, altta Geri / İleri / Bitir. |
| [OndaWizardStep](OndaWizardStep.md) | Sihirbaz adımı: kendi içeriğini barındıran panel. |

## Pencereler (4)

| Tür | Açıklama |
|---|---|
| [OndaEditForm\<T>](OndaEditForm.md) | Hazır kayıt düzenleme penceresi: alanlar nesne özelliklerine `Bind` ile bağlanır, değişiklik takip edilir, Kaydet'te doğrulanır ve değerler nesneye yazılır. |
| [OndaForm](OndaForm.md) | Kenarlıksız modern pencere: kendi başlık çubuğu, küçült/büyüt/kapat düğmeleri, gölge, kenardan boyutlandırma ve tema desteği. |
| [OndaPrintPreview](OndaPrintPreview.md) | Baskı önizleme penceresi: gri zemin üzerinde gölgeli A4 sayfalar, solda sayfa küçük resimleri, üstte araç çubuğu (Yazdır, PDF olarak kaydet, Dikey/Yatay, yakınlaştırma, sayfa gezinme). |
| [OndaShell](OndaShell.md) | Uygulama kabuğu: yan menü, sayfalar, geri/ileri geçmişi, kısayollar ve komut paleti (Ctrl+K). |

## Bileşenler (3)

| Tür | Açıklama |
|---|---|
| [OndaPeek](OndaPeek.md) | Tabloda Boşluk tuşuna basılı tutunca seçili kaydı kart olarak gösterir, bırakınca kapatır; form açmadan bakmak içindir. |
| [OndaPostcard](OndaPostcard.md) | Tabloda seçili kayıtları telefonda okunabilen bir resme çevirir: Ctrl+Shift+C önizlemeyi açar, Enter resmi panoya kopyalar, Ctrl+S PNG olarak kaydeder. |
| [OndaTour](OndaTour.md) | Uygulama içi ürün turu: yeni kullanıcıya ekranı adım adım tanıtır. |

## Statik yardımcılar (15)

| Tür | Açıklama |
|---|---|
| [OndaActions](OndaActions.md) | — |
| [OndaFind](OndaFind.md) | Pencerede arama: Ctrl+F sağ üstte küçük bir çubuk açar; alan adlarında, değerlerde, düğme ve onay kutusu yazılarında, tablo başlıklarında ve hücrelerinde arar. |
| [OndaIcons](OndaIcons.md) | Sık kullanılan simgeler (Segoe Fluent Icons / Segoe MDL2 Assets karakterleri). |
| [OndaImportDialog](OndaImportDialog.md) | CSV / Excel içe aktarma penceresi: dosya seç ya da sürükle, Excel'de sayfa seç, ilk 50 satırı önizle, her sütunu hedef özelliğe eşle (başlıklara göre otomatik önerilir), hatalı satırları kırmızı gör ve aktar. |
| [OndaLink](OndaLink.md) | Kayıt bağlantısı: Ctrl+Shift+L imlecin bulunduğu kaydın ve alanın bağlantısını panoya koyar. |
| [OndaMessageBox](OndaMessageBox.md) | Temalı mesaj kutusu. `if (OndaMessageBox.Ask(this, "Silinsin mi?")) ...` |
| [OndaPersist](OndaPersist.md) | Kullanıcının arayüz tercihlerini kendiliğinden saklayıp geri yükler: pencere konumu/boyutu, grid düzeni (kolon sırası, genişlik, sıralama), bölücü konumu ve seçili sekme. |
| [OndaStamp](OndaStamp.md) | Kaşe: Ctrl+Shift+D ile kayda "ONAYLANDI" gibi bir kaşe basılır. |
| [OndaSticky](OndaSticky.md) | Yapışkan not: Shift+F2 bulunulan alana not bırakır ("öğleden önce arama"). |
| [OndaTheme](OndaTheme.md) | Onda tema motoru. `OndaTheme.Apply(OndaThemeMode.Dark, Color.Purple)` ile açık olan bütün ekranlar anında yeni temaya geçer. |
| [OndaToast](OndaToast.md) | Ekranın sağ altında beliren, odak çalmayan bildirimler. |
| [OndaTooltip](OndaTooltip.md) | Modern ipucu: koyu yuvarlak balon, küçük ok, ~500 ms bekleme sonrası fade; isteğe bağlı başlık, açıklama ve kısayol. |
| [OndaTrail](OndaTrail.md) | Son değiştirilen alanlara tek tuşla döner: doğru pencere, doğru kayıt, doğru alan. |
| [OndaUndo](OndaUndo.md) | Form genelinde geri al / yinele: [`OndaUndo.Attach`](OndaUndo.md) kökün altındaki Onda giriş kontrollerinin değişikliklerini bir [`OndaUndoStack`](OndaUndoStack.md)'e yazar; Ctrl+Z, Ctrl+Y ve Ctrl+Shift+Z formun her yerinde çalışır. |
| [OndaValidate](OndaValidate.md) | Türkiye'ye özgü doğrulamalar (TCKN, VKN, IBAN, telefon) ve form geneli doğrulama. |

## Modeller ve yardımcı türler (52)

| Tür | Açıklama |
|---|---|
| [OndaAccordionSection](OndaAccordionSection.md) | Açılır/kapanır bölüm: [`OndaAccordion`](OndaAccordion.md) içine eklenir. |
| [OndaApp](OndaApp.md) | Uygulamanın açılışı: kültür, tek kopya denetimi, açılış ekranı, beklenmeyen hata penceresi ve günlüğü, temanın ve pencere konumunun hatırlanması. |
| [OndaAvatarItem](OndaAvatarItem.md) | Avatar grubundaki bir kişi. |
| [OndaCodeMarker](OndaCodeMarker.md) | Kod düzenleyicide altı dalgalı çizilen tanı. |
| [OndaCommand](OndaCommand.md) | Komut paletindeki tek bir komut (sayfa, kayıt, eylem…). |
| [OndaCommandPalette](OndaCommandPalette.md) | Ctrl+K komut paleti: sahibin üstünde açılan, yazdıkça süzen, klavyeyle kullanılan arama penceresi. |
| [OndaCompletionContext](OndaCompletionContext.md) | Otomatik tamamlama sağlayıcısına verilen durum. |
| [OndaCompletionItem](OndaCompletionItem.md) | Otomatik tamamlama listesindeki bir öneri. |
| [OndaContainerDesigner](OndaContainerDesigner.md) | Onda kapsayıcıları (kart, panel) için tasarımcı: içine kontrol bırakılabilir, akıllı etiket ve koyu önizleme. |
| [OndaContextMenu](OndaContextMenu.md) | Web uygulamalarındaki gibi sağ tık / düğme menüsü: ikon, kısayol metni, başlık, onay işareti, alt menü, tehlikeli öğe, açılış animasyonu ve tam klavye kullanımı (↑↓ → ← Enter Esc, harfle atlama). |
| [OndaContextMenuItem](OndaContextMenuItem.md) | Bağlam menüsü öğesi: normal, ayırıcı, başlık, onaylı, alt menülü ya da tehlikeli. |
| [OndaControlDesigner](OndaControlDesigner.md) | Onda kontrollerinin varsayılan tasarımcısı: akıllı etiket, simge listesi, yazı tabanı hizalaması. |
| [OndaDataClassConverter](OndaDataClassConverter.md) | "Veri sınıfı" listesi: projedeki veri sınıflarını adlarıyla sunar. |
| [OndaDrawer](OndaDrawer.md) | Kayan yan panel (detay çekmecesi): sahip formun kenarından kayarak açılır, arkası kararır, dışarı tıklama ya da Esc kapatır. |
| [OndaFormDivider](OndaFormDivider.md) | Ayırıcı çizgi ya da boşluk ([`OndaFormLayout.AddSeparator`](OndaFormLayout.md), [`OndaFormLayout.AddSpacer`](OndaFormLayout.md)). |
| [OndaFormEntry](OndaFormEntry.md) | [`OndaFormLayout`](OndaFormLayout.md) içindeki bir satır öğesinin ortak tabanı (alan, grup, satır, ayırıcı). |
| [OndaFormGroup](OndaFormGroup.md) | Başlıklı grup: ince çizgi + başlık. |
| [OndaFormItem](OndaFormItem.md) | Etiket + editör çifti. |
| [OndaFormLayoutDesigner](OndaFormLayoutDesigner.md) | [`OndaFormLayout`](OndaFormLayout.md) tasarımcısı: içine bırakılan her kontrol etiketli bir form alanı olur (etiket, yayılma, zorunluluk Özellikler penceresinde "LayoutLabel on ..." olarak görünür); projedeki bir sınıftan bütün alanlar BindingSource bağlamalarıyla birlikte tek tıkla üretilir. |
| [OndaFormRow](OndaFormRow.md) | Tam genişlikli kontrol satırı ([`OndaFormLayout.AddRow`](OndaFormLayout.md), [`OndaFormLayout.AddButtons`](OndaFormLayout.md)). |
| [OndaFormatRule](OndaFormatRule.md) | Koşullu biçim kuralı. Örnek: `OndaFormatRule.LessThan(stokKolonu, 1, OndaFormatTone.Danger)`, `OndaFormatRule.Row(x => ((Urun)x).Pasif, OndaFormatTone.Muted)`. |
| [OndaGridColumn](OndaGridColumn.md) | OndaGrid kolonu. Tasarımcıda grid'in "Columns" özelliğinden ya da akıllı etiketten düzenlenir. |
| [OndaGridColumnConverter](OndaGridColumnConverter.md) | Grid kolonunu tasarımcı koduna "new OndaGridColumn()" + özellik atamaları olarak yazar. |
| [OndaGridDesigner](OndaGridDesigner.md) | [`OndaGrid`](OndaGrid.md) tasarımcısı: kolonlar Özellikler penceresinden ve akıllı etiketten düzenlenir, koda yazılır; projedeki bir sınıftan tek tıkla kolon üretilir; DataSource bir BindingSource'a bağlanınca kolonlar kendiliğinden gelir; tasarım yüzeyinde grid örnek satırlarla görünür (örnek veri koda yazılmaz). |
| [OndaIconConverter](OndaIconConverter.md) | Simge özelliklerini Özellikler penceresinde adla gösterir ve listeden seçtirir ("Save", "Delete"…). |
| [OndaInkPoint](OndaInkPoint.md) | Mürekkep noktası: mantıksal (96 DPI) koordinat ve vuruşun başından beri geçen milisaniye. |
| [OndaMention](OndaMention.md) | Metne eklenmiş bir etiket (@kişi, #kayıt): tetik karakteri, kayıt kimliği, görünen ad ve metindeki yeri. |
| [OndaMentionItem](OndaMentionItem.md) | Etiket önerisi: kişi ya da kayıt. |
| [OndaMenuItem](OndaMenuItem.md) | — |
| [OndaNotification](OndaNotification.md) | Tek bir bildirim: başlık, metin, tür, zaman, okundu durumu, gönderen ve isteğe bağlı eylem düğmesi. |
| [OndaNotificationCenter](OndaNotificationCenter.md) | Bildirim merkezi: bildirim verisi ve olayları. |
| [OndaPalette](OndaPalette.md) | Temanın renk paleti. Tüm Onda bileşenleri renklerini buradan alır. |
| [OndaPaletteItem](OndaPaletteItem.md) | Arama sonucu satırı: komut ve ekranda görünecek grup başlığı. |
| [OndaPeekCard](OndaPeekCard.md) | Kayıt kartının tanımı. |
| [OndaPeekCard\<T>](OndaPeekCard.md) | `T` türündeki kayıtların kartı: başlık, alt başlık, durum etiketi ve satırlar. |
| [OndaPrintColumn](OndaPrintColumn.md) | Yazdırılacak tablonun bir kolonu. |
| [OndaPrintDocument](OndaPrintDocument.md) | Yazdırılabilir belge: başlık, üst/alt bilgi ve akıcı API ile eklenen bloklar (başlık, paragraf, bilgi kutusu, tablo, resim, imza çizgileri). |
| [OndaPrintTable](OndaPrintTable.md) | Yazdırılacak tablo: kolonlar, satırlar ve isteğe bağlı toplam satırı. |
| [OndaShellEntry](OndaShellEntry.md) | Kabuktaki bir sayfanın kaydı: menü öğesi, kısayolu ve (ilk açılışta oluşturulan) sayfası. |
| [OndaSignatureStroke](OndaSignatureStroke.md) | Kalemi kaldırmadan çizilen tek bir çizgi (vuruş). |
| [OndaSmartTags](OndaSmartTags.md) | Onda kontrollerinin akıllı etiketi (sağ üstteki ok). |
| [OndaStatusStep](OndaStatusStep.md) | Durum akışı adımı: ad, alt yazı (tarih ya da kişi), ikon ve durum. |
| [OndaTag](OndaTag.md) | Bir etiket: metin, isteğe bağlı renk noktası ve kullanıcı verisi. |
| [OndaTimelineItem](OndaTimelineItem.md) | Etkinlik akışındaki tek kayıt (oluşturuldu, onaylandı, ödeme alındı…). |
| [OndaToolbarButton](OndaToolbarButton.md) | Düğme; [`OndaToolbarButton.DropDownItems`](OndaToolbarButton.md) doluysa tıklayınca açılır menü gösterir. |
| [OndaToolbarItem](OndaToolbarItem.md) | Araç çubuğu öğesinin tabanı. |
| [OndaToolbarSeparator](OndaToolbarSeparator.md) | Ayırıcı çizgi. |
| [OndaToolbarSpacer](OndaToolbarSpacer.md) | Kalan boşluğu dolduran öğe; sonrasındakiler sağa yaslanır. |
| [OndaTourStep](OndaTourStep.md) | Ürün turunun tek adımı: vurgulanacak kontrol ve balondaki anlatım. |
| [OndaTrailPlace](OndaTrailPlace.md) | Kullanıcının değiştirdiği bir yer: hangi kaydın hangi alanı. |
| [OndaTreeNode](OndaTreeNode.md) | Ağaç düğümü. Hesap planı, klasör, menü gibi hiyerarşilerde kullanılır. |
| [OndaUndoSession](OndaUndoSession.md) | [`OndaUndo.Attach`](OndaUndo.md) oturumu: izlenen kontroller, kısayol tuşları ve yığın. |

## Temel sınıflar (4)

| Tür | Açıklama |
|---|---|
| [OndaCheckableControl](OndaCheckableControl.md) | Switch, CheckBox ve Radio için ortak taban. |
| [OndaControl](OndaControl.md) | Tüm Onda kontrollerinin tabanı: çift tamponlu çizim, saydam arka plan, yumuşak hover animasyonu ve tema değişikliğini otomatik dinleme. |
| [OndaDropDownBase](OndaDropDownBase.md) | Açılır listeli giriş kontrollerinin tabanı (Lookup, ComboBox, DatePicker). |
| [OndaInputBase](OndaInputBase.md) | Tüm giriş kontrollerinin ortak gövdesi: başlık, kutu, ikon, temizle düğmesi, sağ ek (₺, gün…), açılır düğme yeri, ipucu/hata satırı ve doğrulama. |

## Onda.Core (arayüzden bağımsız) (54)

| Tür | Açıklama |
|---|---|
| [IOndaDataProvider\<T>](IOndaDataProvider.md) | Sunucu modu veri kaynağı: grid bütün kayıtları belleğe almaz, yalnız ekrandaki sayfaları bu arabirimden ister. |
| [IOndaMergeableUndoable](IOndaMergeableUndoable.md) | Ardışık benzer değişiklikleri tek adımda birleştirebilen komut (örn. |
| [IOndaStampStore](IOndaStampStore.md) | Kaşelerin durduğu yer. |
| [IOndaStickyStore](IOndaStickyStore.md) | Notların durduğu yer. Hazır olanı [`OndaStickyFolder`](OndaStickyFolder.md); notlar veritabanında dursun isterseniz bu üç yöntemi yazın. |
| [IOndaUndoable](IOndaUndoable.md) | Geri alınıp yinelenebilen tek bir değişiklik. |
| [OndaAddress](OndaAddress.md) | Türkiye adresi: il, ilçe, mahalle, cadde/sokak/numara ve posta kodu. |
| [OndaChange](OndaChange.md) | Bir kayıttaki tek değişiklik: ne zaman, hangi kayıt, hangi alan, eski ve yeni değer, kim. |
| [OndaChangeLog](OndaChangeLog.md) | Kayıtların değişiklik günlüğü: bir tablonun geçmişteki herhangi bir andaki hâlini hesaplar. |
| [OndaChangeLog\<T>](OndaChangeLog.md) | Belirli bir kayıt türünün değişiklik günlüğü. |
| [OndaColumnAttribute](OndaColumnAttribute.md) | Özelliğin üretilen tablo kolonunu ayarlar (`Configure(OndaGrid)`). |
| [OndaContrastIssue](OndaContrastIssue.md) | Bir kontrast uyarısı: hangi ön plan/zemin çifti, oran kaç. |
| [OndaCsv](OndaCsv.md) | RFC 4180 uyumlu CSV okuyucu ve yazıcı: tırnaklı alanlar, "" ile kaçış, satır içi yeni satır, ayraç (; , sekme \|) ve kodlama (UTF-8, BOM'lu UTF-8/UTF-16, Windows-1254) otomatik algılama. |
| [OndaDataPage\<T>](OndaDataPage.md) | Sağlayıcının döndüğü sayfa: satırlar, filtreden geçen toplam satır sayısı ve isteğe bağlı kolon toplamları. |
| [OndaDataQuery](OndaDataQuery.md) | Sunucu modunda bir sayfanın isteği: hangi satırlar ([`OndaDataQuery.Skip`](OndaDataQuery.md)/[`OndaDataQuery.Take`](OndaDataQuery.md)), hangi sırayla ([`OndaDataQuery.Sorts`](OndaDataQuery.md)), hangi kolon filtreleri ([`OndaDataQuery.Filters`](OndaDataQuery.md), grid filtre satırı sözdizimi: `>1000`, `100..500`, `<>0`, `ist*`) ve hangi arama metniyle ([`OndaDataQuery.Search`](OndaDataQuery.md), çok kelimeli). |
| [OndaDataView\<TItem, TColumn>](OndaDataView.md) | Grid'in arayüzden bağımsız veri motoru: kolon filtreleri (`>1000`, `ist`), çok kelimeli Türkçe arama, kararlı sıralama ve toplamlar. |
| [OndaDiagnostics](OndaDiagnostics.md) | Kütüphanenin yuttuğu ama bilinmesi gereken hatalar için tek çıkış: [`OndaDiagnostics.Error`](OndaDiagnostics.md) olayı ve `Trace` uyarısı. |
| [OndaFieldAttribute](OndaFieldAttribute.md) | Özelliğin üretilen formdaki alanını ayarlar. |
| [OndaFilter](OndaFilter.md) | Grid filtre satırı ifadelerinin çözümleyicisi. |
| [OndaFilterTerm](OndaFilterTerm.md) | Grid filtre satırı ifadesinin türe göre çözülmüş hâli. |
| [OndaFormAttribute](OndaFormAttribute.md) | Sınıftan derleme anında kayıt formu ve tablo kolonları üretir (Onda Source Generator, yansıma yok). |
| [OndaFormat](OndaFormat.md) | Türkçe sayı, para ve tarih biçimleri: ekranda, Excel'de ve raporda aynı görünür. |
| [OndaIgnoreAttribute](OndaIgnoreAttribute.md) | Özellik üretilen formda da tabloda da yer almaz. |
| [OndaImportConvert](OndaImportConvert.md) | İçe aktarma için değer çevirileri: Türkçe ("1.234,56") ve İngilizce ("1,234.56") sayı yazımı, tarih biçimleri, evet/hayır sözcükleri, sayı/tarih/GUID/enum hedefleri. |
| [OndaImportError](OndaImportError.md) | İçe aktarma sırasında bir satırdaki bir hücre için bulunan hata. |
| [OndaImportMapper\<T>](OndaImportMapper.md) | Tablo başlıklarını `T` özelliklerine eşler ve satırları nesneye çevirir. |
| [OndaImportProperty](OndaImportProperty.md) | Eşleştirilebilen bir hedef özellik. |
| [OndaImportResult\<T>](OndaImportResult.md) | Eşleştirme sonucu: aktarılabilen kayıtlar ve hatalar. |
| [OndaListDataProvider\<T>](OndaListDataProvider.md) | Bellekteki listeyi sunucu modu sağlayıcısı olarak sunar: filtre ([`OndaFilterTerm`](OndaFilterTerm.md)), arama ve sıralama [`OndaDataView`](OndaDataView.md) motoruyla yapılır, sonuç aynı sorgu biçimi için bir kez hesaplanıp sayfalar ondan kesilir. |
| [OndaMask](OndaMask.md) | Giriş maskesi motoru (arayüzden bağımsız). |
| [OndaNumberFilter](OndaNumberFilter.md) | Çözülmüş sayısal filtre ifadesi: `>1000` → (Greater, 1000). |
| [OndaPageCacheStats](OndaPageCacheStats.md) | Sayfa önbelleğinin anlık sayaçları (canlı gösterge ve testler için). |
| [OndaPageCache\<T>](OndaPageCache.md) | Sunucu modunun sayfa önbelleği: son [`OndaPageCache.Capacity`](OndaPageCache.md) sayfayı tutar (en eski kullanılan atılır), aynı sorgu biçimi için bir sayfayı ikinci kez istemez, aynı anda istenen sayfayı tek isteğe indirir, kaydırma yönünde bir sonraki sayfayı önceden ister, ekrandan çıkan sayfaların süren isteklerini `CancellationToken` ile iptal eder. |
| [OndaProvince](OndaProvince.md) | Bir il: plaka kodu (1..81) ve adı. |
| [OndaQueryValue\<TValue>](OndaQueryValue.md) | İfade ağacındaki parametre değerinin taşıyıcısı (EF Core alan erişimini SQL parametresi yapar). |
| [OndaQueryableDataProvider\<T>](OndaQueryableDataProvider.md) | `IQueryable` üzerinde sunucu modu sağlayıcısı: grid sorgusunu `Where`/`OrderBy`/`Skip`/`Take` ifade ağacına çevirir; EF Core, LINQ to DB gibi sağlayıcılar bunu doğrudan SQL'e dönüştürür. |
| [OndaRules](OndaRules.md) | Türkiye'ye özgü doğrulama ve normalleştirme kuralları: TCKN, VKN, IBAN, telefon, e-posta. |
| [OndaSettingsStore](OndaSettingsStore.md) | Uygulama ayar deposu: `%LOCALAPPDATA%\<Uygulama>\onda-settings.json` dosyasında anahtar/değer saklar. |
| [OndaSortField](OndaSortField.md) | Sorgunun tek sıralama ölçütü: kolon (özellik) adı ve yön. |
| [OndaStampFolder](OndaStampFolder.md) | Kaşeleri bir klasörde saklar; her kaşe ayrı dosyadır. |
| [OndaStampMark](OndaStampMark.md) | Bir kayda basılmış kaşe. |
| [OndaStickyFolder](OndaStickyFolder.md) | Notları bir klasörde saklar; her not ayrı dosyadır. |
| [OndaStickyNote](OndaStickyNote.md) | Bir kaydın bir alanına bırakılan yapışkan not. |
| [OndaStrings](OndaStrings.md) | Onda bileşenlerinin ekranda gösterdiği bütün metinler. |
| [OndaTable](OndaTable.md) | Tablo biçimli içe aktarma verisi: CSV ve Excel okuyucularının ortak sonucu. |
| [OndaText](OndaText.md) | Türkçe harf duyarsız arama: "ışık" yazınca "IŞIK", "Isik", "işık" bulunur. |
| [OndaThemeColor](OndaThemeColor.md) | Renk yardımcıları (arayüzden bağımsız): "#RRGGBB" okuma/yazma ve WCAG kontrastı. |
| [OndaThemePalette](OndaThemePalette.md) | Açık ya da koyu bir paletin 13 rengi (0xRRGGBB). |
| [OndaThemeTokens](OndaThemeTokens.md) | Tema belirteçleri: açık ve koyu palet, köşe yuvarlaklığı, yazı tipi ve yoğunluk. |
| [OndaTurkey](OndaTurkey.md) | Türkiye'nin idari yapısı: 81 il ve 973 ilçe (plaka sırasıyla), posta kodu kuralları. |
| [OndaUndoCommand](OndaUndoCommand.md) | Delege tabanlı basit komut: ad, geri al ve yinele eylemleri; isteğe bağlı birleştirme anahtarı. |
| [OndaUndoEntry](OndaUndoEntry.md) | Geçmiş listesindeki bir adım (demo geçmiş listesi ve araç ipuçları için). |
| [OndaUndoStack](OndaUndoStack.md) | Arayüzden bağımsız geri al / yinele yığını: komut ekleme, gruplama (tek adım), sınır, birleştirme penceresi ve "kaydedilmemiş değişiklik" işareti. |
| [OndaValues](OndaValues.md) | Grid değerleri için ortak karşılaştırma ve sayı çevirme kuralları (WinForms ve Blazor aynı kuralı kullanır). |
| [OndaXlsxReader](OndaXlsxReader.md) | .xlsx okuyucu (harici paket yok: yalnız System.IO.Compression ve System.Xml). |

[← Kılavuz ana sayfası](../README.md)
