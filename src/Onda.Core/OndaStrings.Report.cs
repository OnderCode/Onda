namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Rapor: adı boş raporun önizleme başlığı.</summary>
    public string ReportUntitled { get; set; } = "Adsız rapor";

    /// <summary>Rapor tasarımcısı penceresinin başlığı.</summary>
    public string ReportDesignerTitle { get; set; } = "Rapor tasarımcısı";

    /// <summary>Rapor dosyası okunamayınca.</summary>
    public string ReportLoadError { get; set; } = "Rapor dosyası okunamadı.";

    /// <summary>Rapor dosyası aç/kaydet süzgeci.</summary>
    public string ReportFileFilter { get; set; } = "Onda raporu (*.ondarpt)|*.ondarpt|Bütün dosyalar (*.*)|*.*";

    /// <summary>Rapor resmi seçme süzgeci.</summary>
    public string ReportImageFilter { get; set; } = "Resimler (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

    /// <summary>Rapor resmi çok büyükse.</summary>
    public string ReportImageTooLarge { get; set; } = "Resim 4 MB'tan büyük. Rapor dosyasına gömüleceği için daha küçük bir resim seçin.";

    /// <summary>Rapor resmi okunamazsa.</summary>
    public string ReportImageInvalid { get; set; } = "Bu dosya resim olarak okunamadı.";

    /// <summary>Rapor: kaydedilmemiş değişiklik sorusu.</summary>
    public string ReportDiscardQuestion { get; set; } = "Kaydedilmemiş değişiklikler kaybolacak. Devam edilsin mi?";

    /// <summary>Rapor kaydedilince bildirim.</summary>
    public string ReportSaved { get; set; } = "Rapor kaydedildi.";

    /// <summary>Rapor yüzeyinde bant yokken.</summary>
    public string ReportNoBands { get; set; } = "Görünür bant yok. Sağdaki rapor ayarlarından bantları açın.";

    /// <summary>Rapor araç kutusu araması boşsa.</summary>
    public string ReportNoMatches { get; set; } = "Eşleşen araç ya da alan yok.";

    /// <summary>Rapor araç kutusu arama ipucu.</summary>
    public string ReportSearchFields { get; set; } = "Araç ya da alan ara";

    /// <summary>Rapor önizleme düğmesi.</summary>
    public string ReportPreview { get; set; } = "Önizle";

    /// <summary>Rapor: yeni.</summary>
    public string ReportNew { get; set; } = "Yeni";

    /// <summary>Rapor: boş rapor.</summary>
    public string ReportNewBlank { get; set; } = "Boş rapor";

    /// <summary>Rapor: hazır fatura şablonu.</summary>
    public string ReportNewInvoice { get; set; } = "Fatura şablonu";

    /// <summary>Rapor: aç.</summary>
    public string ReportOpen { get; set; } = "Aç";

    /// <summary>Rapor: kaydet.</summary>
    public string ReportSave { get; set; } = "Kaydet";

    /// <summary>Rapor: farklı kaydet.</summary>
    public string ReportSaveAs { get; set; } = "Farklı kaydet";

    /// <summary>Rapor: kes.</summary>
    public string ReportCut { get; set; } = "Kes";

    /// <summary>Rapor: kopyala.</summary>
    public string ReportCopy { get; set; } = "Kopyala";

    /// <summary>Rapor: yapıştır.</summary>
    public string ReportPaste { get; set; } = "Yapıştır";

    /// <summary>Rapor: çoğalt.</summary>
    public string ReportDuplicate { get; set; } = "Çoğalt";

    /// <summary>Rapor: sil.</summary>
    public string ReportDelete { get; set; } = "Sil";

    /// <summary>Rapor: metni yerinde düzenle.</summary>
    public string ReportEditText { get; set; } = "Metni düzenle";

    /// <summary>Rapor: resim seç.</summary>
    public string ReportChooseImage { get; set; } = "Resim seç…";

    /// <summary>Rapor: resmi kaldır.</summary>
    public string ReportRemoveImage { get; set; } = "Resmi kaldır";

    /// <summary>Rapor: öne getir.</summary>
    public string ReportBringToFront { get; set; } = "Öne getir";

    /// <summary>Rapor: arkaya gönder.</summary>
    public string ReportSendToBack { get; set; } = "Arkaya gönder";

    /// <summary>Rapor: öne/arkaya menüsü.</summary>
    public string ReportOrder { get; set; } = "Sıra";

    /// <summary>Rapor: hizala.</summary>
    public string ReportAlign { get; set; } = "Hizala";

    /// <summary>Rapor: sol kenarları hizala.</summary>
    public string ReportAlignLefts { get; set; } = "Sol kenarları hizala";

    /// <summary>Rapor: yatay ortaları hizala.</summary>
    public string ReportAlignCenters { get; set; } = "Ortaları hizala";

    /// <summary>Rapor: sağ kenarları hizala.</summary>
    public string ReportAlignRights { get; set; } = "Sağ kenarları hizala";

    /// <summary>Rapor: üst kenarları hizala.</summary>
    public string ReportAlignTops { get; set; } = "Üst kenarları hizala";

    /// <summary>Rapor: dikey ortaları hizala.</summary>
    public string ReportAlignMiddles { get; set; } = "Dikey ortaları hizala";

    /// <summary>Rapor: alt kenarları hizala.</summary>
    public string ReportAlignBottoms { get; set; } = "Alt kenarları hizala";

    /// <summary>Rapor: aynı genişlik.</summary>
    public string ReportSameWidth { get; set; } = "Aynı genişlik";

    /// <summary>Rapor: aynı yükseklik.</summary>
    public string ReportSameHeight { get; set; } = "Aynı yükseklik";

    /// <summary>Rapor: yatay eşit dağıt.</summary>
    public string ReportDistribute { get; set; } = "Yatay eşit dağıt";

    /// <summary>Rapor: yakınlaştırma.</summary>
    public string ReportZoom { get; set; } = "Yakınlaştırma";

    /// <summary>Rapor: genişliğe sığdır.</summary>
    public string ReportZoomFit { get; set; } = "Genişliğe sığdır";

    /// <summary>Rapor: bant yüksekliğini içeriğe sığdır.</summary>
    public string ReportFitBand { get; set; } = "Yüksekliği içeriğe sığdır";

    /// <summary>Rapor: bandı gizle.</summary>
    public string ReportHideBand { get; set; } = "Bandı gizle";

    /// <summary>Rapor araç kutusu: araçlar başlığı.</summary>
    public string ReportToolsHeader { get; set; } = "Araçlar";

    /// <summary>Rapor araç kutusu: özel alanlar başlığı.</summary>
    public string ReportSpecialHeader { get; set; } = "Özel alanlar";

    /// <summary>Rapor araç kutusu: veri alanları başlığı.</summary>
    public string ReportFieldsHeader { get; set; } = "Veri alanları";

    /// <summary>Rapor araç kutusu: başlık nesnesi alanları başlığı.</summary>
    public string ReportHeaderFieldsHeader { get; set; } = "Başlık alanları";

    /// <summary>Rapor öğesi: metin.</summary>
    public string ReportToolText { get; set; } = "Metin";

    /// <summary>Rapor öğesi: çizgi.</summary>
    public string ReportToolLine { get; set; } = "Çizgi";

    /// <summary>Rapor öğesi: kutu.</summary>
    public string ReportToolBox { get; set; } = "Kutu";

    /// <summary>Rapor öğesi: resim.</summary>
    public string ReportToolImage { get; set; } = "Resim";

    /// <summary>Rapor araç ipucu: metin.</summary>
    public string ReportToolTextHint { get; set; } = "Çift tıklayıp yazın; [Alan] ve {Sum:Alan} ifadeleri kullanılabilir.";

    /// <summary>Rapor araç ipucu: resim.</summary>
    public string ReportToolImageHint { get; set; } = "Logo ya da kaşe; rapor dosyasına gömülür.";

    /// <summary>Rapor özel alanı: sayfa no.</summary>
    public string ReportToolPageNumber { get; set; } = "Sayfa no";

    /// <summary>Rapor özel alanı: tarih.</summary>
    public string ReportToolDate { get; set; } = "Tarih";

    /// <summary>Rapor özel alanı: sıra no.</summary>
    public string ReportToolRowNumber { get; set; } = "Sıra no";

    /// <summary>Rapor araç ipucu: sıra no.</summary>
    public string ReportToolRowNumberHint { get; set; } = "Ayrıntı bandında 1, 2, 3…";

    /// <summary>Rapor özel alanı: kayıt sayısı.</summary>
    public string ReportToolCount { get; set; } = "Kayıt sayısı";

    /// <summary>Rapor özel alanı: yazıyla tutar.</summary>
    public string ReportToolWords { get; set; } = "Yazıyla tutar";

    /// <summary>Rapor araç ipucu: yazıyla tutar.</summary>
    public string ReportToolWordsHint { get; set; } = "Toplamı yazıyla yazar: \"Yalnız bin iki yüz Türk lirası…\"";

    /// <summary>Rapor araç ipucu: veri alanı.</summary>
    public string ReportFieldHint { get; set; } = "Ayrıntı bandına bırakınca kolon başlığı sayfa üstüne de eklenir.";

    /// <summary>Rapor araç ipucu: sayısal veri alanı.</summary>
    public string ReportFieldNumberHint { get; set; } = "Ayrıntıya bırakınca değer, alt bantlara bırakınca toplam ({Sum}) olur.";

    /// <summary>Rapor bandı: rapor başı.</summary>
    public string ReportBandReportHeader { get; set; } = "Rapor başı";

    /// <summary>Rapor bandı: sayfa üstü.</summary>
    public string ReportBandPageHeader { get; set; } = "Sayfa üstü";

    /// <summary>Rapor bandı: grup başı.</summary>
    public string ReportBandGroupHeader { get; set; } = "Grup başı";

    /// <summary>Rapor bandı: ayrıntı.</summary>
    public string ReportBandDetail { get; set; } = "Ayrıntı";

    /// <summary>Rapor bandı: grup sonu.</summary>
    public string ReportBandGroupFooter { get; set; } = "Grup sonu";

    /// <summary>Rapor bandı: rapor sonu.</summary>
    public string ReportBandReportFooter { get; set; } = "Rapor sonu";

    /// <summary>Rapor bandı: sayfa altı.</summary>
    public string ReportBandPageFooter { get; set; } = "Sayfa altı";

    /// <summary>Rapor bandı ipucu: ayrıntı.</summary>
    public string ReportBandDetailHint { get; set; } = "her satır için";

    /// <summary>Rapor bandı ipucu: her sayfada.</summary>
    public string ReportBandEveryPage { get; set; } = "her sayfada";

    /// <summary>Rapor bandı açıklaması: rapor başı.</summary>
    public string ReportBandReportHeaderInfo { get; set; } = "Raporun başında bir kez: logo, firma ve müşteri bilgileri.";

    /// <summary>Rapor bandı açıklaması: sayfa üstü.</summary>
    public string ReportBandPageHeaderInfo { get; set; } = "Her sayfanın üstünde: kolon başlıkları, devreden toplam.";

    /// <summary>Rapor bandı açıklaması: grup başı.</summary>
    public string ReportBandGroupHeaderInfo { get; set; } = "Her grubun başında: grup adı.";

    /// <summary>Rapor bandı açıklaması: ayrıntı.</summary>
    public string ReportBandDetailInfo { get; set; } = "Her veri satırı için bir kez basılır.";

    /// <summary>Rapor bandı açıklaması: grup sonu.</summary>
    public string ReportBandGroupFooterInfo { get; set; } = "Her grubun sonunda: grup toplamları.";

    /// <summary>Rapor bandı açıklaması: rapor sonu.</summary>
    public string ReportBandReportFooterInfo { get; set; } = "Raporun sonunda bir kez: genel toplam, yazıyla tutar, imzalar.";

    /// <summary>Rapor bandı açıklaması: sayfa altı.</summary>
    public string ReportBandPageFooterInfo { get; set; } = "Her sayfanın altında: sayfa no, nakli yekûn.";

    /// <summary>Rapor: çoklu seçim başlığı ({0} = sayı).</summary>
    public string ReportItemsSelectedFormat { get; set; } = "{0} öğe seçili";

    /// <summary>Rapor: çoklu düzenleme ipucu.</summary>
    public string ReportMultiEditHint { get; set; } = "Değişiklik seçili bütün öğelere uygulanır.";

    /// <summary>Rapor ayarları alt başlığı.</summary>
    public string ReportReportHint { get; set; } = "Öğe seçili değil: sayfa ve rapor ayarları.";

    /// <summary>Rapor: ifade yardımı.</summary>
    public string ReportExpressionHint { get; set; } = "[Alan] · [Alan:N2] · {Sum:Alan} · {Count} · {Row} · {Page} / {Pages} · {Date} · {RunSum:Alan} · {Words:Sum:Alan}";

    /// <summary>Rapor özellik bölümü: içerik.</summary>
    public string ReportSectionContent { get; set; } = "İçerik";

    /// <summary>Rapor özellik bölümü: yazı.</summary>
    public string ReportSectionFont { get; set; } = "Yazı biçimi";

    /// <summary>Rapor özellik bölümü: çizgi.</summary>
    public string ReportSectionLine { get; set; } = "Çizgi";

    /// <summary>Rapor özellik bölümü: zemin ve kenarlık.</summary>
    public string ReportSectionFill { get; set; } = "Zemin ve kenarlık";

    /// <summary>Rapor özellik bölümü: resim.</summary>
    public string ReportSectionImage { get; set; } = "Resim";

    /// <summary>Rapor özellik bölümü: konum.</summary>
    public string ReportSectionPosition { get; set; } = "Konum ve boyut (mm)";

    /// <summary>Rapor özellik bölümü: bant.</summary>
    public string ReportSectionBand { get; set; } = "Bant";

    /// <summary>Rapor özellik bölümü: rapor.</summary>
    public string ReportSectionReport { get; set; } = "Rapor";

    /// <summary>Rapor özellik bölümü: sayfa.</summary>
    public string ReportSectionPage { get; set; } = "Sayfa";

    /// <summary>Rapor özellik bölümü: gruplama.</summary>
    public string ReportSectionGroupSort { get; set; } = "Gruplama ve sıralama";

    /// <summary>Rapor özellik bölümü: bantlar.</summary>
    public string ReportSectionBands { get; set; } = "Bantlar";

    /// <summary>Rapor özelliği: metin.</summary>
    public string ReportPropText { get; set; } = "Metin";

    /// <summary>Rapor özelliği: biçim.</summary>
    public string ReportPropFormat { get; set; } = "Biçim";

    /// <summary>Rapor özelliği: yazı tipi.</summary>
    public string ReportPropFont { get; set; } = "Yazı tipi";

    /// <summary>Rapor özelliği: yazı boyutu.</summary>
    public string ReportPropFontSize { get; set; } = "Boyut (pt)";

    /// <summary>Rapor özelliği: kalın.</summary>
    public string ReportPropBold { get; set; } = "Kalın";

    /// <summary>Rapor özelliği: eğik.</summary>
    public string ReportPropItalic { get; set; } = "Eğik";

    /// <summary>Rapor özelliği: altı çizili.</summary>
    public string ReportPropUnderline { get; set; } = "Altı çizili";

    /// <summary>Rapor özelliği: yazı rengi.</summary>
    public string ReportPropForeColor { get; set; } = "Yazı rengi";

    /// <summary>Rapor özelliği: zemin.</summary>
    public string ReportPropBackColor { get; set; } = "Zemin";

    /// <summary>Rapor özelliği: çift satır zemini.</summary>
    public string ReportPropAltBackColor { get; set; } = "Çift satır zemini";

    /// <summary>Rapor özelliği: kenarlık kalınlığı.</summary>
    public string ReportPropBorderWidth { get; set; } = "Kenarlık (mm)";

    /// <summary>Rapor özelliği: kenarlık rengi.</summary>
    public string ReportPropBorderColor { get; set; } = "Kenarlık rengi";

    /// <summary>Rapor özelliği: köşe yuvarlaklığı.</summary>
    public string ReportPropRadius { get; set; } = "Köşe (mm)";

    /// <summary>Rapor özelliği: satır kaydır.</summary>
    public string ReportPropWordWrap { get; set; } = "Satır kaydır";

    /// <summary>Rapor özelliği: içeriğe göre uzasın.</summary>
    public string ReportPropCanGrow { get; set; } = "İçeriğe göre uzasın";

    /// <summary>Rapor özelliği: çizgi rengi.</summary>
    public string ReportPropLineColor { get; set; } = "Çizgi rengi";

    /// <summary>Rapor özelliği: çizgi kalınlığı.</summary>
    public string ReportPropLineWidth { get; set; } = "Kalınlık (mm)";

    /// <summary>Rapor özelliği: resmi uzat.</summary>
    public string ReportPropStretch { get; set; } = "Kutuyu doldur (oranı boz)";

    /// <summary>Rapor özelliği: genişlik.</summary>
    public string ReportPropWidth { get; set; } = "Genişlik";

    /// <summary>Rapor özelliği: yükseklik.</summary>
    public string ReportPropHeight { get; set; } = "Yükseklik";

    /// <summary>Rapor özelliği: bant yüksekliği.</summary>
    public string ReportPropBandHeight { get; set; } = "Yükseklik (mm)";

    /// <summary>Rapor özelliği: ad.</summary>
    public string ReportPropName { get; set; } = "Rapor adı";

    /// <summary>Rapor özelliği: gruplama alanı.</summary>
    public string ReportPropGroupField { get; set; } = "Gruplama alanı";

    /// <summary>Rapor özelliği: grup sayfa sonu.</summary>
    public string ReportPropGroupPageBreak { get; set; } = "Her grup yeni sayfada";

    /// <summary>Rapor özelliği: sıralama alanı.</summary>
    public string ReportPropSortField { get; set; } = "Sıralama alanı";

    /// <summary>Rapor özelliği: azalan sıralama.</summary>
    public string ReportPropSortDescending { get; set; } = "Büyükten küçüğe";

    /// <summary>Rapor: dikey sayfa.</summary>
    public string ReportPortrait { get; set; } = "Dikey";

    /// <summary>Rapor: yatay sayfa.</summary>
    public string ReportLandscape { get; set; } = "Yatay";

    /// <summary>Rapor: sol kenar boşluğu.</summary>
    public string ReportMarginLeft { get; set; } = "Sol boşluk";

    /// <summary>Rapor: sağ kenar boşluğu.</summary>
    public string ReportMarginRight { get; set; } = "Sağ boşluk";

    /// <summary>Rapor: üst kenar boşluğu.</summary>
    public string ReportMarginTop { get; set; } = "Üst boşluk";

    /// <summary>Rapor: alt kenar boşluğu.</summary>
    public string ReportMarginBottom { get; set; } = "Alt boşluk";

    /// <summary>Rapor: seçim yok.</summary>
    public string ReportNone { get; set; } = "(yok)";

    /// <summary>Rapor hizalama: sol.</summary>
    public string ReportAlignLeft { get; set; } = "Sol";

    /// <summary>Rapor hizalama: orta.</summary>
    public string ReportAlignCenter { get; set; } = "Orta";

    /// <summary>Rapor hizalama: sağ.</summary>
    public string ReportAlignRight { get; set; } = "Sağ";

    /// <summary>Rapor hizalama: üst.</summary>
    public string ReportAlignTop { get; set; } = "Üst";

    /// <summary>Rapor hizalama: dikey orta.</summary>
    public string ReportAlignMiddle { get; set; } = "Orta";

    /// <summary>Rapor hizalama: alt.</summary>
    public string ReportAlignBottom { get; set; } = "Alt";

    /// <summary>Rapor geri alma adı: taşı.</summary>
    public string ReportUndoMove { get; set; } = "Taşı";

    /// <summary>Rapor geri alma adı: boyutlandır.</summary>
    public string ReportUndoResize { get; set; } = "Boyutlandır";

    /// <summary>Rapor geri alma adı: bant yüksekliği.</summary>
    public string ReportUndoBandHeight { get; set; } = "Bant yüksekliği";

    /// <summary>Rapor geri alma adı: metin.</summary>
    public string ReportUndoText { get; set; } = "Metin";

    /// <summary>Rapor geri alma adı: özellik.</summary>
    public string ReportUndoProperty { get; set; } = "Özellik";

    /// <summary>Rapor geri alma adı: ekle.</summary>
    public string ReportUndoAdd { get; set; } = "Öğe ekle";

    /// <summary>Rapor geri alma adı: sil.</summary>
    public string ReportUndoDelete { get; set; } = "Sil";

    /// <summary>Rapor geri alma adı: yapıştır.</summary>
    public string ReportUndoPaste { get; set; } = "Yapıştır";

    /// <summary>Rapor geri alma adı: çoğalt.</summary>
    public string ReportUndoDuplicate { get; set; } = "Çoğalt";

    /// <summary>Rapor: sayfa numarası ifadesi.</summary>
    public string ReportPageFormat { get; set; } = "Sayfa {Page} / {Pages}";

    /// <summary>Rapor: grup toplamı etiketi.</summary>
    public string ReportGroupTotal { get; set; } = "Grup toplamı";

    /// <summary>Rapor: sayfa altı yürüyen toplam etiketi.</summary>
    public string ReportCarriedTotal { get; set; } = "Nakli yekûn:";

    /// <summary>Yazıyla tutarın başı.</summary>
    public string ReportWordsPrefix { get; set; } = "Yalnız";

    /// <summary>Yazıyla tutar: eksi.</summary>
    public string ReportWordsMinus { get; set; } = "eksi";

    /// <summary>Yazıyla tutar: ana para birimi.</summary>
    public string ReportWordsCurrency { get; set; } = "Türk lirası";

    /// <summary>Yazıyla tutar: alt birim.</summary>
    public string ReportWordsSubunit { get; set; } = "kuruş";

    /// <summary>Yazıyla tutar: sıfır.</summary>
    public string ReportWordsZero { get; set; } = "sıfır";

    /// <summary>Fatura şablonu: başlık.</summary>
    public string ReportInvoiceTitle { get; set; } = "Fatura";

    /// <summary>Fatura şablonu: örnek firma adı.</summary>
    public string ReportSampleCompany { get; set; } = "Örnek Ticaret A.Ş.";

    /// <summary>Fatura şablonu: örnek firma adresi.</summary>
    public string ReportSampleCompanyAddress { get; set; } = "Atatürk Cad. No: 1, Merkez · 0212 000 00 00";

    /// <summary>Fatura şablonu: fatura no.</summary>
    public string ReportInvoiceNo { get; set; } = "Fatura no";

    /// <summary>Fatura şablonu: tarih.</summary>
    public string ReportInvoiceDate { get; set; } = "Tarih";

    /// <summary>Fatura şablonu: vade.</summary>
    public string ReportInvoiceDue { get; set; } = "Vade";

    /// <summary>Fatura şablonu: müşteri başlığı.</summary>
    public string ReportInvoiceCustomer { get; set; } = "SAYIN";

    /// <summary>Fatura şablonu: vergi dairesi.</summary>
    public string ReportInvoiceTaxOffice { get; set; } = "Vergi dairesi";

    /// <summary>Fatura şablonu: vergi no.</summary>
    public string ReportInvoiceTaxNo { get; set; } = "Vergi no";

    /// <summary>Fatura şablonu kolonu: ürün.</summary>
    public string ReportColProduct { get; set; } = "Ürün / hizmet";

    /// <summary>Fatura şablonu kolonu: miktar.</summary>
    public string ReportColQuantity { get; set; } = "Miktar";

    /// <summary>Fatura şablonu kolonu: birim.</summary>
    public string ReportColUnit { get; set; } = "Birim";

    /// <summary>Fatura şablonu kolonu: birim fiyat.</summary>
    public string ReportColUnitPrice { get; set; } = "Birim fiyat";

    /// <summary>Fatura şablonu kolonu: KDV.</summary>
    public string ReportColVat { get; set; } = "KDV";

    /// <summary>Fatura şablonu kolonu: tutar.</summary>
    public string ReportColAmount { get; set; } = "Tutar";

    /// <summary>Fatura şablonu: ara toplam.</summary>
    public string ReportSubtotal { get; set; } = "Ara toplam";

    /// <summary>Fatura şablonu: KDV toplamı.</summary>
    public string ReportVatTotal { get; set; } = "KDV";

    /// <summary>Fatura şablonu: genel toplam.</summary>
    public string ReportGrandTotal { get; set; } = "Genel toplam";

    /// <summary>Fatura şablonu: teslim eden.</summary>
    public string ReportSignDeliveredBy { get; set; } = "Teslim eden";

    /// <summary>Fatura şablonu: teslim alan.</summary>
    public string ReportSignReceivedBy { get; set; } = "Teslim alan";

    partial void EnglishReport()
    {
        ReportUntitled = "Untitled report";
        ReportDesignerTitle = "Report designer";
        ReportLoadError = "The report file could not be read.";
        ReportFileFilter = "Onda report (*.ondarpt)|*.ondarpt|All files (*.*)|*.*";
        ReportImageFilter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";
        ReportImageTooLarge = "The image is larger than 4 MB. It is embedded in the report file, so choose a smaller one.";
        ReportImageInvalid = "This file could not be read as an image.";
        ReportDiscardQuestion = "Unsaved changes will be lost. Continue?";
        ReportSaved = "Report saved.";
        ReportNoBands = "No visible bands. Turn bands on in the report settings on the right.";
        ReportNoMatches = "No matching tool or field.";
        ReportSearchFields = "Search tools and fields";
        ReportPreview = "Preview";
        ReportNew = "New";
        ReportNewBlank = "Blank report";
        ReportNewInvoice = "Invoice template";
        ReportOpen = "Open";
        ReportSave = "Save";
        ReportSaveAs = "Save as";
        ReportCut = "Cut";
        ReportCopy = "Copy";
        ReportPaste = "Paste";
        ReportDuplicate = "Duplicate";
        ReportDelete = "Delete";
        ReportEditText = "Edit text";
        ReportChooseImage = "Choose image…";
        ReportRemoveImage = "Remove image";
        ReportBringToFront = "Bring to front";
        ReportSendToBack = "Send to back";
        ReportOrder = "Order";
        ReportAlign = "Align";
        ReportAlignLefts = "Align left edges";
        ReportAlignCenters = "Align centres";
        ReportAlignRights = "Align right edges";
        ReportAlignTops = "Align top edges";
        ReportAlignMiddles = "Align middles";
        ReportAlignBottoms = "Align bottom edges";
        ReportSameWidth = "Same width";
        ReportSameHeight = "Same height";
        ReportDistribute = "Distribute horizontally";
        ReportZoom = "Zoom";
        ReportZoomFit = "Fit width";
        ReportFitBand = "Fit height to content";
        ReportHideBand = "Hide band";
        ReportToolsHeader = "Tools";
        ReportSpecialHeader = "Special fields";
        ReportFieldsHeader = "Data fields";
        ReportHeaderFieldsHeader = "Header fields";
        ReportToolText = "Text";
        ReportToolLine = "Line";
        ReportToolBox = "Box";
        ReportToolImage = "Image";
        ReportToolTextHint = "Double-click to type; [Field] and {Sum:Field} expressions work.";
        ReportToolImageHint = "Logo or stamp; embedded in the report file.";
        ReportToolPageNumber = "Page number";
        ReportToolDate = "Date";
        ReportToolRowNumber = "Row number";
        ReportToolRowNumberHint = "1, 2, 3… in the detail band";
        ReportToolCount = "Record count";
        ReportToolWords = "Amount in words";
        ReportToolWordsHint = "Writes the total in Turkish words: \"Yalnız bin iki yüz Türk lirası…\"";
        ReportFieldHint = "Dropping it on the detail band also adds a column title to the page header.";
        ReportFieldNumberHint = "Shows the value in the detail band and the total ({Sum}) in footer bands.";
        ReportBandReportHeader = "Report header";
        ReportBandPageHeader = "Page header";
        ReportBandGroupHeader = "Group header";
        ReportBandDetail = "Detail";
        ReportBandGroupFooter = "Group footer";
        ReportBandReportFooter = "Report footer";
        ReportBandPageFooter = "Page footer";
        ReportBandDetailHint = "for each row";
        ReportBandEveryPage = "on every page";
        ReportBandReportHeaderInfo = "Once at the start: logo, company and customer details.";
        ReportBandPageHeaderInfo = "Top of every page: column titles, brought-forward total.";
        ReportBandGroupHeaderInfo = "At the start of each group: the group name.";
        ReportBandDetailInfo = "Printed once for every data row.";
        ReportBandGroupFooterInfo = "At the end of each group: group totals.";
        ReportBandReportFooterInfo = "Once at the end: grand total, amount in words, signatures.";
        ReportBandPageFooterInfo = "Bottom of every page: page number, carried-forward total.";
        ReportItemsSelectedFormat = "{0} items selected";
        ReportMultiEditHint = "Changes apply to every selected item.";
        ReportReportHint = "Nothing selected: page and report settings.";
        ReportExpressionHint = "[Field] · [Field:N2] · {Sum:Field} · {Count} · {Row} · {Page} / {Pages} · {Date} · {RunSum:Field} · {Words:Sum:Field}";
        ReportSectionContent = "Content";
        ReportSectionFont = "Text style";
        ReportSectionLine = "Line";
        ReportSectionFill = "Fill and border";
        ReportSectionImage = "Image";
        ReportSectionPosition = "Position and size (mm)";
        ReportSectionBand = "Band";
        ReportSectionReport = "Report";
        ReportSectionPage = "Page";
        ReportSectionGroupSort = "Grouping and sorting";
        ReportSectionBands = "Bands";
        ReportPropText = "Text";
        ReportPropFormat = "Format";
        ReportPropFont = "Font";
        ReportPropFontSize = "Size (pt)";
        ReportPropBold = "Bold";
        ReportPropItalic = "Italic";
        ReportPropUnderline = "Underline";
        ReportPropForeColor = "Text colour";
        ReportPropBackColor = "Fill";
        ReportPropAltBackColor = "Alternate row fill";
        ReportPropBorderWidth = "Border (mm)";
        ReportPropBorderColor = "Border colour";
        ReportPropRadius = "Corner (mm)";
        ReportPropWordWrap = "Wrap text";
        ReportPropCanGrow = "Grow to fit";
        ReportPropLineColor = "Line colour";
        ReportPropLineWidth = "Width (mm)";
        ReportPropStretch = "Stretch to fill";
        ReportPropWidth = "Width";
        ReportPropHeight = "Height";
        ReportPropBandHeight = "Height (mm)";
        ReportPropName = "Report name";
        ReportPropGroupField = "Group by";
        ReportPropGroupPageBreak = "New page for each group";
        ReportPropSortField = "Sort by";
        ReportPropSortDescending = "Descending";
        ReportPortrait = "Portrait";
        ReportLandscape = "Landscape";
        ReportMarginLeft = "Left margin";
        ReportMarginRight = "Right margin";
        ReportMarginTop = "Top margin";
        ReportMarginBottom = "Bottom margin";
        ReportNone = "(none)";
        ReportAlignLeft = "Left";
        ReportAlignCenter = "Centre";
        ReportAlignRight = "Right";
        ReportAlignTop = "Top";
        ReportAlignMiddle = "Middle";
        ReportAlignBottom = "Bottom";
        ReportUndoMove = "Move";
        ReportUndoResize = "Resize";
        ReportUndoBandHeight = "Band height";
        ReportUndoText = "Text";
        ReportUndoProperty = "Property";
        ReportUndoAdd = "Add item";
        ReportUndoDelete = "Delete";
        ReportUndoPaste = "Paste";
        ReportUndoDuplicate = "Duplicate";
        ReportPageFormat = "Page {Page} of {Pages}";
        ReportGroupTotal = "Group total";
        ReportCarriedTotal = "Carried forward:";
        ReportInvoiceTitle = "Invoice";
        ReportSampleCompany = "Sample Trading Ltd.";
        ReportSampleCompanyAddress = "1 Main Street · +90 212 000 00 00";
        ReportInvoiceNo = "Invoice no";
        ReportInvoiceDate = "Date";
        ReportInvoiceDue = "Due";
        ReportInvoiceCustomer = "BILL TO";
        ReportInvoiceTaxOffice = "Tax office";
        ReportInvoiceTaxNo = "Tax no";
        ReportColProduct = "Product / service";
        ReportColQuantity = "Qty";
        ReportColUnit = "Unit";
        ReportColUnitPrice = "Unit price";
        ReportColVat = "VAT";
        ReportColAmount = "Amount";
        ReportSubtotal = "Subtotal";
        ReportVatTotal = "VAT";
        ReportGrandTotal = "Total";
        ReportSignDeliveredBy = "Delivered by";
        ReportSignReceivedBy = "Received by";
    }
}
