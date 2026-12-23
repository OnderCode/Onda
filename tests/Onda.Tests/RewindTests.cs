using System.ComponentModel;
using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaChangeLog (geçmiş hesabı) ve OndaRewind (tablonun geçmişi göstermesi).</summary>
[Collection("Motion")]
public class RewindTests
{
    sealed class Urun
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public int Stok { get; set; }
        public decimal Fiyat { get; set; }
    }

    static DateTime T(int hour, int minute = 0) => new(2026, 12, 21, hour, minute, 0);

    static readonly Urun Silinen = new() { Id = 3, Ad = "Pul", Stok = 7, Fiyat = 1m };

    // 1 Vida, 2 Somun, 4 Rondela (11:00'de eklendi); 3 Pul 12:00'de silindi
    static List<Urun> Bugun() => new()
    {
        new() { Id = 1, Ad = "Vida", Stok = 120, Fiyat = 5.25m },
        new() { Id = 2, Ad = "Somun", Stok = 40, Fiyat = 2m },
        new() { Id = 4, Ad = "Rondela", Stok = 5, Fiyat = 9m },
    };

    static OndaChangeLog<Urun> Log()
    {
        var log = new OndaChangeLog<Urun>(u => u.Id);
        log.Load(new[]
        {
            OndaChange.Removed(T(12), 3, Silinen, "Can"),
            new OndaChange(T(9), 1, "Fiyat", 4m, 4.5m, "Ayşe"),
            new OndaChange(T(10), 1, "Fiyat", 4.5m, 5.25m, "Can"),
            OndaChange.Added(T(11), 4, "Ayşe"),
            new OndaChange(T(9, 30), 3, "Stok", 10, 7),
            new OndaChange(T(13), 2, "Stok", 200, 40),
        });
        return log;
    }

    static (OndaRewind bar, OndaGrid grid, List<Urun> rows, OndaChangeLog<Urun> log) Make(bool edit = false)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        var rows = Bugun();
        var grid = new OndaGrid { Size = new Size(600, 300), DataSource = rows, AllowEdit = edit };
        var log = Log();
        var bar = new OndaRewind { Grid = grid, Log = log, Clock = () => T(18) };
        return (bar, grid, rows, log);
    }

    static object? Cell(OndaGrid g, int id, string field) =>
        g.GetValue(g.Columns.First(c => c.Field == field), g.AllRows.Cast<Urun>().First(u => u.Id == id));

    static int[] Ids(OndaGrid g) => g.VisibleRows.Cast<Urun>().Select(u => u.Id).ToArray();

    // ---- Günlük ----

    [Fact]
    public void Degisiklikler_zamana_gore_siralanir_ayni_an_gelis_sirasini_korur()
    {
        var log = new OndaChangeLog<Urun>(u => u.Id);
        log.Add(new OndaChange(T(10), 1, "A", 1, 2));
        log.Add(new OndaChange(T(9), 1, "B", 1, 2));
        log.AddRange(new[] { new OndaChange(T(9), 1, "C", 1, 2), new OndaChange(T(9), 1, "D", 1, 2) });
        Assert.Equal(new[] { "B", "C", "D", "A" }, log.Changes.Select(c => c.Field));
        Assert.Equal(0, log.PositionAt(T(8)));
        Assert.Equal(3, log.PositionAt(T(9)));
        Assert.Equal(4, log.PositionAt(T(23)));
    }

    [Fact]
    public void Deger_sonraki_ilk_degisikligin_eski_degeridir()
    {
        var log = Log(); var vida = Bugun()[0];
        Assert.True(log.TryGetValueAt(vida, "fiyat", log.PositionAt(T(8)), out var v)); // alan adı büyük/küçük harf duyarsız
        Assert.Equal(4m, v);
        Assert.True(log.TryGetValueAt(vida, "Fiyat", log.PositionAt(T(9)), out v));
        Assert.Equal(4.5m, v);
        Assert.False(log.TryGetValueAt(vida, "Fiyat", log.PositionAt(T(10)), out _));
        Assert.False(log.TryGetValueAt(vida, "Ad", 0, out _));
        Assert.Equal(2, log.HistoryOf(vida, "Fiyat").Count);
    }

    [Fact]
    public void Satirlar_eklenmeden_once_yok_silinmeden_once_var()
    {
        var log = Log(); var rows = Bugun();
        int[] At(DateTime t) => log.RowsAt(rows, log.PositionAt(t)).Cast<Urun>().Select(u => u.Id).ToArray();
        Assert.Equal(new[] { 1, 2, 3 }, At(T(10)));
        Assert.Equal(new[] { 1, 2, 4, 3 }, At(T(11)));
        Assert.Equal(new[] { 1, 2, 4 }, At(T(12)));
    }

    [Fact]
    public void Silinip_yeniden_eklenen_kayit_silinmeden_onceki_halini_gosterir()
    {
        var eski = new Urun { Id = 1, Ad = "Eski", Stok = 3 };
        var yeni = new Urun { Id = 1, Ad = "Yeni", Stok = 9 };
        var log = new OndaChangeLog<Urun>(u => u.Id);
        log.Load(new[]
        {
            OndaChange.Removed(T(9), 1, eski), OndaChange.Added(T(10), 1), new OndaChange(T(11), 1, "Stok", 8, 9),
        });
        Assert.Same(eski, Assert.Single(log.RowsAt(new[] { yeni }, 0)));
        Assert.False(log.TryGetValueAt(eski, "Stok", 0, out _)); // yeni kaydın değişikliği eskisine karışmaz
        Assert.Empty(log.RowsAt(new[] { yeni }, 1));
        Assert.Same(yeni, Assert.Single(log.RowsAt(new[] { yeni }, 2)));
        Assert.True(log.TryGetValueAt(yeni, "Stok", 2, out var v));
        Assert.Equal(8, v);
    }

    [Theory]
    [InlineData("5.25", typeof(decimal))]
    [InlineData("2026-12-21", typeof(DateTime))]
    [InlineData("1", typeof(bool?))]
    [InlineData("Friday", typeof(DayOfWeek))]
    public void Metin_saklanan_deger_alanin_turune_cevrilir(string text, Type type)
    {
        var v = new OndaChange(T(9), 1, "X", text, "").OldAs(type);
        Assert.IsType(Nullable.GetUnderlyingType(type) ?? type, v);
        if (v is decimal d) Assert.Equal(5.25m, d); // kültürden bağımsız
    }

    [Fact]
    public void Cevrilemeyen_deger_oldugu_gibi_kalir() =>
        Assert.Equal("yok", new OndaChange(T(9), 1, "X", "yok", null).OldAs(typeof(int)));

    // Rastgele geçmiş: kaydedilen her anın kopyasıyla karşılaştır
    [Fact]
    public void Rastgele_gecmis_kopyalarla_ayni()
    {
        var rnd = new Random(42);
        var log = new OndaChangeLog<Urun>(u => u.Id);
        var rows = new List<Urun>();
        var snaps = new List<Dictionary<int, (int, string)>>();
        Dictionary<int, (int, string)> Snap() => rows.ToDictionary(u => u.Id, u => (u.Stok, u.Ad));
        snaps.Add(Snap());
        var t = T(0);
        for (int i = 0; i < 1500; i++)
        {
            t = t.AddSeconds(rnd.Next(0, 3));
            int op = rnd.Next(10), id = rnd.Next(30);
            var u = rows.FirstOrDefault(x => x.Id == id);
            if (u == null) { u = new Urun { Id = id, Ad = "a" + i, Stok = i }; rows.Add(u); log.Add(OndaChange.Added(t, id)); }
            else if (op == 0) { rows.Remove(u); log.Add(OndaChange.Removed(t, id, u)); }
            else if (op < 6) { log.Add(new OndaChange(t, id, "Stok", u.Stok, i)); u.Stok = i; }
            else { log.Add(new OndaChange(t, id, "Ad", u.Ad, "b" + i)); u.Ad = "b" + i; }
            snaps.Add(Snap());
        }
        for (int p = 0; p <= log.Count; p += 7)
        {
            var got = log.RowsAt(rows, p).Cast<Urun>().ToDictionary(u => u.Id, u => (
                log.TryGetValueAt(u, "Stok", p, out var s) ? (int)s! : u.Stok, log.TryGetValueAt(u, "Ad", p, out var a) ? (string)a! : u.Ad));
            Assert.Equal(snaps[p].OrderBy(x => x.Key), got.OrderBy(x => x.Key));
        }
    }

    // ---- Tablo ----

    [Fact]
    public void Tablo_o_anki_satirlari_degerleri_ve_toplami_gosterir()
    {
        var (bar, grid, rows, _) = Make();
        using (bar) using (grid)
        {
            bar.GoTo(T(10, 30));
            Assert.True(bar.IsRewound); Assert.True(grid.IsRewound);
            Assert.Equal(new[] { 1, 2, 3 }, Ids(grid));
            Assert.Equal(200, Cell(grid, 2, "Stok"));
            Assert.Equal(120d + 200 + 7, grid.Sum(grid.Columns.First(c => c.Field == "Stok")));
            Assert.Equal(40, rows[1].Stok); // kaydın kendisine dokunulmaz
            bar.GoToNow();
            Assert.False(grid.IsRewound); Assert.Null(bar.Time);
            Assert.Equal(new[] { 1, 2, 4 }, Ids(grid));
            Assert.Equal(40, Cell(grid, 2, "Stok"));
        }
    }

    [Fact]
    public void Siralama_ve_filtre_o_ana_gore()
    {
        var (bar, grid, _, _) = Make();
        using (bar) using (grid)
        {
            var stok = grid.Columns.First(c => c.Field == "Stok");
            grid.Sort(stok, descending: true);
            Assert.Equal(new[] { 1, 2, 4 }, Ids(grid));
            bar.GoTo(T(12, 30));
            Assert.Equal(new[] { 2, 1, 4 }, Ids(grid));
            stok.FilterText = ">150"; grid.ApplyView();
            Assert.Equal(new[] { 2 }, Ids(grid));
            bar.GoToNow();
            Assert.Empty(Ids(grid));
        }
    }

    [Fact]
    public void Adim_adim_gezinme_son_gecilen_degisikligi_anlatir()
    {
        var (bar, grid, _, log) = Make();
        using (bar) using (grid)
        {
            int events = 0; bar.PositionChanged += (_, _) => events++;
            Assert.False(bar.GoToNext());
            Assert.True(bar.GoToPrevious());
            Assert.Same(log.Changes[5], bar.CurrentChange);
            Assert.Equal(200, Cell(grid, 2, "Stok"));
            Assert.Contains("Somun · Stok: 200 → 40", bar.InfoText);
            bar.GoToPrevious();
            Assert.Contains("Can · Pul silindi", bar.InfoText);
            Assert.Contains(3, Ids(grid));
            bar.GoToNext(); bar.GoToNext();
            Assert.False(bar.IsRewound);
            Assert.Equal(4, events);
        }
    }

    [Fact]
    public void Hucrenin_degisiklikleri_arasinda_gezinme()
    {
        var (bar, grid, rows, log) = Make();
        using (bar) using (grid)
        {
            var fiyat = grid.Columns.First(c => c.Field == "Fiyat");
            Assert.True(bar.GoToCellChange(rows[0], fiyat, previous: true));
            Assert.Equal(4.5m, Cell(grid, 1, "Fiyat"));
            Assert.True(bar.GoToCellChange(rows[0], fiyat, previous: true));
            Assert.Equal(4m, Cell(grid, 1, "Fiyat"));
            Assert.False(bar.GoToCellChange(rows[0], fiyat, previous: true));
            Assert.True(bar.GoToCellChange(rows[0], fiyat, previous: false));
            Assert.Equal(4.5m, Cell(grid, 1, "Fiyat"));
        }
    }

    [Fact]
    public void Gecmiste_salt_okunur_bugune_donunce_duzenlenir()
    {
        var (bar, grid, rows, _) = Make(edit: true);
        using (bar) using (grid)
        {
            grid.SelectedItem = rows[0];
            bar.GoTo(T(9));
            Assert.False(grid.BeginEdit());
            Assert.False(grid.CanReorderRows);
        }
    }

    [Fact]
    public void Geri_getirme_degeri_yazar_ve_bugune_doner()
    {
        var (bar, grid, rows, _) = Make(edit: true);
        using (bar) using (grid)
        {
            var stok = grid.Columns.First(c => c.Field == "Stok");
            OndaCellEventArgs? changed = null; grid.CellValueChanged += (_, e) => changed = e;
            bar.RecordEdits = true;
            bar.GoTo(T(12, 30));
            Assert.False(bar.Restore(rows[0], stok)); // değer zaten aynı
            Assert.True(bar.Restore(rows[1], stok));
            Assert.Equal(200, rows[1].Stok);
            Assert.False(grid.IsRewound);
            Assert.Equal(40, changed!.OldValue);
            Assert.Equal(7, bar.Log!.Count); // geri getirme de geçmişe yazıldı
            Assert.False(bar.IsRewound);
        }
    }

    [Fact]
    public void Geri_getirme_iptal_ve_uygulamaca_yazma()
    {
        var (bar, grid, rows, _) = Make(edit: false);
        using (bar) using (grid)
        {
            var stok = grid.Columns.First(c => c.Field == "Stok");
            bar.GoTo(T(12, 30));
            Assert.False(bar.Restore(rows[1], stok)); // tablo düzenlenemez, olay da dinlenmiyor
            bool cancel = true;
            bar.Restoring += (_, e) => { e.Cancel = cancel; e.Handled = true; if (!cancel) ((Urun)e.Item).Stok = (int)e.Value!; };
            Assert.False(bar.Restore(rows[1], stok));
            Assert.True(bar.IsRewound);
            cancel = false;
            Assert.True(bar.Restore(rows[1], stok));
            Assert.Equal(200, rows[1].Stok);
        }
    }

    [Fact]
    public void Silinen_satir_geri_getirilemez_ama_menusu_calisir()
    {
        var (bar, grid, _, _) = Make(edit: true);
        using (bar) using (grid)
        {
            var stok = grid.Columns.First(c => c.Field == "Stok");
            bar.GoTo(T(9));
            Assert.Equal(10, Cell(grid, 3, "Stok"));
            Assert.False(bar.Restore(Silinen, stok));
            Assert.False(bar.CellMenu(Silinen, stok).Items[0].Enabled);
        }
    }

    [Fact]
    public void Gecmisteyken_gelen_degisiklik_ani_bozmaz()
    {
        var (bar, grid, rows, log) = Make();
        using (bar) using (grid)
        {
            bar.GoTo(T(10, 30));
            rows[0].Stok = 1;
            log.Add(new OndaChange(T(17), 1, "Stok", 120, 1));
            Assert.Equal(120, Cell(grid, 1, "Stok"));
            log.Add(new OndaChange(T(8), 2, "Ad", "Cıvata", "Somun")); // geriden gelen kayıt
            Assert.Equal(new[] { 1, 2, 3 }, Ids(grid));
            log.Clear();
            Assert.False(grid.IsRewound); Assert.False(bar.IsRewound);
            Assert.Equal(1, Cell(grid, 1, "Stok"));
        }
    }

    [Fact]
    public void Gecmisteyken_kaynak_yenilenirse_an_korunur()
    {
        var (bar, grid, rows, _) = Make();
        using (bar) using (grid)
        {
            bar.GoTo(T(12, 30));
            rows.Add(new Urun { Id = 9, Ad = "Yeni" });
            grid.RefreshData();
            Assert.Equal(200, Cell(grid, 2, "Stok"));
            bar.GoToNow();
            Assert.Contains(9, Ids(grid));
        }
    }

    [Fact]
    public void Geri_al_gecmisteyken_bugune_dondurur()
    {
        var (bar, grid, rows, _) = Make(edit: true);
        using (bar) using (grid)
        {
            grid.UndoStack = new OndaUndoStack();
            Assert.True(grid.TestSetCell(rows[0], grid.Columns.First(c => c.Field == "Stok"), 99));
            bar.GoTo(T(9));
            grid.UndoStack.Undo();
            Assert.False(grid.IsRewound);
            Assert.Equal(120, rows[0].Stok);
        }
    }

    [Fact]
    public void Cubuk_kapatilinca_tablo_bugune_doner()
    {
        var (bar, grid, _, _) = Make();
        using (grid)
        {
            using var menu = new ContextMenuStrip();
            grid.ContextMenuStrip = menu;
            bar.GoTo(T(9));
            Assert.Null(grid.ContextMenuStrip); // bugünkü kayda işlem yapan menü geçmişte açılmaz
            bar.Dispose();
            Assert.False(grid.IsRewound);
            Assert.Same(menu, grid.ContextMenuStrip);
        }
    }

    [Fact]
    public void DataTable_ile_calisir()
    {
        var dt = new System.Data.DataTable();
        dt.Columns.Add("Id", typeof(int)); dt.Columns.Add("Stok", typeof(int));
        dt.Rows.Add(1, 5);
        using var grid = new OndaGrid { DataSource = dt };
        var log = new OndaChangeLog<System.Data.DataRowView>(r => r["Id"]);
        log.Add(new OndaChange(T(9), 1, "Stok", "3", "5"));
        using var bar = new OndaRewind { Grid = grid, Log = log };
        bar.GoTo(T(8));
        Assert.Equal(3, grid.GetValue(grid.Columns.First(c => c.Field == "Stok"), grid.AllRows[0]));
    }

    [Fact]
    public void Bos_gunlukte_ve_tablosuz_hata_yok()
    {
        using var bar = new OndaRewind();
        bar.GoTo(T(9)); bar.GoToNow(); Assert.False(bar.GoToPrevious());
        using var grid = new OndaGrid { DataSource = Bugun() };
        bar.Grid = grid; bar.Log = new OndaChangeLog<Urun>(u => u.Id);
        bar.GoTo(T(9)); Assert.False(bar.GoToPrevious());
        using var bmp = new Bitmap(640, 84);
        bar.DrawToBitmap(bmp, new Rectangle(0, 0, 640, 84));
        Assert.False(grid.IsRewound);
    }

    [Fact]
    public void Klavye_ve_ekran_okuyucu()
    {
        var (bar, grid, _, _) = Make();
        using (bar) using (grid)
        {
            void Press(Control c, Keys k) => typeof(Control).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(c, new object[] { new KeyEventArgs(k) });
            Press(grid, Keys.Alt | Keys.PageUp);
            Assert.True(bar.IsRewound);
            Assert.Contains("200 → 40", bar.AccessibilityObject.Value);
            Assert.Equal(AccessibleRole.Slider, bar.AccessibilityObject.Role);
            Assert.Equal(3, bar.AccessibilityObject.GetChildCount());
            Press(grid, Keys.Escape);
            Assert.False(bar.IsRewound);
            Press(bar, Keys.Home);
            Assert.Equal(4m, Cell(grid, 1, "Fiyat"));
            Press(bar, Keys.End);
            Assert.False(bar.IsRewound);
            Press(bar, Keys.Control | Keys.Left);
            Assert.True(bar.IsRewound);
        }
    }

    sealed class Probe : OndaRewind
    {
        public void Down(int x, int y) => OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
        public void Drag(int x, int y) => OnMouseMove(new MouseEventArgs(MouseButtons.Left, 0, x, y, 0));
        public void Up(int x, int y) => OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
        public void Wheel(int x, int delta) => OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, x, 50, delta));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Fareyle_surukleme_ve_yakinlastirma(bool rtl)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        using var grid = new OndaGrid { Size = new Size(600, 300), DataSource = Bugun() };
        using var bar = new Probe { Size = new Size(600, 84), RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No, Grid = grid, Log = Log(), Clock = () => T(18) };
        int X(int x) => rtl ? 599 - x : x;
        int y = bar.Height * 50 / 84;
        bar.Down(X(200), y);
        Assert.True(bar.IsRewound);
        var mid = bar.Time!.Value;
        bar.Drag(X(-50), y); // çubuğun dışına taşınca başta kalır
        Assert.True(bar.Time < T(9));
        Assert.Equal(4m, Cell(grid, 1, "Fiyat"));
        bar.Drag(X(599), y);
        Assert.False(bar.IsRewound);
        bar.Drag(X(200), y);
        Assert.Equal(mid, bar.Time);
        bar.Up(X(200), y);
        var before = bar.View;
        bar.Wheel(X(200), 120);
        Assert.True(bar.View.To - bar.View.From < before.To - before.From);
        Assert.InRange(mid, bar.View.From, bar.View.To);
        bar.GoToNow();
        Assert.Equal(before.To, bar.View.To); // gidilen an görünür aralıkta kalır
        for (int i = 0; i < 5; i++) bar.Wheel(X(200), -120);
        Assert.Equal(before, bar.View);
    }

    [Fact]
    public void Buyuk_veride_sarma_akici()
    {
        var rows = Enumerable.Range(0, 10_000).Select(i => new Urun { Id = i, Ad = "Ürün " + i, Stok = i }).ToList();
        var rnd = new Random(1);
        var log = new OndaChangeLog<Urun>(u => u.Id);
        log.Load(Enumerable.Range(0, 100_000).Select(i => new OndaChange(T(0).AddSeconds(i), rnd.Next(10_000), "Stok", i, i + 1)));
        using var grid = new OndaGrid { Size = new Size(900, 600), DataSource = rows };
        grid.Sort(grid.Columns.First(c => c.Field == "Stok"));
        using var bar = new OndaRewind { Grid = grid, Log = log, Clock = () => T(0).AddDays(3) };
        bar.GoTo(T(1));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 20; i++) bar.GoTo(T(1).AddMinutes(i * 30));
        double ms = sw.Elapsed.TotalMilliseconds / 20;
        Console.WriteLine($"SARMA {ms:0.0} ms");
        Assert.True(ms < 500, $"{ms:0} ms"); // yavaş CI makinesi için geniş sınır
    }
}
