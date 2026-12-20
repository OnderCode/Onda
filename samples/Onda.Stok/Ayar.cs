namespace Onda.Stok;

/// <summary>Kullanıcı tercihleri (%LOCALAPPDATA%\OndaStok\onda-settings.json): tema, yön, dil.</summary>
static class Ayar
{
    static OndaSettingsStore Magaza => OndaSettingsStore.Default;

    /// <summary>Koyu tema.</summary>
    public static bool Koyu { get => Magaza.GetBool("koyu"); set => Magaza.SetBool("koyu", value); }

    /// <summary>Sağdan sola yerleşim.</summary>
    public static bool Rtl { get => Magaza.GetBool("rtl"); set => Magaza.SetBool("rtl", value); }

    /// <summary>İngilizce bileşen metinleri.</summary>
    public static bool Ingilizce { get => Magaza.GetBool("ingilizce"); set => Magaza.SetBool("ingilizce", value); }

    /// <summary>Kayıtlı tema ve dili uygular.</summary>
    public static void Uygula()
    {
        OndaTheme.Apply(Koyu ? OndaThemeMode.Dark : OndaThemeMode.Light);
        DilUygula(Ingilizce);
    }

    /// <summary>Bileşenlerin (iletişim kutuları, grid, tarih seçici…) metin dilini değiştirir.</summary>
    public static void DilUygula(bool ingilizce)
    {
        if (ingilizce) OndaStrings.Current = OndaStrings.English();
        else OndaStrings.UseTurkish();
    }

    /// <summary>Kayıtlı pencere ve tablo düzenlerini siler.</summary>
    public static void DuzenleriSifirla()
    {
        foreach (var k in new[] { "window.ana", "grid.urunler", "grid.hareketler" }) Magaza.Remove(k);
    }
}
