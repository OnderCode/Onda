<p align="center"><img src="../assets/icon.png" width="80" alt="Onda"></p>

<h1 align="center">Onda kullanım kılavuzu</h1>

<p align="center">WinForms için modern, temalı, bağımlılıksız bileşen çatısı · sürüm 1.15</p>

> English: [Onda guide in English](en/README.md)

![Onda](images/tiles-acik.png)

Onda, iş yazılımı ekranlarını (cari, stok, fatura, servis, proje…) bugünün web uygulamaları kadar modern yapmanız için tasarlanmış bir bileşen çatısıdır. Standart WinForms kontrollerinin yerine geçer; tablo, giriş alanları, seçiciler, sekmeler, ağaç, yan panel, bildirimler ve tema motoru tek bir DLL içindedir.

- **Onda (MIT):** 50'den fazla bileşen; ticari programda da ücretsiz.
- **Onda Pro:** takvim, kanban, pivot tablo, sürüklenebilir pano, Gantt, grafikler ve rapor tasarımcısı.
- **.NET Framework 4.8, .NET 8, .NET 10** — aynı API.
- **Türkçe öncelikli:** TCKN, VKN, IBAN alanları, Türkçe duyarsız arama, Türkçe varsayılan metinler; İngilizce hazır.

## İçindekiler

| | Sayfa | İçerik |
|---|---|---|
| 1 | [Başlarken](baslarken.md) | Kurulum, ilk pencere, yan menülü uygulama kabuğu, tema, dil |
| 2 | [Tablo (OndaGrid)](tablo.md) | Veri bağlama, kolon türleri, filtre ve arama, düzenleme, toplamlar, ana-detay, satır sürükleme |
| 3 | [Liste ve form](liste-ve-form.md) | Hazır listele/düzenle ekranları (`OndaListView`, `OndaEditForm<T>`), form doğrulama |
| 4 | [Giriş alanları](girisler.md) | Akıllı metin kutusu, lookup, tarih/saat/sayı, etiket girişi, seçim kontrolleri, dosya bırakma, adres girişi (`OndaAddressPicker`), imza alanı (`OndaSignaturePad`), etiketlemeli yorum kutusu (`OndaMentionBox`), renk seçici (`OndaColorPicker`) |
| 5 | [Kabuk ve gezinme](kabuk-ve-gezinme.md) | Uygulama açılışı, kabuk ve sayfa (`OndaApp`, `OndaShell`, `OndaPage`), pencere, yan menü, kart, sekmeler, araç çubuğu, ağaç, sihirbaz, ayraç, açılır bölümler, yan panel, komut paleti, menü ve ipuçları, ürün turu (`OndaTour`), bildirim merkezi (`OndaNotificationBell`), son değiştirilen yere dönme (`OndaTrail`), pencerede arama (`OndaFind`), kayıt bağlantısı (`OndaLink`), alana yapışkan not (`OndaSticky`), kayda kaşe (`OndaStamp`) |
| 6 | [Geri bildirim](geri-bildirim.md) | Düğmeler, bildirimler, mesaj kutuları, iskelet, ilerleme, rozet, avatar, boş durum, zaman akışı, takvim ısı haritası (`OndaCalendarHeatmap`), iş akışı şeridi (`OndaStatusFlow`), bölünmüş düğme (`OndaSplitButton`), hareket |
| 7 | [Tema ve yerelleştirme](tema-ve-yerellestirme.md) | Tema motoru, renk paleti, dil metinleri, yüksek DPI, erişilebilirlik, kendi kontrolünü yazma |
| 8 | [Yazdırma ve önizleme](yazdirma.md) | Belge kurma (`OndaPrintDocument`, `OndaPrintTable`), tablodan yazdırma, baskı önizleme (`OndaPrintPreview`), PDF'e kaydetme |
| 8b | [İçe aktarma ve ayarlar](ice-aktarma.md) | CSV / Excel içe aktarma (`OndaImportDialog`, `OndaImportMapper<T>`), ayar deposu (`OndaSettingsStore`), pencere/grid düzenini saklama (`OndaPersist`), zengin metin (`OndaRichTextEditor`) |
| 8c | [Visual Studio tasarımcısı](tasarimci.md) | Akıllı etiketler, sınıftan kolon ve bağlı form üretimi, örnek satır önizlemesi, form yerleşimi özellikleri, şablonlar, Tasarım Stüdyosu |
| 9 | [Geliştirici araçları](gelistirici-araclari.md) | Milyonlarca satırlık sunucu modlu tablo, sınıftan form üreten kaynak üretici, geri al / yinele, tema dosyaları, kod düzenleyici (`OndaCodeEditor`) |
| 10 | [Onda Pro](pro.md) | Randevu takvimi, kanban, pivot, yönetici panosu, Gantt, grafikler, rapor tasarımcısı (`OndaReportDesigner`), gruplama ve Excel |
| 11 | [Karşılaştırma](karsilastirma.md) | Onda, büyük ticari paketler ve görünüm kütüphaneleri: hangisi ne zaman? |
| 12 | [API başvurusu](api/README.md) | Her bileşenin bütün özellikleri (tür, varsayılan değer), olayları, metotları ve enum değerleri; koddan üretilir |

## Bir bakışta

| Örnek uygulama | |
|---|---|
| ![Müşteriler](images/cust-acik.png) | ![Koyu tema](images/kanban-koyu.png) |
| Müşteri listesi: filtre satırı, rozetler, toplamlar | Koyu temada iş panosu (Onda Pro) |
| ![Ana-detay](images/invoices-acik.png) | ![Gantt](images/gantt-acik.png) |
| Faturalar ve kalemleri (ana-detay) | Proje çizelgesi (Onda Pro) |

## Demo uygulaması

Bütün bileşenleri canlı denemek için demo uygulamasını [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda) adresinden indirin ya da depodan çalıştırın:

```powershell
dotnet run --project samples/Onda.Demo -c Release
```

Demo kodu (`samples/Onda.Demo/Pages`) bu kılavuzdaki her bileşenin gerçekçi bir kullanımını içerir; kendi ekranlarınız için başlangıç noktası olarak kopyalayabilirsiniz.

## Destek ve katkı

- Hata bildirimi ve öneriler: [Onda sayfasındaki](https://ondercode.com/projeler/onda) yorum alanı
- Katkı kuralları: [CONTRIBUTING.md](../CONTRIBUTING.md)
- Sürüm notları: [CHANGELOG.md](../CHANGELOG.md)
