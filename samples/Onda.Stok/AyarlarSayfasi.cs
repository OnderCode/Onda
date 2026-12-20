using System.ComponentModel;

namespace Onda.Stok;

/// <summary>Tema, sağdan sola yerleşim, bileşen dili ve kayıtlı düzenler.</summary>
public partial class AyarlarSayfasi : SayfaTabani
{
    /// <summary>Sayfayı kurar.</summary>
    public AyarlarSayfasi()
    {
        InitializeComponent();
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

        Yansit();
        segTema.SelectedIndexChanged += (_, _) =>
        {
            bool koyu = segTema.SelectedIndex == 1;
            if (!Program.Shots) Ayar.Koyu = koyu;
            OndaTheme.Apply(koyu ? OndaThemeMode.Dark : OndaThemeMode.Light);
        };
        swRtl.CheckedChanged += (_, _) =>
        {
            if (!Program.Shots) Ayar.Rtl = swRtl.Checked;
            if (FindForm() is AnaForm f) f.YonUygula(swRtl.Checked);
        };
        segDil.SelectedIndexChanged += (_, _) =>
        {
            bool en = segDil.SelectedIndex == 1;
            if (!Program.Shots) Ayar.Ingilizce = en;
            Ayar.DilUygula(en);
            OndaToast.Info(en ? "Component texts switched to English." : "Bileşen metinleri Türkçe oldu.", "OndaStrings");
        };
        OndaTheme.Changed += (_, _) => { if (!IsDisposed && segTema.SelectedIndex != (OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0)) segTema.SelectedIndex = OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0; };
    }

    // kayıtlı tercihleri denetimlere yansıtır (olay tetiklenmeden önce)
    void Yansit()
    {
        segTema.SelectedIndex = OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0;
        swRtl.Checked = !Program.Shots && Ayar.Rtl;
        segDil.SelectedIndex = !Program.Shots && Ayar.Ingilizce ? 1 : 0;
    }

    void btnSifirla_Click(object sender, EventArgs e)
    {
        if (!OndaMessageBox.Ask(FindForm(), "Kayıtlı pencere ve tablo düzenleri silinsin mi? Değişiklik uygulama yeniden açılınca görünür.", "Düzenleri sıfırla")) return;
        Ayar.DuzenleriSifirla();
        OndaToast.Success("Düzenler sıfırlandı.", "Tamam");
    }
}
