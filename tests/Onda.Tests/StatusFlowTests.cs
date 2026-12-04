using Xunit;

namespace Onda.Tests;

/// <summary>OndaStatusFlow: ilerletme/geri alma mantığı, yön ve yerleşim, olaylar.</summary>
[Collection("Motion")]
public class StatusFlowTests
{
    static OndaStepState[] S(params OndaStepState[] s) => s;
    const OndaStepState P = OndaStepState.Pending, C = OndaStepState.Current, D = OndaStepState.Done, K = OndaStepState.Skipped, F = OndaStepState.Failed;

    static OndaStatusFlow Flow(params string[] names)
    {
        var f = new OndaStatusFlow { Width = 800 };
        foreach (var n in names) f.AddStep(n);
        return f;
    }

    static OndaStepState[] States(OndaStatusFlow f) => f.Steps.Select(s => s.State).ToArray();

    // ---- Mantık ----

    [Fact]
    public void CurrentIndex_sureni_hatayi_bitisi_ve_baslamayi_ayirir()
    {
        Assert.Equal(1, StatusFlowLogic.CurrentIndex(S(D, C, P)));
        Assert.Equal(1, StatusFlowLogic.CurrentIndex(S(D, F, P)));
        Assert.Equal(3, StatusFlowLogic.CurrentIndex(S(D, K, D)));
        Assert.Equal(-1, StatusFlowLogic.CurrentIndex(S(P, P, P)));
        Assert.Equal(-1, StatusFlowLogic.CurrentIndex(S()));
    }

    [Fact]
    public void Advance_ilk_cagrida_akisi_baslatir()
    {
        var s = S(P, P, P);
        Assert.True(StatusFlowLogic.Advance(s));
        Assert.Equal(S(C, P, P), s);
    }

    [Fact]
    public void Advance_atlanan_adimin_uzerinden_gecer()
    {
        var s = S(C, K, P);
        StatusFlowLogic.Advance(s);
        Assert.Equal(S(D, K, C), s);
    }

    [Fact]
    public void Advance_son_adimdan_sonra_hepsi_tamam_olur_ve_durur()
    {
        var s = S(D, C);
        Assert.True(StatusFlowLogic.Advance(s));
        Assert.Equal(S(D, D), s);
        Assert.False(StatusFlowLogic.Advance(s));
    }

    [Fact]
    public void Advance_hatali_adimi_gecmez()
    {
        var s = S(D, F, P);
        Assert.False(StatusFlowLogic.Advance(s));
        Assert.Equal(S(D, F, P), s);
    }

    [Fact]
    public void GoBack_hatayi_temizler_sonra_onceki_adima_doner()
    {
        var s = S(D, F, P);
        Assert.True(StatusFlowLogic.GoBack(s));
        Assert.Equal(S(D, C, P), s);
        Assert.True(StatusFlowLogic.GoBack(s));
        Assert.Equal(S(C, P, P), s);
        Assert.False(StatusFlowLogic.GoBack(s));
    }

    [Fact]
    public void GoBack_atlanan_adima_ugramaz_ve_bitmis_akistan_son_adima_doner()
    {
        var s = S(D, K, C);
        StatusFlowLogic.GoBack(s);
        Assert.Equal(S(C, K, P), s);
        var done = S(D, D, D);
        StatusFlowLogic.GoBack(done);
        Assert.Equal(S(D, D, C), done);
    }

    [Fact]
    public void SetCurrent_oncekileri_tamamlar_sonrakileri_bekletir()
    {
        var s = S(P, K, P, D);
        StatusFlowLogic.SetCurrent(s, 2);
        Assert.Equal(S(D, K, C, P), s);
        StatusFlowLogic.SetCurrent(s, 4);
        Assert.Equal(S(D, K, D, D), s);
    }

    [Fact]
    public void Fail_yalniz_sureni_hatali_yapar()
    {
        var s = S(D, C, P);
        Assert.True(StatusFlowLogic.Fail(s));
        Assert.Equal(S(D, F, P), s);
        Assert.False(StatusFlowLogic.Fail(s));
    }

    [Fact]
    public void ConnectorFilled_tamamlanan_ve_atlanan_adimdan_cikan_cizgi_dolu()
    {
        var s = S(D, K, C, P);
        Assert.True(StatusFlowLogic.ConnectorFilled(s, 0));
        Assert.True(StatusFlowLogic.ConnectorFilled(s, 1));
        Assert.False(StatusFlowLogic.ConnectorFilled(s, 2));
        Assert.False(StatusFlowLogic.ConnectorFilled(s, 5));
    }

    // ---- Yön ve yerleşim ----

    [Fact]
    public void Yon_otomatikte_genislige_gore_secilir()
    {
        Assert.False(StatusFlowLogic.IsVertical(OndaFlowOrientation.Auto, 700, 5, 120));
        Assert.True(StatusFlowLogic.IsVertical(OndaFlowOrientation.Auto, 500, 5, 120));
        Assert.True(StatusFlowLogic.IsVertical(OndaFlowOrientation.Vertical, 2000, 2, 120));
        Assert.False(StatusFlowLogic.IsVertical(OndaFlowOrientation.Horizontal, 100, 5, 120));
    }

    [Fact]
    public void Yatay_yerlesim_isaretcileri_esit_aralikla_dizer()
    {
        var g = StatusFlowLogic.Horizontal(500, 5, 30, 10, 48, 20, 0, 90);
        Assert.Equal(5, g.Length);
        Assert.Equal(50, g[0].Marker.X + 15);
        Assert.Equal(150, g[1].Marker.X + 15);
        Assert.Equal(450, g[4].Marker.X + 15);
        Assert.All(g, x => Assert.Equal(10, x.Marker.Y));
        Assert.Equal(100, g[0].Bounds.Width);
    }

    [Fact]
    public void Dikey_yerlesim_satirlari_alt_alta_dizer()
    {
        var g = StatusFlowLogic.Vertical(300, 3, 30, 58, 12, 12, 38);
        Assert.Equal(12, g[0].Bounds.Y);
        Assert.Equal(12 + 58, g[1].Bounds.Y);
        Assert.Equal(12, g[0].Marker.X);
        Assert.True(g[0].Text.X > g[0].Marker.Right);
        Assert.Equal(300, g[2].Bounds.Width);
    }

    [Fact]
    public void Dikey_yuksek_adim_sayisina_gore_hesaplanir()
    {
        using var f = Flow("A", "B", "C", "D");
        f.Orientation = OndaFlowOrientation.Vertical;
        int h4 = f.PreferredHeightFor(300);
        f.AddStep("E");
        Assert.True(f.PreferredHeightFor(300) > h4);
        f.Orientation = OndaFlowOrientation.Horizontal;
        Assert.True(f.PreferredHeightFor(300) < h4);
    }

    // ---- Kontrol ----

    [Fact]
    public void Advance_Fail_GoBack_kontrolde_olay_tetikler()
    {
        using var f = Flow("Teklif", "Onay", "Sevk");
        int changed = 0;
        f.CurrentChanged += (_, _) => changed++;
        Assert.Equal(-1, f.CurrentIndex);
        Assert.True(f.Advance());
        Assert.Equal(0, f.CurrentIndex);
        Assert.True(f.Advance());
        Assert.Equal(new[] { D, C, P }, States(f));
        Assert.True(f.Fail());
        Assert.Equal(F, f.Steps[1].State);
        Assert.False(f.Advance());
        Assert.True(f.GoBack());
        Assert.Equal(C, f.Steps[1].State);
        Assert.True(changed >= 2);
    }

    [Fact]
    public void CurrentIndex_atamasi_durumlari_yeniden_yazar()
    {
        using var f = Flow("A", "B", "C", "D");
        f.CurrentIndex = 2;
        Assert.Equal(new[] { D, D, C, P }, States(f));
        f.Reset();
        Assert.Equal(new[] { P, P, P, P }, States(f));
    }

    [Fact]
    public void Adim_durumu_elle_degisince_CurrentChanged_gelir()
    {
        using var f = Flow("A", "B");
        int n = 0;
        f.CurrentChanged += (_, _) => n++;
        f.Steps[0].State = C;
        Assert.Equal(1, n);
    }

    [Fact]
    public void Alt_yazi_bossa_sureni_atlananı_ve_hatalıyı_durum_metniyle_doldurur()
    {
        var step = new OndaStatusStep("Onay");
        Assert.Equal("", OndaStatusFlow.CaptionOf(step));
        step.State = C;
        Assert.Equal(OndaStrings.Current.StatusFlowCurrent, OndaStatusFlow.CaptionOf(step));
        step.State = D;
        Assert.Equal("", OndaStatusFlow.CaptionOf(step));
        step.Caption = "12 Mar · Ayşe K.";
        Assert.Equal("12 Mar · Ayşe K.", OndaStatusFlow.CaptionOf(step));
    }

    [Fact]
    public void AllowStepClick_kapaliyken_StepClick_gelmez()
    {
        using var f = Flow("A", "B");
        int n = 0;
        f.StepClick += (_, e) => n += e.Index + 1;
        f.PerformStepClick(1);
        Assert.Equal(0, n);
        f.AllowStepClick = true;
        Assert.True(f.TabStop);
        f.PerformStepClick(1);
        Assert.Equal(2, n);
    }

    [Fact]
    public void Koleksiyon_adimlari_sahibine_baglar_ve_yerlesimi_gunceller()
    {
        using var f = new OndaStatusFlow { Width = 600 };
        var s = f.AddStep("A");
        Assert.Single(f.Geometry());
        f.Steps.Remove(s);
        Assert.Empty(f.Geometry());
        s.State = D; // ayrılmış adım sahibini bilmez; patlamamalı
    }

    [Fact]
    public void Hareket_kareleri_tamamlanir()
    {
        using var f = Flow("A", "B", "C");
        f.Advance();
        f.Advance();
        for (int i = 0; i < 80 && f.StepMotion(OndaMotion.FrameMs); i++) { }
        Assert.False(f.StepMotion(OndaMotion.FrameMs));
    }

    [Fact]
    public void Dil_metinleri_ingilizceye_gecer()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("Failed", OndaStatusFlow.StateText(F));
            Assert.Equal("Completed", OndaStatusFlow.StateText(D));
        }
        finally { OndaStrings.Current = old; }
    }
}
