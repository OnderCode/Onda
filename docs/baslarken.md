# Başlarken

Bu sayfa Onda'yı bir WinForms projesine eklemeyi, ilk ekranı kurmayı ve temayı ayarlamayı anlatır. On dakikada, standart WinForms kontrolü kullanmayan modern bir pencereniz olur.

- [Gereksinimler](#gereksinimler)
- [Kurulum](#kurulum)
- [Hazır şablonla başlamak](#hazır-şablonla-başlamak)
- [İlk pencere](#ilk-pencere)
- [Uygulama kabuğu: yan menü ve sayfalar](#uygulama-kabuğu-yan-menü-ve-sayfalar)
- [Tema](#tema)
- [Dil](#dil)
- [Sonraki adımlar](#sonraki-adımlar)

## Gereksinimler

| | |
|---|---|
| Hedef çatı | .NET Framework 4.8, .NET 8 (`net8.0-windows`), .NET 10 (`net10.0-windows`) |
| İşletim sistemi | Windows 10 ve 11 (Windows 11'de yuvarlak köşeli pencere ve gölge) |
| Bağımlılık | Yok. Yalnız `Onda.WinForms.dll` ve `Onda.Core.dll` |
| Geliştirme ortamı | Visual Studio 2022 ya da `dotnet` CLI |

## Kurulum

Onda nuget.org'da değildir. [ondercode.com/projeler/onda](https://ondercode.com/projeler/onda) sayfasındaki `Onda-x.y.z.zip` dosyasını indirip bir klasöre açın (aşağıda `C:\Onda`). İçinde dört klasör vardır: `demo`, `kitaplik` (DLL'ler), `paketler` (`.nupkg` dosyaları) ve `kilavuz` (bu kılavuzun internetsiz okunan hâli; `index.html` ile açılır).

### Paketle (`dotnet` CLI ya da Visual Studio)

`paketler` klasörünü bir kez paket kaynağı olarak tanıtın, sonra her projede paketi ekleyin:

```powershell
dotnet nuget add source C:\Onda\paketler --name Onda
dotnet add package Onda.WinForms
```

`Onda.Core` paketi bağımlılık olarak kendiliğinden gelir. İnternet gerekmez.

### DLL ile (Visual Studio)

Zip'teki `kitaplik` klasöründe her hedef için ayrı klasör vardır: `net48`, `net8.0-windows`, `net10.0-windows`. Projenizin hedefine uyan klasördeki **iki** dosyayı birlikte kullanın: `Onda.WinForms.dll` ve `Onda.Core.dll`. Yanlarındaki `.xml` dosyaları IntelliSense açıklamalarıdır; aynı klasörde dururlarsa Visual Studio onları kendiliğinden bulur.

1. DLL'leri çözümünüzün içinde bir klasöre kopyalayın (ör. `lib\Onda`), böylece projeyle birlikte kaynak denetimine girer.
2. **Çözüm Gezgini → Bağımlılıklar** (.NET Framework projesinde **Başvurular**) **→ sağ tık → Proje Başvurusu Ekle… → Gözat** ile iki DLL'i seçin.
3. Projeyi bir kez derleyip formu tasarımcıda açın. .NET 8/10 projelerinde araç kutusu, başvurulardaki kontrolleri kendisi listeler. .NET Framework projesinde ya da kontroller görünmüyorsa: **Araç Kutusu → sağ tık → Sekme Ekle** ("Onda") **→ sekmede sağ tık → Öğeleri Seç… → Gözat** ile `Onda.WinForms.dll` dosyasını seçin.
4. Kontrolleri forma sürükleyin. Tasarımcı yalnız sizin değiştirdiğiniz özellikleri koda yazar. Temadan gelen yazı tipi ve renkler, varsayılan dil metinleri koda yazılmaz; bu yüzden uygulama koyu temada ya da İngilizce açıldığında da doğru görünür.

Proje dosyasında başvuru şöyle görünür:

```xml
<ItemGroup>
  <Reference Include="Onda.WinForms"><HintPath>..\lib\Onda\Onda.WinForms.dll</HintPath></Reference>
  <Reference Include="Onda.Core"><HintPath>..\lib\Onda\Onda.Core.dll</HintPath></Reference>
</ItemGroup>
```

> **Formun tabanı:** Formunuzu `Form` yerine `OndaForm`'dan türetirseniz pencere Windows 11 görünümlü başlık çubuğunu kendisi çizer. Bu başlık çubuğu formun istemci alanının üst kısmındadır (yaklaşık 42 piksel). Kontrolleri tasarımcıda bu şeridin altına yerleştirin ya da içeriği `Dock = Fill` bir `OndaPanel` içine koyun.

Onda Pro kullanıyorsanız yalnız `Onda.WinForms.dll` dosyasını Pro sürümüyle değiştirin; assembly adı aynıdır, kodunuz değişmez.

### Proje dosyası

Yeni bir .NET 10 projesi için en sade `csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Onda.WinForms" Version="1.16.0" />
  </ItemGroup>
</Project>
```

`ApplicationHighDpiMode` yüksek çözünürlüklü ekranlarda keskin görüntü için önerilir; Onda her kontrolü monitörün ölçeğine göre çizer (ayrıntı: [Tema ve yerelleştirme](tema-ve-yerellestirme.md)).

## Hazır şablonla başlamak

En hızlı yol `dotnet new` şablonudur. Tek komutla çalışan, düzenlenmeye hazır bir uygulama oluşturur:

```powershell
dotnet new install C:\Onda\paketler\Onda.Templates.1.16.0.nupkg
dotnet new onda-app -n StokTakip --Company "Önder Ticaret"
cd StokTakip
dotnet run
```

| Seçenek | Varsayılan | Açıklama |
|---|---|---|
| `--Framework` | `net10.0-windows` | `net8.0-windows` ya da `net48` (.NET Framework 4.8) |
| `--Company` | `Şirketim` | Yan menüde uygulama adının altında görünür |
| `--OndaVersion` | şablonun sürümü | Kullanılacak `Onda.WinForms` paket sürümü |

Oluşan proje:

| Dosya | İçerik |
|---|---|
| `Program.cs` | `OndaApp` açılışı, menü ve sayfalar; yeni sayfa için `BuildShell` içine bir satır |
| `Pages/HomePage.cs` | Özet kartları, son hareketler (`OndaTimeline`), hızlı işlemler |
| `Pages/CustomersPage.cs` | `OndaListView` + `OndaEditForm<T>` ile arama, filtre, yeni/düzenle/sil |
| `Pages/SettingsPage.cs` | Tema, vurgu rengi, köşe ve animasyon ayarı; seçimler saklanır |
| `Data/SampleData.cs` | Bellekteki örnek veriler; kendi veritabanı erişiminizle değiştirin |

Tema, pencere konumu ve hata günlüğü `%LOCALAPPDATA%\<proje adı>` klasöründe saklanır.

Şablondan üretilen proje `Onda.WinForms` paketini ister; `paketler` klasörünü [Kurulum](#kurulum) bölümündeki gibi kaynak olarak tanıtmış olmanız yeterlidir.

## İlk pencere

`OndaForm`, Windows 11 görünümlü çerçevesiz bir penceredir. Kontrolleri her zamanki gibi ekleyin:

```csharp
using Onda;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new CariKartiForm());
    }
}

sealed class CariKartiForm : OndaForm
{
    readonly OndaTextBox _unvan = new() { Label = "Ünvan", Required = true };
    readonly OndaTextBox _vkn = new() { Label = "Vergi kimlik no (VKN)", Kind = OndaInputKind.Vkn, Required = true };
    readonly OndaTextBox _iban = new() { Label = "IBAN", Kind = OndaInputKind.Iban };
    readonly OndaButton _kaydet = new() { Action = OndaAction.Save, Shortcut = Keys.Control | Keys.S };

    public CariKartiForm()
    {
        Text = "Cari kartı";
        Size = new Size(420, 400);
        _unvan.SetBounds(24, 70, 360, 0);
        _vkn.SetBounds(24, 140, 360, 0);
        _iban.SetBounds(24, 210, 360, 0);
        _kaydet.Location = new Point(24, 290);
        Controls.AddRange(new Control[] { _unvan, _vkn, _iban, _kaydet });

        _kaydet.Click += (_, _) =>
        {
            if (!OndaValidate.All(this)) return;   // bütün alanları denetler, ilk hatalı alana odaklanır
            OndaToast.Success("Cari kaydedildi.");
        };
    }
}
```

Bu kadar küçük bir örnekte bile şunları kendiliğinden alırsınız: VKN alanı yalnız rakam kabul eder ve sağlama basamağını denetler, IBAN gruplanarak yazılır, `Enter` bir sonraki alana geçer, kaydet düğmesi `Ctrl+S` ile formun her yerinden çalışır (kısayol düğmenin üstünde de yazar), boş bırakılan zorunlu alan sallanarak kırmızıya döner.

> Yükseklik olarak `0` verilen giriş alanları kendi doğal yüksekliğini (etiket + kutu + hata satırı) alır.

## Uygulama kabuğu: yan menü ve sayfalar

Solda menü, sağda sayfa düzeni için `OndaApp`, `OndaShell` ve `OndaPage` kullanın. Menü, sayfa geçişi, geri/ileri, `Ctrl+K` paleti, hata penceresi, tema ve pencere konumunun hatırlanması hazır gelir:

```csharp
static class Program
{
    [STAThread]
    static int Main()
    {
        ApplicationConfiguration.Initialize();
        var app = new OndaApp("Onda ERP") { SingleInstance = true };
        return app.Run(shell =>
        {
            shell.AddGroup("Satış");
            shell.AddPage<MusterilerPage>("Müşteriler", OndaIcons.People, Keys.F2);
            shell.AddPage<FaturalarPage>("Faturalar", OndaIcons.Document, Keys.F3).Badge = "3";
        });
    }
}

sealed class MusterilerPage : OndaPage
{
    readonly OndaGrid _liste = new() { Dock = DockStyle.Fill };

    public MusterilerPage() => Content.Controls.Add(_liste);

    // Sayfa her açıldığında ve F5'te çalışır; yükleniyor ve hata görünümleri kendiliğinden gelir
    protected override async Task LoadAsync(CancellationToken iptal) => _liste.DataSource = await Db.MusterilerAsync(iptal);
}
```

Ayrıntılar: [OndaApp, OndaShell ve OndaPage](kabuk-ve-gezinme.md#ondaapp). Simgeler `OndaIcons` sınıfında adlarıyla durur; Segoe Fluent Icons'ın başka bir glifini `"\uE716"` gibi kaçış dizisiyle de yazabilirsiniz.

![Uygulama kabuğu](images/appshell-acik-siparisler.png)

## Tema

Tek satırla açık/koyu tema ve vurgu rengi; açık olan bütün pencereler anında güncellenir:

```csharp
OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(124, 58, 237));
OndaTheme.Radius = 8;   // köşe yuvarlaklığı
```

![Koyu tema](images/cust-koyu.png)

## Dil

Bileşenlerin ekranda gösterdiği bütün metinler (`Kaydet`, `Kayıt bulunamadı`, doğrulama iletileri, takvim adları…) `OndaStrings` sınıfından gelir. Varsayılan Türkçedir; İngilizce için uygulama açılışında bir kez:

```csharp
OndaStrings.Current = OndaStrings.English();
```

Ayrıntılar ve kendi dilinizi tanımlamak için: [Tema ve yerelleştirme](tema-ve-yerellestirme.md).

## Sonraki adımlar

- Verileri listelemek: [Tablo (OndaGrid)](tablo.md)
- Hazır listele/düzenle ekranları: [Liste ve form](liste-ve-form.md)
- Bütün giriş alanları: [Giriş alanları](girisler.md)
- Sekmeler, ağaç, yan panel, komut paleti: [Kabuk ve gezinme](kabuk-ve-gezinme.md)
- Bildirimler, boş durumlar, ilerleme: [Geri bildirim](geri-bildirim.md)
- Takvim, kanban, pivot, pano, Gantt: [Onda Pro](pro.md)

[← Kılavuz ana sayfası](README.md)
