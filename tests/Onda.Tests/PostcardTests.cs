using System.Globalization;
using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaPostcard: kısayol, resme girenler, gizli kolon, karışık seçim, kopyalama ve kaydetme (gerçek pano kullanılmaz).</summary>
[Collection("Motion")]
public class PostcardTests
{
    internal sealed class Fatura
    {
        public string No { get; set; } = "";
        public string Musteri { get; set; } = "";
        public DateTime Vade { get; set; }
        public string Durum { get; set; } = "";
        public decimal Kalan { get; set; }
        public decimal Maliyet { get; set; }
        public string Bolge { get; set; } = "Marmara";
    }

    internal static List<Fatura> Rows(int n = 3) => Enumerable.Range(1, n).Select(i => new Fatura
    {
        No = "F-" + (1000 + i), Musteri = i == 3 ? "Xbeyaz Tekstil" : "Xalan Gıda", Vade = new DateTime(2026, 11, 1).AddDays(i), Durum = i % 2 == 0 ? "Gecikti" : "Bekliyor",
        Kalan = 100.5m * i, Maliyet = 77m,
    }).ToList();

    internal static OndaGrid MakeGrid(object rows)
    {
        var g = new OndaGrid { Size = new Size(700, 300), MultiSelect = true };
        g.Columns.Add(new OndaGridColumn("No", "Fatura", 100));
        g.Columns.Add(new OndaGridColumn("Musteri", "Müşteri", 200));
        g.Columns.Add(new OndaGridColumn("Vade", "Vade", 100, OndaColumnKind.Date));
        g.Columns.Add(new OndaGridColumn("Durum", "Durum", 100, OndaColumnKind.Badge));
        g.Columns.Add(new OndaGridColumn("Kalan", "Kalan", 120, OndaColumnKind.Money) { ShowTotal = true });
        g.Columns.Add(new OndaGridColumn("Maliyet", "Maliyet", 120, OndaColumnKind.Money) { ShowTotal = true });
        g.DataSource = rows;
        return g;
    }

    sealed class Rig : IDisposable
    {
        public readonly OndaGrid Grid;
        public readonly OndaPostcard Card;
        public readonly List<Size> Copied = new();
        public readonly List<string> Notes = new(), Asked = new();
        public bool Answer = true, ClipboardOk = true;
        public string? Path;
        public Action<PostcardForm>? OnShow;
        public int Shown;

        public Rig(int n = 3, int select = -1)
        {
            OndaStrings.Current = OndaStrings.Turkish();
            Grid = MakeGrid(Rows(n));
            foreach (var it in ((List<Fatura>)Grid.DataSource!).Take(select < 0 ? n : select)) Grid.SetSelected(it, true);
            Card = new OndaPostcard(Grid)
            {
                WriteImage = b => { Copied.Add(b.Size); return ClipboardOk; },
                AskPath = (_, _) => Path,
                Confirm = (_, q) => { Asked.Add(q); return Answer; },
                Notify = (t, _) => Notes.Add(t),
                Clock = () => new DateTime(2027, 1, 2, 10, 0, 0),
            };
            Card.ShowForm = f => { Shown++; OnShow?.Invoke(f); };
        }

        public PostcardData Data(params OndaGridColumn[] cols) => Card.Read(Grid, Grid.SelectedItems, cols.Length > 0 ? cols : Grid.ShownColumns.Where(c => !Card.IsLocked(c)).ToArray(), "");
        public void Dispose() { Card.Dispose(); Grid.Dispose(); }
    }

    static KeyEventArgs Down(OndaGrid g, Keys k)
    {
        var e = new KeyEventArgs(k);
        typeof(OndaGrid).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(g, new object[] { e });
        return e;
    }

    static void Press(Control c, Keys k) => c.GetType().GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(c, new object[] { new KeyEventArgs(k) });

    static OndaGridColumn Col(OndaGrid g, string field) => g.Columns.First(c => c.Field == field);

    const Keys Combo = Keys.Control | Keys.Shift | Keys.C;

    // ---- Kısayol ----

    [Fact]
    public void Kisayol_onizlemeyi_acar()
    {
        using var r = new Rig();
        Assert.True(Down(r.Grid, Combo).Handled);
        Assert.Equal(1, r.Shown);
    }

    [Fact]
    public void Kapaliyken_ve_kisayol_yokken_acilmaz()
    {
        using var r = new Rig(3, 0);
        r.Grid.SelectedIndex = -1;
        r.Card.Enabled = false;
        Down(r.Grid, Combo);
        r.Card.Enabled = true;
        r.Card.Shortcut = Keys.None;
        Down(r.Grid, Combo);
        Assert.Equal(0, r.Shown);
        Assert.Empty(r.Notes);
    }

    [Fact]
    public void Secili_kayit_yoksa_soyler()
    {
        using var r = new Rig(3, 0);
        r.Grid.SelectedIndex = -1;
        Assert.True(Down(r.Grid, Combo).Handled);
        Assert.Equal(0, r.Shown);
        Assert.Equal(new[] { "Önce tablodan kayıt seçin." }, r.Notes);
        Assert.Null(r.Card.Render());
    }

    [Fact]
    public void Tablodan_ayrilinca_kisayol_birakilir()
    {
        using var r = new Rig(3, 0);
        r.Grid.SelectedIndex = -1;
        r.Card.Dispose();
        Down(r.Grid, Combo);
        Assert.Empty(r.Notes);
        Assert.Null(r.Card.Grid);
    }

    // ---- Resme girenler ----

    [Fact]
    public void Toplam_yalniz_secili_kayitlarindir_ve_hepsini_kapsar()
    {
        using var r = new Rig(50, 45);
        r.Card.MaxRows = 10;
        var d = r.Data();
        Assert.Equal(10, d.Rows.Count);
        Assert.Equal("+35 kayıt daha", d.More);
        Assert.Equal("Toplam (45 kayıt)", d.TotalLabel);
        decimal sum = Rows(45).Sum(x => x.Kalan);
        Assert.Equal(sum.ToString("N2", CultureInfo.CurrentCulture), d.Totals[4]!.Replace(" " + r.Grid.CurrencySymbol, ""));
    }

    [Fact]
    public void Gizli_kolon_ve_NeverShow_resme_girmez()
    {
        using var r = new Rig();
        Col(r.Grid, "Vade").Visible = false;
        r.Card.NeverShow("maliyet"); // büyük küçük harf ve başlık fark etmez
        var d = r.Data();
        Assert.Equal(new[] { "No", "Musteri", "Durum", "Kalan" }, d.Columns.Select(c => c.Field));
        r.Card.NeverShow("Fatura");
        Assert.DoesNotContain(r.Data().Columns, c => c.Field == "No");
    }

    [Fact]
    public void Butun_kolonlar_kapaliysa_acilmaz()
    {
        using var r = new Rig();
        r.Card.NeverShow(r.Grid.Columns.Select(c => c.Field).ToArray());
        r.Card.Show();
        Assert.Equal(0, r.Shown);
        Assert.Single(r.Notes);
        Assert.Null(r.Card.Render());
    }

    [Fact]
    public void Baslik_tarih_ve_altbilgi()
    {
        using var r = new Rig();
        r.Card.Footer = " Örnek Ticaret ";
        var d = r.Data();
        Assert.Equal("Örnek Ticaret", d.Footer);
        Assert.Equal(new DateTime(2027, 1, 2).ToString("d MMMM yyyy", CultureInfo.CurrentCulture) + "  ·  3 kayıt", d.Subtitle);
        r.Card.ShowDate = false;
        Assert.Equal("3 kayıt", r.Data().Subtitle);
    }

    [Fact]
    public void Tek_kayitta_toplam_yazilmaz()
    {
        using var r = new Rig(3, 1);
        Assert.All(r.Data().Totals, Assert.Null);
        using var bmp = r.Card.Render();
        Assert.NotNull(bmp);
    }

    [Fact]
    public void Az_kolon_tablo_cok_kolon_alt_alta()
    {
        using var r = new Rig();
        Assert.True(new PostcardCard(r.Data(Col(r.Grid, "Musteri"), Col(r.Grid, "Kalan"))).IsTable);
        for (int i = 0; i < 4; i++) r.Grid.Columns.Add(new OndaGridColumn("Kalan", "Tutar " + i, 100, OndaColumnKind.Money));
        r.Grid.RefreshData();
        foreach (var it in ((List<Fatura>)r.Grid.DataSource!)) r.Grid.SetSelected(it, true);
        var wide = new PostcardCard(r.Data());
        Assert.False(wide.IsTable);
        // alt altayken de her kolona ilk kayıttan ulaşılır
        Assert.Equal(r.Grid.Columns.Count, wide.Hits.Select(h => h.Column).Distinct().Count());
    }

    [Fact]
    public void Resim_telefon_genisligini_asmaz_ve_uzun_listede_sinirli_kalir()
    {
        using var r = new Rig(120);
        r.Card.MaxRows = 500;
        Assert.Equal(100, r.Card.MaxRows);
        for (int i = 0; i < 6; i++) r.Grid.Columns.Add(new OndaGridColumn("Musteri", "Uzun alan " + i, 100));
        r.Grid.RefreshData();
        foreach (var it in ((List<Fatura>)r.Grid.DataSource!)) r.Grid.SetSelected(it, true);
        using var bmp = r.Card.Render()!;
        Assert.True(bmp.Width <= PostcardCard.MaxWidth * 2);
        Assert.True(bmp.Height <= 16001);
    }

    [Fact]
    public void Koyu_temada_da_resim_aciktir()
    {
        using var r = new Rig();
        var old = OndaTheme.Mode;
        try
        {
            OndaTheme.Apply(OndaThemeMode.Dark);
            using var bmp = r.Card.Render()!;
            Assert.Equal(Color.White.ToArgb(), bmp.GetPixel(4, bmp.Height - 4).ToArgb());
        }
        finally { OndaTheme.Apply(old); }
    }

    [Fact]
    public void Gecmisteyken_tarih_resme_yazilir()
    {
        using var r = new Rig();
        r.Grid.SetPast(new Past(new DateTime(2026, 12, 15, 14, 30, 0)));
        foreach (var it in ((List<Fatura>)r.Grid.DataSource!)) r.Grid.SetSelected(it, true);
        var d = r.Data();
        Assert.Contains("14:30 tarihindeki durum", d.Past);
        Assert.Equal("3 kayıt", d.Subtitle); // bugünün tarihi geçmişteki tablonun üstüne yazılmaz
    }

    sealed class Past : IOndaGridPast
    {
        public Past(DateTime t) { Time = t; }
        public DateTime Time { get; }
        public List<object> Rows(List<object> live) => live;
        public bool TryGetValue(object item, OndaGridColumn col, out object? value) { value = null; return false; }
        public bool IsRemoved(object item) => false;
        public float Glow(object item, OndaGridColumn col) => 0;
        public bool IsFocus(object item, OndaGridColumn col) => false;
        public string? Tip(object item, OndaGridColumn col) => null;
        public void Exit() { }
    }

    // ---- Karışık seçim ----

    [Fact]
    public void Karisik_secimde_sorar_hayir_denince_kopyalamaz()
    {
        using var r = new Rig();
        r.Card.WarnWhenMixed("Musteri");
        r.Answer = false;
        r.OnShow = f => f.Share(false);
        r.Card.Show();
        Assert.Contains("2 farklı Müşteri", Assert.Single(r.Asked));
        Assert.Empty(r.Copied);
        r.Answer = true;
        r.Card.Show();
        Assert.Single(r.Copied);
    }

    [Fact]
    public void Tek_musteri_seciliyse_sormaz_kolonda_olmayan_ozellik_de_denetlenir()
    {
        using var r = new Rig(3, 2);
        r.Card.WarnWhenMixed("Musteri", "Bolge");
        Assert.Null(r.Card.MixedWarning(r.Grid, r.Grid.SelectedItems));
        ((Fatura)r.Grid.SelectedItems[0]).Bolge = "Ege";
        Assert.Contains("Bolge", r.Card.MixedWarning(r.Grid, r.Grid.SelectedItems));
    }

    [Fact]
    public void Yanlis_yazilan_alan_sessizce_gecilmez()
    {
        using var r = new Rig();
        r.Card.WarnWhenMixed("Musteriii");
        Assert.Throws<InvalidOperationException>(() => r.Card.Show());
    }

    // ---- Önizleme ----

    [Fact]
    public void Kolon_cikarilir_geri_konur_son_kolon_kalir()
    {
        using var r = new Rig();
        r.Card.NeverShow("Maliyet");
        r.OnShow = f =>
        {
            Assert.Equal(5, f.InImage.Count);
            Press(f.Chips, Keys.Right);
            Press(f.Chips, Keys.Space);
            Assert.DoesNotContain(f.InImage, c => c.Field == "Musteri");
            Assert.Equal("Müşteri resimden çıkarıldı", f.LastAnnounced);
            Press(f.Chips, Keys.Space);
            Assert.Contains(f.InImage, c => c.Field == "Musteri");
            Press(f.Chips, Keys.End);
            Press(f.Chips, Keys.Space); // Maliyet kilitli
            Assert.DoesNotContain(f.InImage, c => c.Field == "Maliyet");
            Assert.Equal("Maliyet paylaşıma kapalı", f.LastAnnounced);
            for (int i = 0; i < 5; i++) { Press(f.Chips, Keys.Home); for (int k = 0; k < i; k++) Press(f.Chips, Keys.Right); Press(f.Chips, Keys.Space); }
            Assert.Single(f.InImage);
        };
        r.Card.Show();
        Assert.Equal(1, r.Shown);
    }

    [Fact]
    public void Resimde_kolon_basligina_tiklayinca_cikar()
    {
        using var r = new Rig();
        r.OnShow = f =>
        {
            f.PerformLayout();
            var size = f.View.Size;
            Point? hit = null;
            for (int y = 0; y < size.Height && hit == null; y += 4)
                for (int x = 0; x < size.Width; x += 8)
                    if (f.View.HitAt(new Point(x, y)) >= 0) { hit = new Point(x, y); break; }
            Assert.NotNull(hit);
            int before = f.InImage.Count;
            typeof(PostcardView).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(f.View, new object[] { new MouseEventArgs(MouseButtons.Left, 1, hit!.Value.X, hit.Value.Y, 0) });
            Assert.Equal(before - 1, f.InImage.Count);
        };
        r.Card.Show();
        Assert.Equal(1, r.Shown);
    }

    [Fact]
    public void Baslik_yerinde_degisir_ve_olaya_gider()
    {
        using var r = new Rig();
        r.Card.Title = () => "  Eski  ";
        string? seen = null;
        r.Card.Copying += (_, e) => { seen = e.Title; Assert.False(e.ToFile); Assert.Equal(3, e.Items.Count); };
        r.OnShow = f =>
        {
            Assert.Equal("Eski", f.Title);
            f.View.BeginTitleEdit();
            f.View.Editor!.Text = "Yeni";
            f.View.EndTitleEdit(false); // Esc
            Assert.Equal("Eski", f.Title);
            f.View.BeginTitleEdit();
            f.View.Editor!.Text = " Açık faturalar ";
            f.Share(false); // düzenleme sürerken kopyalama yeni başlığı alır
        };
        r.Card.Show();
        Assert.Equal("Açık faturalar", seen);
        Assert.Single(r.Copied);
    }

    [Fact]
    public void Baslik_klavyeyle_F2_Enter_Esc()
    {
        using var r = new Rig();
        r.OnShow = f =>
        {
            bool Cmd(Keys k)
            {
                var m = new Message();
                return (bool)typeof(PostcardForm).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(f, new object[] { m, k })!;
            }
            Assert.True(Cmd(Keys.F2));
            f.View.Editor!.Text = "Ekim";
            Assert.True(Cmd(Keys.Enter)); // başlığı bitirir, resmi kopyalamaz
            Assert.Equal("Ekim", f.Title);
            Cmd(Keys.F2);
            f.View.Editor!.Text = "Kasım";
            Assert.True(Cmd(Keys.Escape)); // yalnız düzenlemeyi bırakır, pencere açık kalır
            Assert.Equal("Ekim", f.Title);
            Assert.False(f.View.EditingTitle);
            Assert.False(f.IsDisposed);
        };
        r.Card.Show();
        Assert.Empty(r.Copied);
    }

    // ---- Paylaşma ----

    [Fact]
    public void Copying_iptal_edince_resim_cikmaz()
    {
        using var r = new Rig();
        r.Card.Copying += (_, e) => e.Cancel = true;
        r.OnShow = f => f.Share(false);
        r.Card.Show();
        Assert.Empty(r.Copied);
        Assert.Equal(new[] { OndaStrings.Current.PostcardDenied }, r.Notes);
    }

    [Fact]
    public void Pano_mesgulse_soyler()
    {
        using var r = new Rig { ClipboardOk = false };
        r.OnShow = f => f.Share(false);
        r.Card.Show();
        Assert.Equal(new[] { OndaStrings.Current.PostcardCopyFailed }, r.Notes);
    }

    [Fact]
    public void Png_kaydeder_vazgecince_yazmaz_hatayi_soyler()
    {
        string dir = Path.Combine(Path.GetTempPath(), "onda-postcard-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            using var r = new Rig();
            r.OnShow = f => f.Share(true);
            r.Card.Show();
            Assert.Empty(Directory.GetFiles(dir));
            Assert.Empty(r.Notes);

            r.Path = Path.Combine(dir, "a.png");
            r.Card.Show();
            using (var img = Image.FromFile(r.Path)) Assert.Equal(System.Drawing.Imaging.ImageFormat.Png, img.RawFormat);
            Assert.Equal("a.png kaydedildi", Assert.Single(r.Notes));

            r.Path = Path.Combine(dir, "yok", "b.png");
            r.Card.Show();
            Assert.Equal(OndaStrings.Current.SaveFailed, r.Notes.Last());
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("Xalan Gıda / Kasım: açık", "Xalan Gıda Kasım açık.png")]
    [InlineData("", "Kayıtlar.png")]
    [InlineData(" ... ", "Kayıtlar.png")]
    public void Dosya_adi(string title, string expected)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        Assert.Equal(expected, OndaPostcard.FileName(title));
    }

    [Fact]
    public void Olculen_yazi_her_kolonda_sigar()
    {
        // toplam yazısı ve sayılar kesilmesin: tablo genişliği ölçüden küçük olamaz
        using var r = new Rig();
        r.Card.NeverShow("Maliyet");
        var card = new PostcardCard(r.Data());
        Assert.True(card.Size.Width >= 380 && card.Size.Width <= PostcardCard.MaxWidth);
        Assert.True(card.Size.Height > 0);
        Assert.Equal(card.PixelSize(2f), r.Card.Render()!.Size);
    }
}
