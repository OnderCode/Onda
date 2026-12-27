# Visual Studio tasarımcısında Onda

Onda kontrolleri Visual Studio'nun form tasarımcısında birinci sınıf çalışır: sürükleyip bırakırsınız, akıllı etiketten ayarlarsınız, kod `.Designer.cs`'e yazılır.

## Akıllı etiket

Bir Onda kontrolünü seçince sağ üst köşesinde küçük bir ok çıkar. Tıklayınca:

- kontrolün en çok kullanılan özellikleri (düğmede metin, tür, simge; girişte etiket, yardım metni, zorunluluk…),
- **Koyu temada göster**: tasarımcıdaki bütün Onda kontrollerini koyu temada çizer (koda yazılmaz),
- **Üst kapsayıcıyı doldur** / form yerleşimindeyse **yukarı/aşağı taşı**.

Simge özellikleri adla seçilen bir listeyle açılır ("Save", "Delete", "Search"…). Kodda aynı simgeler `OndaIcons` sabitleriyle kullanılır:

```csharp
btnKaydet.Icon = OndaIcons.Save;
```

## Grid: sınıftan kolon

1. Formdaki grid'in akıllı etiketini açın (grid bırakıldığında kendiliğinden açılır).
2. **Veri sınıfı** listesinden bir sınıf seçin (projede derlenmiş public sınıflar; liste boşsa projeyi bir kez derleyin).
3. **Sınıftan kolonları üret**.

Her özellik için bir kolon gelir: `decimal` tutar alanları (ad "Tutar", "Fiyat", "Bakiye", "Toplam"… içeriyorsa) para biçiminde, tarihler tarih, `bool` onay kutusu, sayılar sağa yaslı. Başlık `[DisplayName("…")]` / `[Display(Name = "…")]`'den, yoksa ad bölünerek ("MusteriAdi" → "Musteri Adi") verilir. İlk metin kolonu kalan genişliği doldurur.

Tasarım yüzeyinde grid **örnek satırlarla** görünür; bu satırlar koda yazılmaz. Kapatmak için akıllı etiketteki "Örnek satırlarla göster".

`DataSource`'u Özellikler penceresinden bir `BindingSource`'a bağlarsanız ve grid'de kolon yoksa kolonlar aynı kurallarla kendiliğinden oluşur. Kolonları elle düzenlemek için **Kolonları düzenle…** ya da Özellikler penceresindeki `Columns`.

## Form yerleşimi: sınıftan bağlı form

`OndaFormLayout`'a bırakılan her kontrol etiketli bir alan olur. Alanın ayarları kontrolün kendi Özellikler penceresinde, **Onda yerleşim** kategorisinde görünür:

| Özellik | Anlamı |
|---|---|
| `LayoutLabel on formLayout` | Alanın etiketi |
| `LayoutSpan on formLayout` | Kaç kolona yayılacağı (`Columns` > 1 iken) |
| `LayoutRequired on formLayout` | Zorunlu alan (etikette `*`) |
| `LayoutHint on formLayout` | Alanın altındaki açıklama |
| `LayoutOrder on formLayout` | Formdaki sıra |

Akıllı etiketteki **Sınıftan form alanlarını üret** seçili sınıfın her özelliği için uygun kontrolü ekler:

| Özellik türü | Kontrol | Bağlanan özellik |
|---|---|---|
| `string`, `Guid`, `enum` | `OndaTextBox` | `Text` |
| `int`, `long`… | `OndaNumericUpDown` (0 ondalık) | `Value` |
| `decimal`, `double` | `OndaNumericUpDown` (2 ondalık) | `Value` |
| `DateTime` | `OndaDatePicker` | `Value` |
| `TimeSpan` | `OndaTimePicker` | `Value` |
| `bool` | `OndaSwitch` | `Checked` |

**Alanları BindingSource ile bağla** açıksa formda o sınıfa bağlı bir `BindingSource` aranır, yoksa oluşturulur ve her alan ona bağlanır. Çalışırken tek satır yeter:

```csharp
musteriKaynak.DataSource = musteri;   // form alanları dolar, yazılanlar nesneye geri yazılır
```

Bütün üretimler tek adımda geri alınır (Ctrl+Z).

## Hizalama

Onda girişleri, etiketleri ve düğmeleri sürüklenirken yazı tabanı (baseline) hizalama çizgisi verir: bir etiketi bir giriş kutusunun yanına getirdiğinizde yazılar aynı çizgiye oturur.

## Şablonlar

```
dotnet new install C:\Onda\paketler\Onda.Templates.1.11.1.nupkg   # siteden indirilen zip'ten
dotnet new onda-form -n MusteriFormu        # kart + form yerleşimi + Kaydet/Vazgeç
dotnet new onda-listform -n MusteriListesi  # grid + düğmeler, async yükleme, düzen kalıcılığı
dotnet new onda-app -n Uygulamam            # yan menülü tam uygulama
```

Öğe şablonları Visual Studio'da **Yeni öğe ekle** penceresinde de görünür.

## Tasarım Stüdyosu

`samples/Onda.Studio` Visual Studio'nun kullandığı tasarım altyapısıyla (DesignSurface) çalışan küçük bir tasarımcıdır: soldan bileşen ekler, akıllı etiketleri dener, sağda Özellikler penceresini ve **Kod** sekmesinde Visual Studio'nun `.Designer.cs`'e yazacağı kodu canlı görürsünüz. "Örnek ekran" bir müşteri sınıfından bağlı formu ve kolonları tek tıkla kurar.

## Sınırlar

- .NET 8/10 projelerinde Visual Studio tasarımcısı ayrı bir süreçte çalışır. Akıllı etiketler, kolon düzenleyicisi ve genişletici özellikler bu süreçte de çalışacak şekilde yazıldı, ancak Visual Studio'nun kendi arayüzünde elle denenmesi önerilir; .NET Framework 4.8 projelerinde tasarımcı Visual Studio'nun içinde çalışır.
- Kolon ve alan üretimi yalnız basit türleri kullanır; koleksiyonlar ve iç içe sınıflar atlanır.
