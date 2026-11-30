using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaCalendarHeatmap mantığı: tarih → hücre eşlemesi, seviyeler, yerleşim, klavye, metinler (çizim test edilmez).</summary>
[Collection("Motion")]
public class HeatmapTests
{
    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    static DateTime D(int y, int m, int d) => new(y, m, d);

    sealed class Probe : OndaCalendarHeatmap
    {
        public void Press(Keys k, bool shift = false, bool ctrl = false)
            => OnKeyDown(new KeyEventArgs(k | (shift ? Keys.Shift : Keys.None) | (ctrl ? Keys.Control : Keys.None)));
    }

    static Probe Make(int width = 800)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        return new Probe { Width = width, Today = D(2026, 11, 3) };
    }

    // ---- Tarih → hücre (Pazartesi başlangıç) ----

    [Fact]
    public void DayRow_pazartesi_sifir_pazar_alti()
    {
        Assert.Equal(0, OndaCalendarHeatmap.DayRow(D(2026, 11, 2)));
        Assert.Equal(1, OndaCalendarHeatmap.DayRow(D(2026, 11, 3)));
        Assert.Equal(6, OndaCalendarHeatmap.DayRow(D(2026, 11, 8)));
    }

    [Fact]
    public void WeekStart_pazar_gunu_ayni_haftanin_pazartesisi()
    {
        Assert.Equal(D(2026, 11, 2), OndaCalendarHeatmap.WeekStart(D(2026, 11, 8)));
        Assert.Equal(D(2026, 11, 2), OndaCalendarHeatmap.WeekStart(D(2026, 11, 2)));
        Assert.Equal(D(2026, 11, 2), OndaCalendarHeatmap.WeekStart(new DateTime(2026, 11, 5, 17, 30, 0)));
    }

    [Fact]
    public void YearCell_yil_gecisi()
    {
        var gs = OndaCalendarHeatmap.WeekStart(D(2025, 12, 31)); // 29 Aralık 2025
        Assert.Equal(D(2025, 12, 29), gs);
        Assert.Equal((0, 2), OndaCalendarHeatmap.YearCell(gs, D(2025, 12, 31)));
        Assert.Equal((0, 3), OndaCalendarHeatmap.YearCell(gs, D(2026, 1, 1)));
        Assert.Equal((1, 0), OndaCalendarHeatmap.YearCell(gs, D(2026, 1, 5)));
        Assert.Equal((52, 3), OndaCalendarHeatmap.YearCell(gs, D(2026, 12, 31)));
    }

    [Fact]
    public void YearCell_artik_yil_29_subat()
    {
        var gs = D(2024, 2, 26);
        Assert.Equal((0, 3), OndaCalendarHeatmap.YearCell(gs, D(2024, 2, 29)));
        Assert.Equal((0, 4), OndaCalendarHeatmap.YearCell(gs, D(2024, 3, 1)));
        Assert.Equal((44, 1), OndaCalendarHeatmap.YearCell(gs, D(2024, 12, 31)));
    }

    [Fact]
    public void YearCell_YearDate_gidis_donus_artik_yil_dahil()
    {
        var gs = OndaCalendarHeatmap.WeekStart(D(2024, 1, 1));
        for (var d = D(2024, 1, 1); d <= D(2024, 12, 31); d = d.AddDays(1))
        {
            var (c, r) = OndaCalendarHeatmap.YearCell(gs, d);
            Assert.InRange(r, 0, 6);
            Assert.Equal(d, OndaCalendarHeatmap.YearDate(gs, c, r));
        }
    }

    [Fact]
    public void Varsayilan_aralik_53_sutun_ve_pazartesiden_baslar()
    {
        var end = D(2026, 11, 3);
        var start = OndaCalendarHeatmap.DefaultStart(end);
        Assert.Equal(D(2025, 11, 3), start);
        Assert.Equal(DayOfWeek.Monday, start.DayOfWeek);
        Assert.Equal(53, OndaCalendarHeatmap.YearColumns(start, end));
    }

    [Fact]
    public void Kontrol_varsayilan_StartDate_EndDate_Today_ile_turer()
    {
        using var h = Make();
        Assert.Equal(D(2026, 11, 3), h.EndDate);
        Assert.Equal(D(2025, 11, 3), h.StartDate);
        h.Today = D(2027, 3, 10);
        Assert.Equal(D(2027, 3, 10), h.EndDate);
        h.StartDate = D(2027, 1, 1);
        Assert.Equal(D(2027, 1, 1), h.StartDate);
    }

    [Fact]
    public void MonthRows_ayin_hafta_sayisi()
    {
        Assert.Equal(4, OndaCalendarHeatmap.MonthRows(D(2027, 2, 15)));
        Assert.Equal(5, OndaCalendarHeatmap.MonthRows(D(2026, 1, 20)));
        Assert.Equal(6, OndaCalendarHeatmap.MonthRows(D(2026, 11, 20)));
    }

    [Fact]
    public void MonthCell_pazar_son_sutunda()
    {
        var gs = OndaCalendarHeatmap.WeekStart(D(2026, 11, 1)); // 26 Ekim
        Assert.Equal((6, 0), OndaCalendarHeatmap.MonthCell(gs, D(2026, 11, 1)));
        Assert.Equal((0, 1), OndaCalendarHeatmap.MonthCell(gs, D(2026, 11, 2)));
        Assert.Equal((0, 5), OndaCalendarHeatmap.MonthCell(gs, D(2026, 11, 30)));
        Assert.Equal(D(2026, 11, 30), OndaCalendarHeatmap.MonthDate(gs, 0, 5));
    }

    // ---- Ay etiketleri ----

    [Fact]
    public void MonthLabels_tam_yil_12_etiket_1_inin_dustugu_haftada()
    {
        var l = OndaCalendarHeatmap.MonthLabels(D(2026, 1, 1), D(2026, 12, 31));
        Assert.Equal(12, l.Count);
        Assert.Equal((0, 1), l[0]);
        Assert.Equal((4, 2), l[1]);
        Assert.Equal((8, 3), l[2]);
    }

    [Fact]
    public void MonthLabels_sikisan_ilk_kismi_etiket_atilir()
    {
        var l = OndaCalendarHeatmap.MonthLabels(D(2026, 1, 29), D(2026, 4, 30));
        Assert.Equal((0, 2), l[0]);
        Assert.Equal(3, l.Count);
    }

    [Fact]
    public void MonthLabels_yeterince_uzaksa_ilk_kismi_etiket_kalir()
    {
        var l = OndaCalendarHeatmap.MonthLabels(D(2026, 1, 15), D(2026, 4, 30));
        Assert.Equal((0, 1), l[0]);
        Assert.Equal((2, 2), l[1]);
    }

    // ---- Seviyeler ----

    [Fact]
    public void Quantiles_1_den_8e()
    {
        var q = OndaCalendarHeatmap.Quantiles(new double[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        Assert.Equal(new double[] { 2, 4, 6 }, q);
    }

    [Fact]
    public void LevelOf_quantile_sinirlari()
    {
        var q = OndaCalendarHeatmap.Quantiles(new double[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        var levels = Enumerable.Range(1, 8).Select(v => OndaCalendarHeatmap.LevelOf(v, q)).ToArray();
        Assert.Equal(new[] { 1, 1, 2, 2, 3, 3, 4, 4 }, levels);
    }

    [Fact]
    public void LevelOf_sifir_ve_negatif_bos()
    {
        var q = new double[] { 2, 4, 6 };
        Assert.Equal(0, OndaCalendarHeatmap.LevelOf(0, q));
        Assert.Equal(0, OndaCalendarHeatmap.LevelOf(-5, q));
        Assert.Equal(0, OndaCalendarHeatmap.LevelOf(double.NaN, q));
        Assert.Equal(1, OndaCalendarHeatmap.LevelOf(0.001, q));
    }

    [Fact]
    public void Quantiles_sifirlar_sayilmaz_ve_tek_deger_en_koyu()
    {
        var q = OndaCalendarHeatmap.Quantiles(new double[] { 0, 0, 0, 5, 5 });
        Assert.Equal(new double[] { 0, 0, 0 }, q);
        Assert.Equal(4, OndaCalendarHeatmap.LevelOf(5, q));
        Assert.Equal(new double[] { 0, 0, 0 }, OndaCalendarHeatmap.Quantiles(Array.Empty<double>()));
    }

    [Fact]
    public void Quantiles_cok_sifir_olan_veride_yalniz_pozitifler_dilimlenir()
    {
        var vals = Enumerable.Repeat(0d, 200).Concat(new double[] { 1, 2, 3, 4 });
        Assert.Equal(new double[] { 1, 2, 3 }, OndaCalendarHeatmap.Quantiles(vals));
    }

    [Fact]
    public void Thresholds_verilince_quantile_yerine_kullanilir()
    {
        using var h = Make();
        h.Values[D(2026, 11, 1)] = 5;
        h.Values[D(2026, 11, 2)] = 10;
        h.Values[D(2026, 11, 3)] = 11;
        h.Values[D(2026, 10, 30)] = 30;
        h.Values[D(2026, 10, 29)] = 31;
        h.Thresholds = new double[] { 10, 20, 30 };
        Assert.Equal(1, h.GetLevel(D(2026, 11, 1)));
        Assert.Equal(1, h.GetLevel(D(2026, 11, 2)));
        Assert.Equal(2, h.GetLevel(D(2026, 11, 3)));
        Assert.Equal(3, h.GetLevel(D(2026, 10, 30)));
        Assert.Equal(4, h.GetLevel(D(2026, 10, 29)));
        Assert.Equal(0, h.GetLevel(D(2026, 10, 1)));
    }

    [Fact]
    public void Thresholds_sirasiz_verilse_de_siralanir()
    {
        using var h = Make();
        h.Thresholds = new double[] { 30, 10, 20 };
        Assert.Equal(new double[] { 10, 20, 30 }, h.Thresholds);
        h.Thresholds = Array.Empty<double>();
        Assert.Null(h.Thresholds);
    }

    [Fact]
    public void Kontrol_varsayilan_seviyeler_aralikdaki_quantile_ile()
    {
        using var h = Make();
        for (int i = 1; i <= 8; i++) h.Values[D(2026, 10, i)] = i;
        h.Values[D(2020, 1, 1)] = 1000; // aralık dışı: quantile'ı etkilemez
        Assert.Equal(1, h.GetLevel(D(2026, 10, 1)));
        Assert.Equal(2, h.GetLevel(D(2026, 10, 3)));
        Assert.Equal(3, h.GetLevel(D(2026, 10, 6)));
        Assert.Equal(4, h.GetLevel(D(2026, 10, 8)));
    }

    // ---- Veri ----

    [Fact]
    public void Values_anahtarin_saat_kismi_atilir()
    {
        using var h = Make();
        h.Values[new DateTime(2026, 11, 3, 15, 30, 0)] = 5;
        Assert.Equal(5, h.GetValue(D(2026, 11, 3)));
        Assert.True(h.Values.ContainsKey(new DateTime(2026, 11, 3, 8, 0, 0)));
        Assert.True(h.Values.Remove(D(2026, 11, 3)));
        Assert.Equal(0, h.GetValue(D(2026, 11, 3)));
    }

    [Fact]
    public void SetValues_ayni_gunleri_toplar_ve_oncekini_siler()
    {
        using var h = Make();
        h.Values[D(2026, 5, 5)] = 99;
        h.SetValues(new[]
        {
            new KeyValuePair<DateTime, double>(new DateTime(2026, 11, 3, 9, 0, 0), 4),
            new KeyValuePair<DateTime, double>(new DateTime(2026, 11, 3, 18, 0, 0), 6),
        });
        Assert.Equal(10, h.GetValue(D(2026, 11, 3)));
        Assert.Equal(0, h.GetValue(D(2026, 5, 5)));
        h.Clear();
        Assert.Empty(h.Values);
    }

    [Fact]
    public void Total_yalniz_aralik_ici_pozitif_degerler()
    {
        using var h = Make();
        h.Values[D(2026, 11, 3)] = 10;
        h.Values[D(2026, 11, 2)] = 5;
        h.Values[D(2026, 11, 1)] = -4;
        h.Values[D(2024, 1, 1)] = 1000;
        Assert.Equal(15, h.Total);
    }

    // ---- Otomatik hücre boyutu / yerleşim ----

    [Fact]
    public void AutoCell_genislige_sigar_ve_sinirlanir()
    {
        Assert.Equal(12, OndaCalendarHeatmap.AutoCell(800, 53, 3, 8, 18));
        Assert.Equal(18, OndaCalendarHeatmap.AutoCell(2000, 53, 3, 8, 18));
        Assert.Equal(8, OndaCalendarHeatmap.AutoCell(300, 53, 3, 8, 18));
        Assert.Equal(8, OndaCalendarHeatmap.AutoCell(500, 0, 3, 8, 18));
    }

    [Fact]
    public void Hucre_boyutu_otomatik_sinirlar_icinde()
    {
        using var wide = Make(3000);
        using var narrow = Make(200);
        Assert.Equal(OndaDpi.ScaleFor(18, wide.DeviceDpi), wide.CellBounds(D(2026, 11, 3)).Width);
        Assert.Equal(OndaDpi.ScaleFor(8, narrow.DeviceDpi), narrow.CellBounds(D(2026, 11, 3)).Width);
    }

    [Fact]
    public void AutoFit_kapaliyken_CellSize_kullanilir()
    {
        using var h = Make(3000);
        h.AutoFit = false;
        h.CellSize = 14;
        Assert.Equal(OndaDpi.ScaleFor(14, h.DeviceDpi), h.CellBounds(D(2026, 11, 3)).Width);
    }

    [Fact]
    public void Hucre_konumlari_pazartesi_ustte_hafta_sagda()
    {
        using var h = Make();
        var mon = h.CellBounds(D(2026, 11, 2));
        var tue = h.CellBounds(D(2026, 11, 3));
        var nextMon = h.CellBounds(D(2026, 11, 9)); // bitişten sonra: sütun yine hesaplanır
        Assert.Equal(mon.X, tue.X);
        Assert.True(tue.Y > mon.Y);
        Assert.True(nextMon.X > mon.X);
        Assert.Equal(mon.Y, nextMon.Y);
    }

    [Fact]
    public void TryDateAt_her_gunun_merkezi_kendi_gunune_cikar()
    {
        using var h = Make();
        int n = 0;
        for (var d = h.StartDate; d <= h.EndDate; d = d.AddDays(1), n++)
        {
            var r = h.CellBounds(d);
            Assert.True(h.TryDateAt(new Point(r.X + r.Width / 2, r.Y + r.Height / 2), out var got), d.ToString("d"));
            Assert.Equal(d, got);
        }
        Assert.True(n >= 365);
        Assert.False(h.TryDateAt(new Point(0, 0), out _));
        Assert.False(h.TryDateAt(new Point(-5, 40), out _));
    }

    [Fact]
    public void TryDateAt_aralik_disi_gun_yok()
    {
        using var h = Make();
        var r = h.CellBounds(h.EndDate.AddDays(1));
        Assert.False(h.TryDateAt(new Point(r.X + r.Width / 2, r.Y + r.Height / 2), out _));
    }

    [Fact]
    public void Tercih_edilen_yukseklik_icerige_gore()
    {
        using var h = Make();
        int wide = h.GetPreferredSize(new Size(1000, 0)).Height;
        int narrow = h.GetPreferredSize(new Size(400, 0)).Height;
        Assert.True(wide > 0 && narrow > 0 && narrow < wide);
        h.ShowFooter = false;
        Assert.True(h.GetPreferredSize(new Size(1000, 0)).Height < wide);
        h.Mode = OndaHeatmapMode.Month;
        Assert.True(h.GetPreferredSize(new Size(400, 0)).Height > narrow);
    }

    [Fact]
    public void Ay_gorunumu_hucre_konumlari_ve_aralik()
    {
        using var h = Make(420);
        h.Mode = OndaHeatmapMode.Month;
        var sun = h.CellBounds(D(2026, 11, 1));
        var mon = h.CellBounds(D(2026, 11, 2));
        Assert.True(sun.X > mon.X);
        Assert.True(mon.Y > sun.Y);
        Assert.True(h.TryDateAt(new Point(sun.X + 2, sun.Y + 2), out var d));
        Assert.Equal(D(2026, 11, 1), d);
        var out1 = h.CellBounds(D(2026, 10, 31));
        Assert.False(h.TryDateAt(new Point(out1.X + out1.Width / 2, out1.Y + out1.Height / 2), out _));
    }

    // ---- Klavye ----

    [Fact]
    public void Navigate_yil_gorunumu()
    {
        var min = D(2025, 11, 3); var max = D(2026, 11, 3);
        var cur = D(2026, 6, 10); // Çarşamba
        Assert.Equal(D(2026, 6, 17), OndaCalendarHeatmap.Navigate(cur, Keys.Right, false, min, max));
        Assert.Equal(D(2026, 6, 3), OndaCalendarHeatmap.Navigate(cur, Keys.Left, false, min, max));
        Assert.Equal(D(2026, 6, 11), OndaCalendarHeatmap.Navigate(cur, Keys.Down, false, min, max));
        Assert.Equal(D(2026, 6, 9), OndaCalendarHeatmap.Navigate(cur, Keys.Up, false, min, max));
        Assert.Equal(D(2026, 6, 8), OndaCalendarHeatmap.Navigate(cur, Keys.Home, false, min, max));
        Assert.Equal(D(2026, 6, 14), OndaCalendarHeatmap.Navigate(cur, Keys.End, false, min, max));
        Assert.Equal(D(2026, 7, 10), OndaCalendarHeatmap.Navigate(cur, Keys.PageDown, false, min, max));
        Assert.Equal(D(2026, 5, 10), OndaCalendarHeatmap.Navigate(cur, Keys.PageUp, false, min, max));
        Assert.Equal(min, OndaCalendarHeatmap.Navigate(cur, Keys.Home, false, min, max, ctrl: true));
        Assert.Equal(max, OndaCalendarHeatmap.Navigate(cur, Keys.End, false, min, max, ctrl: true));
    }

    [Fact]
    public void Navigate_aralik_disina_cikmaz()
    {
        var min = D(2025, 11, 3); var max = D(2026, 11, 3);
        Assert.Equal(max, OndaCalendarHeatmap.Navigate(max, Keys.Right, false, min, max));
        Assert.Equal(max, OndaCalendarHeatmap.Navigate(D(2026, 11, 1), Keys.PageDown, false, min, max));
        Assert.Equal(min, OndaCalendarHeatmap.Navigate(min, Keys.Up, false, min, max));
        Assert.Equal(min, OndaCalendarHeatmap.Navigate(D(2025, 11, 6), Keys.Home, false, min, max, false));
    }

    [Fact]
    public void Navigate_ay_gorunumunde_oklar_yer_degistirir()
    {
        var min = D(1900, 1, 1); var max = D(2999, 12, 31);
        var cur = D(2026, 1, 31);
        Assert.Equal(D(2026, 2, 1), OndaCalendarHeatmap.Navigate(cur, Keys.Right, true, min, max));
        Assert.Equal(D(2026, 2, 7), OndaCalendarHeatmap.Navigate(cur, Keys.Down, true, min, max));
        Assert.Equal(D(2026, 1, 24), OndaCalendarHeatmap.Navigate(cur, Keys.Up, true, min, max));
        Assert.Equal(D(2026, 2, 28), OndaCalendarHeatmap.Navigate(cur, Keys.PageDown, true, min, max));
    }

    [Fact]
    public void Klavye_ilk_ok_bugunu_secer_sonra_gezer_Enter_DayClick()
    {
        using var h = Make();
        h.Values[D(2026, 11, 10)] = 7;
        OndaHeatmapDayEventArgs? clicked = null;
        int changed = 0;
        h.DayClick += (_, e) => clicked = e;
        h.SelectedDateChanged += (_, _) => changed++;

        h.Press(Keys.Right);
        Assert.Equal(D(2026, 11, 3), h.SelectedDate);
        h.Press(Keys.Left); // 27 Ekim; sonra +7 yine bugün
        h.Press(Keys.Right);
        Assert.Equal(D(2026, 11, 3), h.SelectedDate);
        h.Press(Keys.End);
        Assert.Equal(D(2026, 11, 3), h.SelectedDate); // 8 Kasım > bitiş: bitişe kenetlenir
        h.Press(Keys.Home);
        Assert.Equal(D(2026, 11, 2), h.SelectedDate);
        Assert.Equal(4, changed); // 3 Kas, 27 Eki, 3 Kas, 2 Kas (End yerinde kaldı)
        Assert.Null(clicked);
    }

    [Fact]
    public void Klavye_Enter_secili_gun_icin_DayClick_tetikler()
    {
        using var h = Make();
        h.Values[D(2026, 11, 2)] = 7;
        OndaHeatmapDayEventArgs? clicked = null;
        h.DayClick += (_, e) => clicked = e;
        h.Press(Keys.Enter);
        Assert.Null(clicked); // seçili gün yok
        h.SelectedDate = D(2026, 11, 2);
        h.Press(Keys.Enter);
        Assert.NotNull(clicked);
        Assert.Equal(D(2026, 11, 2), clicked!.Date);
        Assert.Equal(7, clicked.Value);
    }

    [Fact]
    public void Klavye_Shift_ok_aralik_secer_Escape_temizler()
    {
        using var h = Make();
        h.AllowRangeSelect = true;
        h.Values[D(2026, 10, 27)] = 3;
        h.Values[D(2026, 10, 28)] = 4;
        OndaHeatmapRangeEventArgs? got = null;
        h.RangeSelected += (_, e) => got = e;
        h.SelectedDate = D(2026, 10, 28);
        h.Press(Keys.Up, shift: true);
        Assert.Equal(D(2026, 10, 27), h.SelectedDate);
        Assert.Equal(D(2026, 10, 27), h.SelectedFrom);
        Assert.Equal(D(2026, 10, 28), h.SelectedTo);
        Assert.NotNull(got);
        Assert.Equal(7, got!.Total);
        h.Press(Keys.Escape);
        Assert.Null(h.SelectedFrom);
        Assert.Null(h.SelectedDate);
    }

    [Fact]
    public void Klavye_Shift_aralik_kapaliyken_tekli_secim()
    {
        using var h = Make();
        h.SelectedDate = D(2026, 10, 28);
        h.Press(Keys.Up, shift: true);
        Assert.Null(h.SelectedFrom);
        Assert.Equal(D(2026, 10, 27), h.SelectedDate);
    }

    [Fact]
    public void Ay_gorunumunde_PageDown_ayi_degistirir()
    {
        using var h = Make();
        h.Mode = OndaHeatmapMode.Month;
        Assert.Equal(D(2026, 11, 1), h.ViewMonth);
        h.Press(Keys.Down); // ilk basış bugünü seçer
        Assert.Equal(D(2026, 11, 3), h.SelectedDate);
        h.Press(Keys.PageDown);
        Assert.Equal(D(2026, 12, 3), h.SelectedDate);
        Assert.Equal(D(2026, 12, 1), h.ViewMonth);
        h.Press(Keys.Right, ctrl: false);
        h.Press(Keys.Home);
        Assert.Equal(D(2026, 11, 30), h.SelectedDate);
        Assert.Equal(D(2026, 11, 1), h.ViewMonth);
    }

    [Fact]
    public void SelectedDate_degisince_olay_bir_kez()
    {
        using var h = Make();
        int n = 0;
        h.SelectedDateChanged += (_, _) => n++;
        h.SelectedDate = D(2026, 11, 3);
        h.SelectedDate = new DateTime(2026, 11, 3, 14, 0, 0);
        Assert.Equal(1, n);
        h.ClearSelection();
        Assert.Equal(2, n);
        Assert.Null(h.SelectedDate);
    }

    [Fact]
    public void AllowRangeSelect_kapatilinca_aralik_temizlenir()
    {
        using var h = Make();
        h.AllowRangeSelect = true;
        h.SelectedDate = D(2026, 10, 28);
        h.Press(Keys.Up, shift: true);
        Assert.NotNull(h.SelectedFrom);
        h.AllowRangeSelect = false;
        Assert.Null(h.SelectedFrom);
    }

    // ---- Metinler ----

    [Fact]
    public void DateText_turkce()
    {
        var s = OndaStrings.Turkish();
        Assert.Equal("3 Kasım 2026 Salı", OndaCalendarHeatmap.DateText(D(2026, 11, 3), s));
        Assert.Equal("3 Kas 2026", OndaCalendarHeatmap.ShortDateText(D(2026, 11, 3), s));
        Assert.Equal("Kasım 2026", OndaCalendarHeatmap.MonthTitle(D(2026, 11, 20), s));
    }

    [Fact]
    public void TooltipText_deger_birim_tarih()
    {
        var s = OndaStrings.Turkish();
        Assert.Equal("12 sipariş · 3 Kasım 2026 Salı", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 12, "sipariş", null, s, Tr));
        Assert.Equal("1.284 sipariş · 3 Kasım 2026 Salı", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 1284, "sipariş", null, s, Tr));
        Assert.Equal("Kayıt yok · 3 Kasım 2026 Salı", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 0, "sipariş", null, s, Tr));
        Assert.Equal("12,5 · 3 Kasım 2026 Salı", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 12.5, "", null, s, Tr));
        Assert.Equal("3 Kasım 2026 Salı: 12 sipariş", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 12, "sipariş", "{2}: {0} {1}", s, Tr));
    }

    [Fact]
    public void TooltipText_ingilizce()
    {
        var en = OndaStrings.English();
        Assert.Equal("12 orders on Tuesday, November 3, 2026", OndaCalendarHeatmap.TooltipText(D(2026, 11, 3), 12, "orders", null, en, Tr));
    }

    [Fact]
    public void SummaryText_yil_aralik_ay()
    {
        var s = OndaStrings.Turkish();
        var K = OndaCalendarHeatmap.SummaryKind.Year;
        Assert.Equal("Son bir yılda 1.284 sipariş", OndaCalendarHeatmap.SummaryText(1284, "sipariş", null, K, "", s, Tr));
        Assert.Equal("Son bir yılda 5", OndaCalendarHeatmap.SummaryText(5, "", null, K, "", s, Tr));
        Assert.Equal("1 Oca 2026 – 31 Mar 2026 arasında 40 sipariş",
            OndaCalendarHeatmap.SummaryText(40, "sipariş", null, OndaCalendarHeatmap.SummaryKind.Range,
                OndaCalendarHeatmap.PeriodText(D(2026, 1, 1), D(2026, 3, 31), s), s, Tr));
        Assert.Equal("Kasım 2026 ayında 12 sipariş", OndaCalendarHeatmap.SummaryText(12, "sipariş", null, OndaCalendarHeatmap.SummaryKind.Month, "Kasım 2026", s, Tr));
        Assert.Equal("Toplam: 7 gün", OndaCalendarHeatmap.SummaryText(7, "gün", "Toplam: {0} {1}", K, "", s, Tr));
    }

    [Fact]
    public void FormatValue_tam_ve_kesirli()
    {
        Assert.Equal("1.284", OndaCalendarHeatmap.FormatValue(1284, Tr));
        Assert.Equal("12,5", OndaCalendarHeatmap.FormatValue(12.5, Tr));
        Assert.Equal("0", OndaCalendarHeatmap.FormatValue(0, Tr));
    }

    [Fact]
    public void ValueFormatter_ipucunu_tamamen_degistirir_ve_ValueUnit_bos_birim_gizler()
    {
        using var h = Make();
        h.ValueFormatter = (d, v) => $"{d:yyyy-MM-dd}={v}";
        h.Values[D(2026, 11, 3)] = 9;
        Assert.Equal("2026-11-03=9", h.ValueFormatter!(D(2026, 11, 3), 9));
        Assert.Null(h.ValueUnit);
        h.ValueUnit = "sipariş";
        Assert.Equal("sipariş", h.ValueUnit);
    }

    // ---- Renk ölçeği ----

    [Fact]
    public void BuildScale_bes_ayri_renk_son_seviye_vurgu()
    {
        var accent = Color.FromArgb(37, 99, 235);
        var scale = OndaCalendarHeatmap.BuildScale(accent, OndaTheme.Colors, false);
        Assert.Equal(5, scale.Length);
        Assert.Equal(5, scale.Select(c => c.ToArgb()).Distinct().Count());
        Assert.Equal(accent.ToArgb(), scale[4].ToArgb());
        for (int i = 1; i < 4; i++) Assert.True(OndaCalendarHeatmap.Luma(scale[i + 1]) < OndaCalendarHeatmap.Luma(scale[i]));
        var dark = OndaCalendarHeatmap.BuildScale(accent, OndaTheme.Colors, true);
        Assert.Equal(5, dark.Select(c => c.ToArgb()).Distinct().Count());
        Assert.Equal(ColorX.Readable(accent).ToArgb(), dark[4].ToArgb());
    }

    [Fact]
    public void ColorScale_ozel_deger_5_olmali_null_varsayilana_doner()
    {
        using var h = Make();
        Assert.Equal(5, h.ColorScale.Length);
        Assert.Throws<ArgumentException>(() => h.ColorScale = new[] { Color.Red, Color.Blue });
        var custom = new[] { Color.Gray, Color.LightGreen, Color.Green, Color.DarkGreen, Color.Black };
        h.ColorScale = custom;
        Assert.Equal(custom.Select(c => c.ToArgb()), h.ColorScale.Select(c => c.ToArgb()));
        h.ColorScale = null!;
        Assert.NotEqual(Color.Gray.ToArgb(), h.ColorScale[0].ToArgb());
    }

    [Fact]
    public void Accent_olcegi_degistirir()
    {
        using var h = Make();
        var before = h.ColorScale[4];
        h.Accent = Color.SeaGreen;
        var expected = OndaTheme.Mode == OndaThemeMode.Dark ? ColorX.Readable(Color.SeaGreen) : Color.SeaGreen;
        Assert.Equal(expected.ToArgb(), h.ColorScale[4].ToArgb());
        Assert.NotEqual(before.ToArgb(), h.ColorScale[4].ToArgb());
        h.Accent = Color.Empty;
        Assert.Equal(before.ToArgb(), h.ColorScale[4].ToArgb());
    }

    // ---- Dalga ----

    [Fact]
    public void WaveProgress_basta_sifir_sonda_bir_ve_soldan_saga()
    {
        for (int order = 0; order < 53; order += 13)
        {
            Assert.Equal(0f, OndaCalendarHeatmap.WaveProgress(0f, order, 53));
            Assert.Equal(1f, OndaCalendarHeatmap.WaveProgress(1f, order, 53));
        }
        float first = OndaCalendarHeatmap.WaveProgress(0.5f, 0, 53);
        float last = OndaCalendarHeatmap.WaveProgress(0.5f, 52, 53);
        Assert.True(first > last);
    }

    // ---- Metinler (OndaStrings) ----

    [Fact]
    public void Strings_turkce_ve_ingilizce_dolu()
    {
        foreach (var s in new[] { OndaStrings.Turkish(), OndaStrings.English() })
        {
            Assert.Contains("{0", s.HeatmapSummaryFormat);
            Assert.Contains("{0", s.HeatmapSummaryRangeFormat);
            Assert.Contains("{2", s.HeatmapSummaryRangeFormat);
            Assert.Contains("{0", s.HeatmapSummaryMonthFormat);
            Assert.Contains("{2", s.HeatmapTooltipFormat);
            Assert.Contains("{0", s.HeatmapNoValueFormat);
            Assert.Contains("{3", s.HeatmapDateFormat);
            Assert.False(string.IsNullOrWhiteSpace(s.HeatmapLess));
        }
        Assert.Equal("Less", OndaStrings.English().HeatmapLess);
    }
}
