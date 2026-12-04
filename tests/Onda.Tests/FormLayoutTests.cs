using Xunit;

namespace Onda.Tests;

/// <summary>OndaFormLayout: saf yerleşim motoru (kesin piksel) ve kontrolün davranışı (göreli ölçümler; DPI'dan bağımsız).</summary>
public class FormLayoutTests
{
    // ---------------- Motor (96 DPI varsayımı yok: ölçüler elle verilir) ----------------

    static FormMetrics M() => new()
    {
        RowGap = 14, ColumnGap = 24, LabelGap = 12, MaxLabelWidth = 100, MinColumnWidth = 260,
        GroupHeight = 28, GroupTopGap = 10, GroupBodyGap = 8, SeparatorHeight = 1, SpacerHeight = 16,
        TopLabelHeight = 20, TopLabelGap = 4, ChildGap = 8, Padding = new Padding(0),
    };

    static FormEntry F(int span = 1, int label = 60, int h = 56, int hint = 0)
        => new() { Kind = FormEntryKind.Field, Span = span, LabelTextWidth = label, EditorHeight = h, FirstLineHeight = 36, HintHeight = hint };

    static FormEntry K(FormEntryKind k) => new() { Kind = k };

    [Fact]
    public void Motor_iki_kolon_soldan_saga_yukaridan_asagi_dizer()
    {
        var e = new List<FormEntry> { F(), F(), F(), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        Assert.Equal(2, r.Columns);
        var a = r.Entries[0]!; var b = r.Entries[1]!; var c = r.Entries[2]!; var d = r.Entries[3]!;
        Assert.Equal(0, a.Bounds.X); Assert.Equal(0, a.Bounds.Y);
        Assert.Equal(a.Bounds.Right + 24, b.Bounds.X);
        Assert.Equal(a.Bounds.Y, b.Bounds.Y);
        Assert.Equal(0, c.Bounds.X);
        Assert.Equal(56 + 14, c.Bounds.Y);
        Assert.Equal(b.Bounds.X, d.Bounds.X);
        Assert.Equal(700, b.Bounds.Right); // sağ kenar tam genişlikle hizalı
        Assert.Equal(56 + 14 + 56, r.ContentHeight);
    }

    [Fact]
    public void Motor_span_kolon_kadar_yayilir_ve_sigmazsa_yeni_satira_gecer()
    {
        var e = new List<FormEntry> { F(), F(span: 2), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        // ilk alan satırda tek başına kalır (span 2 sığmaz), ikincisi tam genişlik, üçüncüsü yeni satır
        Assert.Equal(0, r.Entries[0]!.Row);
        Assert.Equal(1, r.Entries[1]!.Row);
        Assert.Equal(2, r.Entries[2]!.Row);
        Assert.Equal(700, r.Entries[1]!.Bounds.Width);
        Assert.Equal(0, r.Entries[1]!.Bounds.X);
    }

    [Fact]
    public void Motor_span_kolon_sayisindan_buyukse_kirpilir()
    {
        var r = FormLayoutEngine.Compute(new List<FormEntry> { F(span: 5) }, 700, 2, false, M());
        Assert.Equal(700, r.Entries[0]!.Bounds.Width);
        var r1 = FormLayoutEngine.Compute(new List<FormEntry> { F(span: 3) }, 300, 1, false, M());
        Assert.Equal(300, r1.Entries[0]!.Bounds.Width);
    }

    [Theory]
    [InlineData(1000, 3, 3)]
    [InlineData(800, 3, 2)]   // 3 kolon 3*260+48=828 ister
    [InlineData(828, 3, 3)]
    [InlineData(827, 3, 2)]
    [InlineData(500, 3, 1)]
    [InlineData(100, 3, 1)]
    [InlineData(1000, 1, 1)]
    public void Motor_genislik_yetmezse_kolon_sayisi_azalir(int width, int columns, int expected)
        => Assert.Equal(expected, FormLayoutEngine.EffectiveColumns(width, columns, M()));

    [Fact]
    public void Motor_dar_genislikte_alanlar_tek_kolona_akar()
    {
        var e = new List<FormEntry> { F(), F(), F(span: 2) };
        var r = FormLayoutEngine.Compute(e, 400, 2, false, M());
        Assert.Equal(1, r.Columns);
        Assert.All(r.Entries, x => Assert.Equal(0, x!.Bounds.X));
        Assert.Equal(new[] { 0, 70, 140 }, r.Entries.Select(x => x!.Bounds.Y).ToArray());
    }

    [Fact]
    public void Motor_etiket_genisligi_kolon_icinde_esitlenir_ve_ust_sinirla_kisitlanir()
    {
        var e = new List<FormEntry> { F(label: 40), F(label: 90), F(label: 300), F(label: 20) };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        // kolon 0: alan 0 ve 2 -> max(40, min(300,100)) = 100; kolon 1: alan 1 ve 3 -> 90
        Assert.Equal(100, r.LabelWidths[0]);
        Assert.Equal(90, r.LabelWidths[1]);
        Assert.Equal(r.Entries[0]!.Editor.X, r.Entries[2]!.Editor.X);
        Assert.Equal(r.Entries[1]!.Editor.X, r.Entries[3]!.Editor.X);
        Assert.Equal(100, r.Entries[0]!.Label.Width);
        Assert.Equal(r.Entries[0]!.Bounds.X + 100 + 12, r.Entries[0]!.Editor.X);
        Assert.Equal(r.Entries[0]!.Bounds.Right, r.Entries[0]!.Editor.Right);
    }

    [Fact]
    public void Motor_etiket_ustteyse_etiket_blogu_alanin_ustunde_ve_tam_genislikte()
    {
        var r = FormLayoutEngine.Compute(new List<FormEntry> { F(h: 56), F(h: 56) }, 400, 1, true, M());
        var a = r.Entries[0]!;
        Assert.Equal(new Rectangle(0, 0, 400, 20), a.Label);
        Assert.Equal(new Rectangle(0, 24, 400, 56), a.Editor);
        Assert.Equal(80, a.Bounds.Height);
        Assert.Equal(80 + 14, r.Entries[1]!.Bounds.Y);
    }

    [Fact]
    public void Motor_gorunmeyen_alan_yer_kaplamaz_ve_duzen_yeniden_akar()
    {
        var hidden = F(); hidden.Visible = false;
        var e = new List<FormEntry> { F(), hidden, F(), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        Assert.Null(r.Entries[1]);
        // görünenler: 0 -> (satır0,kolon0), 2 -> (satır0,kolon1), 3 -> (satır1,kolon0)
        Assert.Equal(0, r.Entries[0]!.Column);
        Assert.Equal(1, r.Entries[2]!.Column);
        Assert.Equal(r.Entries[0]!.Bounds.Y, r.Entries[2]!.Bounds.Y);
        Assert.Equal(0, r.Entries[3]!.Column);
        Assert.Equal(70, r.Entries[3]!.Bounds.Y);
    }

    [Fact]
    public void Motor_satir_yuksekligi_en_uzun_alana_gore_ve_ustten_hizali()
    {
        var e = new List<FormEntry> { F(h: 56), F(h: 140), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        Assert.Equal(r.Entries[0]!.Editor.Y, r.Entries[1]!.Editor.Y);
        Assert.Equal(140 + 14, r.Entries[2]!.Bounds.Y);
    }

    [Fact]
    public void Motor_ipucu_alanin_altina_yer_acar()
    {
        var r = FormLayoutEngine.Compute(new List<FormEntry> { F(hint: 18), F() }, 400, 1, false, M());
        var a = r.Entries[0]!;
        Assert.Equal(new Rectangle(a.Editor.X, 56, a.Editor.Width, 18), a.Hint);
        Assert.Equal(56 + 18 + 14, r.Entries[1]!.Bounds.Y);
    }

    [Fact]
    public void Motor_grup_tam_genislik_ve_oncesinde_ek_bosluk()
    {
        var e = new List<FormEntry> { F(), K(FormEntryKind.Group), F(), F(), K(FormEntryKind.Group), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        var g1 = r.Entries[1]!;
        Assert.Equal(700, g1.Bounds.Width);
        Assert.Equal(56 + 14 + 10, g1.Bounds.Y);
        Assert.Equal(g1.Bounds.Bottom + 8, r.Entries[2]!.Bounds.Y);
        Assert.Equal(r.Entries[2]!.Bounds.Y, r.Entries[3]!.Bounds.Y);
        Assert.Equal(r.Entries[2]!.Bounds.Bottom + 14 + 10, r.Entries[4]!.Bounds.Y);
    }

    [Fact]
    public void Motor_daralmis_grubun_alanlari_yer_kaplamaz()
    {
        var f1 = F(); f1.Visible = false;
        var f2 = F(); f2.Visible = false;
        var e = new List<FormEntry> { K(FormEntryKind.Group), f1, f2, K(FormEntryKind.Group), F() };
        var r = FormLayoutEngine.Compute(e, 700, 2, false, M());
        Assert.Null(r.Entries[1]); Assert.Null(r.Entries[2]);
        Assert.Equal(28 + 14 + 10, r.Entries[3]!.Bounds.Y);
    }

    [Fact]
    public void Motor_saga_yasli_dugme_satiri()
    {
        var row = new FormEntry { Kind = FormEntryKind.Row, RightAlign = true, ChildSizes = new[] { new Size(100, 36), new Size(80, 36) } };
        var r = FormLayoutEngine.Compute(new List<FormEntry> { F(), row }, 700, 2, false, M());
        var c = r.Entries[1]!.Children;
        Assert.Equal(700, c[1].Right);
        Assert.Equal(700 - 80 - 8, c[0].Right);
        Assert.Equal(100, c[0].Width);
        Assert.Equal(56 + 14, c[0].Y);
        Assert.Equal(c[0].Y, c[1].Y);
    }

    [Fact]
    public void Motor_normal_satir_genisligi_esit_bolusur()
    {
        var row = new FormEntry { Kind = FormEntryKind.Row, ChildSizes = new[] { new Size(10, 36), new Size(10, 36), new Size(10, 36) } };
        var r = FormLayoutEngine.Compute(new List<FormEntry> { row }, 700, 1, false, M());
        var c = r.Entries[0]!.Children;
        Assert.Equal(0, c[0].X);
        Assert.Equal(700, c[2].Right);
        Assert.Equal(c[0].Right + 8, c[1].X);
        Assert.InRange(c[0].Width - c[1].Width, -1, 1);
    }

    [Fact]
    public void Motor_kenar_boslugu_iceriği_iter_ve_yuksekliğe_eklenir()
    {
        var m = M(); m.Padding = new Padding(10, 20, 30, 40);
        var r = FormLayoutEngine.Compute(new List<FormEntry> { F() }, 400, 1, false, m);
        var b = r.Entries[0]!.Bounds;
        Assert.Equal(10, b.X); Assert.Equal(20, b.Y);
        Assert.Equal(400 - 30, b.Right);
        Assert.Equal(20 + 56 + 40, r.ContentHeight);
    }

    // ---------------- Kontrol ----------------

    static OndaFormLayout Make(int columns = 2, int width = 800, int height = 600)
        => new() { Columns = columns, Size = new Size(width, height) };

    static OndaTextBox Tb() => new();

    [Fact]
    public void Kontrol_kolon_dagilimi_ve_span()
    {
        var f = Make();
        var a = f.AddField("Ad", Tb()); var b = f.AddField("Soyad", Tb());
        var c = f.AddField("Adres", Tb(), span: 2); var d = f.AddField("Not", Tb());
        f.PerformLayout();
        Assert.Equal(2, f.EffectiveColumns);
        Assert.Equal(a.Editor.Top, b.Editor.Top);
        Assert.True(b.Editor.Left > a.Editor.Right);
        Assert.True(c.Editor.Top > a.Editor.Bottom);
        Assert.True(c.Editor.Width > a.Editor.Width * 1.8);
        Assert.Equal(b.Editor.Right, c.Editor.Right);
        Assert.True(d.Editor.Top > c.Editor.Bottom);
        Assert.Equal(a.Editor.Left, d.Editor.Left);
    }

    [Fact]
    public void Kontrol_genislik_azalinca_kolon_sayisi_azalir()
    {
        var f = Make(3, 1400);
        for (int i = 0; i < 6; i++) f.AddField("Alan " + i, Tb());
        f.PerformLayout();
        Assert.Equal(3, f.EffectiveColumns);
        int wide = f.Items.First().Editor.Width;
        f.Width = 700; f.PerformLayout();
        Assert.Equal(2, f.EffectiveColumns);
        f.Width = 300; f.PerformLayout();
        Assert.Equal(1, f.EffectiveColumns);
        Assert.True(f.Items.Last().Editor.Top > f.Items.First().Editor.Bottom);
        Assert.NotEqual(wide, f.Items.First().Editor.Width);
    }

    [Fact]
    public void Kontrol_etiket_genisligi_kolonda_esitlenir()
    {
        var f = Make(1);
        var a = f.AddField("Ad", Tb());
        var b = f.AddField("Doğum tarihi ve yeri", Tb());
        f.PerformLayout();
        Assert.Equal(a.Editor.Left, b.Editor.Left);
        Assert.True(f.GetLabelBounds(a).Width >= f.GetLabelBounds(b).Width - 1);
        Assert.True(a.Editor.Left > f.GetLabelBounds(b).Left + 20);
    }

    [Fact]
    public void Kontrol_etiket_ustte_iken_editor_tam_genislik()
    {
        var f = Make(1, 500);
        f.LabelPosition = OndaLabelPosition.Top;
        var a = f.AddField("Ad", Tb());
        f.PerformLayout();
        Assert.Equal(0, a.Editor.Left);
        Assert.Equal(f.ClientSize.Width, a.Editor.Width);
        Assert.True(a.Editor.Top >= f.GetLabelBounds(a).Bottom);
    }

    [Fact]
    public void Kontrol_gorunmeyen_alan_yer_kaplamaz()
    {
        var f = Make(1);
        var a = f.AddField("A", Tb()); var b = f.AddField("B", Tb()); var c = f.AddField("C", Tb());
        f.PerformLayout();
        int cTop = c.Editor.Top, bTop = b.Editor.Top;
        b.Visible = false;
        f.PerformLayout();
        Assert.False(b.Editor.Visible);
        Assert.True(c.Editor.Top < cTop);
        Assert.Equal(bTop, c.Editor.Top);
        b.Visible = true;
        f.PerformLayout();
        Assert.True(b.Editor.Visible);
        Assert.Equal(cTop, c.Editor.Top);
    }

    [Fact]
    public void Kontrol_grup_daralinca_alanlar_gizlenir_ve_altindakiler_yukari_cikar()
    {
        var f = Make(1);
        var g = f.AddGroup("Kimlik"); g.Collapsible = true;
        var a = f.AddField("Ad", Tb()); var b = f.AddField("Soyad", Tb());
        var g2 = f.AddGroup("İletişim");
        var c = f.AddField("Telefon", Tb());
        f.PerformLayout();
        int top = c.Editor.Top;
        Assert.True(a.Editor.Visible);
        g.Collapsed = true;
        f.PerformLayout();
        Assert.False(a.Editor.Visible); Assert.False(b.Editor.Visible);
        Assert.True(c.Editor.Visible);
        Assert.True(c.Editor.Top < top - a.Editor.Height);
        g.Collapsed = false;
        f.PerformLayout();
        Assert.True(a.Editor.Visible);
        Assert.Equal(top, c.Editor.Top);
        Assert.False(g2.Collapsible);
    }

    [Fact]
    public void Kontrol_sekme_sirasi_ekleme_sirasina_gore()
    {
        var f = Make();
        var t = new[] { Tb(), Tb(), Tb() };
        var btn = new OndaButton { Text = "Kaydet" };
        f.AddField("1", t[2]); f.AddField("2", t[0]); f.AddField("3", t[1]);
        f.AddButtons(btn);
        Assert.True(t[2].TabIndex < t[0].TabIndex);
        Assert.True(t[0].TabIndex < t[1].TabIndex);
        Assert.True(t[1].TabIndex < btn.TabIndex);
    }

    [Fact]
    public void Kontrol_sagaya_yasli_dugme_satiri()
    {
        var f = Make();
        f.AddField("Ad", Tb());
        var save = new OndaButton { Text = "Kaydet", Width = 110 };
        var cancel = new OndaButton { Text = "Vazgeç", Width = 100 };
        var row = f.AddButtons(save, cancel);
        f.PerformLayout();
        Assert.Equal(f.ClientSize.Width, cancel.Right);
        Assert.True(save.Right < cancel.Left);
        Assert.Equal(110, save.Width);
        Assert.Equal(save.Top, cancel.Top);
        Assert.True(save.Top > f.Items.First().Editor.Bottom);
        Assert.True(row.RightAlign);
    }

    [Fact]
    public void Kontrol_satir_kontrolleri_esit_bolusur()
    {
        var f = Make();
        var a = new OndaButton { Text = "A" }; var b = new OndaButton { Text = "B" };
        f.AddRow(a, b);
        f.PerformLayout();
        Assert.Equal(0, a.Left);
        Assert.Equal(f.ClientSize.Width, b.Right);
        Assert.InRange(a.Width - b.Width, -1, 1);
    }

    [Fact]
    public void Kontrol_yuksek_editor_satiri_buyutur_ve_digerleri_uste_hizali()
    {
        var f = Make(2);
        var tall = new OndaMentionBox { Height = 160 };
        var a = f.AddField("Not", tall); var b = f.AddField("Ad", Tb());
        var c = f.AddField("Sonraki", Tb());
        f.PerformLayout();
        Assert.Equal(160, tall.Height);
        Assert.Equal(a.Editor.Top, b.Editor.Top);
        Assert.True(c.Editor.Top >= a.Editor.Bottom);
    }

    [Fact]
    public void Kontrol_icerik_tasarsa_kaydirilir_ve_tercih_edilen_boyut_dogru()
    {
        var f = Make(1, 500, 150);
        for (int i = 0; i < 8; i++) f.AddField("Alan " + i, Tb());
        f.PerformLayout();
        int need = f.GetContentHeight(500);
        Assert.True(need > 150);
        Assert.Equal(need, f.AutoScrollMinSize.Height);
        Assert.Equal(0, f.AutoScrollMinSize.Width);
        Assert.Equal(need, f.GetPreferredSize(new Size(500, 0)).Height);
        Assert.Equal(500, f.GetPreferredSize(new Size(500, 0)).Width);
        Assert.True(f.PreferredContentSize.Width > 0);
    }

    [Fact]
    public void Kontrol_icerik_kenar_boslugu_alanlari_iter()
    {
        var f = Make(1, 500);
        f.ContentPadding = new Padding(20, 10, 20, 10);
        var a = f.AddField("Ad", Tb());
        f.PerformLayout();
        Assert.True(f.GetLabelBounds(a).Left >= 20);
        Assert.True(a.Editor.Top >= 10);
        Assert.True(a.Editor.Right <= f.ClientSize.Width - 20);
    }

    [Fact]
    public void Kontrol_zorunlu_alan_editoru_da_zorunlu_yapar()
    {
        var f = Make();
        var tb = Tb();
        var it = f.AddField("TCKN", tb, required: true);
        Assert.True(it.Required);
        Assert.True(tb.Required);
        it.Required = false;
        Assert.False(tb.Required);
    }

    [Fact]
    public void Kontrol_editorun_kendi_basligi_bosaltilir_ipucu_ve_hata_editorde_gorunur()
    {
        var f = Make();
        var tb = new OndaTextBox { Label = "Ad" };
        var it = f.AddField("Ad", tb, hint: "Nüfus cüzdanındaki gibi");
        Assert.Equal("", tb.Label);
        Assert.Equal("Nüfus cüzdanındaki gibi", tb.HelperText);
        it.Error = "Gerekli";
        Assert.Equal("Gerekli", tb.ErrorText);
        Assert.Equal("Gerekli", it.Error);
        it.Error = "";
        Assert.False(tb.HasError);
    }

    [Fact]
    public void Kontrol_giris_olmayan_editorde_hata_yerlesimin_altinda_yer_acar()
    {
        var f = Make(1);
        var sw = new OndaSwitch { Text = "Aktif", Width = 200 };
        var it = f.AddField("Durum", sw);
        var next = f.AddField("Ad", Tb());
        f.PerformLayout();
        int top = next.Editor.Top;
        it.Error = "Seçim gerekli";
        f.PerformLayout();
        Assert.True(next.Editor.Top > top);
        it.Error = "";
        f.PerformLayout();
        Assert.Equal(top, next.Editor.Top);
    }

    [Fact]
    public void Kontrol_ValidateAll_hatalari_doldurur_ve_ilk_hatalida_daralmis_grubu_acar()
    {
        var f = Make(1);
        var g = f.AddGroup("Kimlik"); g.Collapsible = true;
        var ad = Tb(); var tel = Tb();
        var iAd = f.AddField("Ad", ad, required: true);
        var iTel = f.AddField("Telefon", tel, required: true);
        g.Collapsed = true;
        Assert.False(f.ValidateAll());
        Assert.False(g.Collapsed);
        Assert.True(ad.HasError); Assert.True(tel.HasError);
        Assert.NotEqual("", iAd.Error); Assert.NotEqual("", iTel.Error);
        ad.Text = "Ayşe"; tel.Text = "05321234567";
        Assert.True(f.ValidateAll());
        Assert.Equal("", iAd.Error);
    }

    [Fact]
    public void Kontrol_ValidateAll_gizli_alani_atlar()
    {
        var f = Make(1);
        var tb = Tb();
        var it = f.AddField("Ad", tb, required: true);
        it.Visible = false;
        Assert.True(f.ValidateAll());
    }

    [Fact]
    public void Kontrol_ayni_editor_iki_kez_eklenemez_ve_Remove_Clear_calisir()
    {
        var f = Make();
        var tb = Tb();
        var it = f.AddField("Ad", tb);
        Assert.Throws<ArgumentException>(() => f.AddField("Yine", tb));
        f.Remove(it);
        Assert.DoesNotContain(tb, f.Controls.Cast<Control>());
        f.AddField("A", Tb()); f.AddGroup("G"); f.AddSeparator();
        f.Clear();
        Assert.Empty(f.Entries);
        Assert.Empty(f.Controls);
    }

    [Fact]
    public void Kontrol_ayirici_ve_bosluk_satiri_arada_yer_acar()
    {
        var f = Make(1);
        var a = f.AddField("A", Tb());
        var sep = f.AddSeparator();
        var sp = f.AddSpacer();
        var b = f.AddField("B", Tb());
        f.PerformLayout();
        var bs = f.GetEntryBounds(sep);
        Assert.True(bs.Top > a.Editor.Bottom);
        Assert.Equal(f.ClientSize.Width, bs.Width);
        Assert.True(f.GetEntryBounds(sp).Height > 0);
        Assert.True(b.Editor.Top > f.GetEntryBounds(sp).Bottom);
    }

    [Fact]
    public void Kontrol_etikete_tiklamak_editore_odak_vermek_icin_etiket_kutusu_bulunur()
    {
        var f = Make(1);
        var a = f.AddField("Ad", Tb());
        f.PerformLayout();
        var lb = f.GetLabelBounds(a);
        Assert.True(lb.Width > 0 && lb.Height > 0);
        Assert.True(lb.Right <= a.Editor.Left);
    }
}
