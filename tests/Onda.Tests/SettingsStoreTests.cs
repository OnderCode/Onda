using Xunit;

namespace Onda.Tests;

/// <summary>OndaSettingsStore: tür okuma/yazma, kalıcılık, atomik yazma, bozuk dosya.</summary>
public class SettingsStoreTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-settings-" + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "alt", "onda-settings.json");

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    [Fact]
    public void Turler_yazilir_ve_okunur()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        s.SetString("ad", "Çay \"özel\"\nyeni satır\\");
        s.SetInt("n", -42);
        s.SetDouble("x", 1234.5678);
        s.SetBool("b", true);
        Assert.Equal("Çay \"özel\"\nyeni satır\\", s.GetString("ad"));
        Assert.Equal(-42, s.GetInt("n"));
        Assert.Equal(1234.5678, s.GetDouble("x"));
        Assert.True(s.GetBool("b"));
        Assert.True(s.Contains("ad"));
        Assert.Equal("yok", s.GetString("yok", "yok"));
        Assert.Equal(7, s.GetInt("yok", 7));
        Assert.Equal(0, s.GetInt("ad"));            // başka türdeki değer: varsayılan
    }

    [Fact]
    public void Kalicidir_dosyadan_yeniden_okunur()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        s.SetInt("w", 800);
        s.SetObject("pencere", new Dictionary<string, object?> { ["x"] = 10, ["iç"] = new Dictionary<string, object?> { ["a"] = true }, ["liste"] = new[] { 1, 2, 3 } });
        Assert.True(File.Exists(FilePath));
        s.Reload();
        Assert.Equal(800, s.GetInt("w"));
        var o = s.GetObject("pencere")!;
        Assert.Equal(10.0, o["x"]);
        Assert.True((bool)((IDictionary<string, object?>)o["iç"]!)["a"]!);
        Assert.Equal(3, ((System.Collections.IList)o["liste"]!).Count);
    }

    [Fact]
    public void Json_olarak_okunur_ve_yazilir()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        Assert.True(s.SetJson("k", "{\"a\": [1, 2], \"b\": \"x\"}"));
        Assert.False(s.SetJson("k2", "{bozuk"));
        Assert.False(s.Contains("k2"));
        var json = s.GetJson("k")!;
        Assert.Contains("\"a\"", json);
        Assert.Equal("x", s.GetObject("k")!["b"]);
    }

    [Fact]
    public void Silme_ve_temizleme()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        s.SetBool("a", true); s.SetBool("b", true);
        Assert.True(s.Remove("a"));
        Assert.False(s.Remove("a"));
        Assert.False(s.Contains("a"));
        s.SetString("b", null);                     // null yazmak siler
        Assert.False(s.Contains("b"));
        s.SetInt("c", 1);
        s.Clear();
        Assert.False(File.Exists(FilePath));
        Assert.False(s.Contains("c"));
    }

    [Fact]
    public void Yazma_atomik_gecici_dosya_kalmaz()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        for (int i = 0; i < 25; i++) s.SetInt("i", i);
        var files = Directory.GetFiles(Path.GetDirectoryName(FilePath)!);
        Assert.Single(files);
        Assert.EndsWith("onda-settings.json", files[0]);
        s.Reload();
        Assert.Equal(24, s.GetInt("i"));
    }

    [Fact]
    public void Bozuk_dosya_sessizce_sifirlanir_ve_yedeklenir()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ \"a\": 1, bozuk ");
        var s = OndaSettingsStore.ForFile(FilePath);
        Assert.Equal(5, s.GetInt("a", 5));          // okunamadı: varsayılan, istisna yok
        s.SetInt("a", 9);
        Assert.True(File.Exists(FilePath + ".bak"));
        s.Reload();
        Assert.Equal(9, s.GetInt("a"));
    }

    [Fact]
    public void Kok_nesne_degilse_sifirlanir()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "[1,2,3]");
        var s = OndaSettingsStore.ForFile(FilePath);
        Assert.False(s.Contains("x"));
        s.SetBool("x", true);
        s.Reload();
        Assert.True(s.GetBool("x"));
    }

    [Fact]
    public void Ayni_yola_ayni_ornek_ve_degisiklik_olayi()
    {
        var a = OndaSettingsStore.ForFile(FilePath);
        var b = OndaSettingsStore.ForFile(FilePath);
        Assert.Same(a, b);
        var keys = new List<string>();
        a.Changed += (_, k) => keys.Add(k);
        a.SetInt("q", 1); a.Remove("q");
        Assert.Equal(new[] { "q", "q" }, keys);
    }

    [Fact]
    public void Uygulama_adina_gore_yol()
    {
        var s = OndaSettingsStore.ForApp("OndaTest:" + Guid.NewGuid().ToString("N"));
        Assert.EndsWith("onda-settings.json", s.Path);
        Assert.Contains(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), s.Path);
        Assert.DoesNotContain(':', Path.GetFileName(Path.GetDirectoryName(s.Path)!));
    }

    [Fact]
    public void Es_zamanli_yazma_bozulmaz()
    {
        var s = OndaSettingsStore.ForFile(FilePath);
        Parallel.For(0, 40, i => s.SetInt("k" + (i % 5), i));
        s.Reload();
        for (int k = 0; k < 5; k++) Assert.True(s.Contains("k" + k));
    }
}
