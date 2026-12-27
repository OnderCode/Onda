using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Windows.Input;
using Xunit;

namespace Onda.Tests;

/// <summary>INotifyPropertyChanged destekli satır; abone sayısını sayar.</summary>
public sealed class Hisse : INotifyPropertyChanged
{
    string _kod = "";
    decimal _fiyat;
    public int Subs;
    PropertyChangedEventHandler? _h;

    public string Kod { get => _kod; set { _kod = value; Raise(nameof(Kod)); } }
    public decimal Fiyat { get => _fiyat; set { _fiyat = value; Raise(nameof(Fiyat)); } }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { Subs++; _h += value; }
        remove { Subs--; _h -= value; }
    }

    void Raise(string n) => _h?.Invoke(this, new PropertyChangedEventArgs(n));
}

/// <summary>Soyut taban + türetilmiş sınıf: derlenmiş okuyucunun türetilmiş örneklerde de çalıştığını sınamak için.</summary>
public class TabanKayit { public string Ad { get; set; } = ""; public virtual int Puan => 1; }
public sealed class TuremisKayit : TabanKayit { public override int Puan => 7; }

/// <summary>Kendi ListChanged abone sayısını tutan BindingList.</summary>
sealed class CountingList<T> : BindingList<T>, IBindingList
{
    public int Subs;
    public new event ListChangedEventHandler? ListChanged
    {
        add { Subs++; base.ListChanged += value; }
        remove { Subs--; base.ListChanged -= value; }
    }
}

sealed class TestCommand : ICommand
{
    bool _can = true;
    public int Executed;
    public object? LastParam;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _can;
    public void Execute(object? parameter) { Executed++; LastParam = parameter; }
    public void Set(bool can) { _can = can; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    public int Subs => CanExecuteChanged?.GetInvocationList().Length ?? 0;
}

sealed class TestButton : OndaButton { public void Press() => OnClick(EventArgs.Empty); }

/// <summary>Grid canlı bağlama, derlenmiş okuyucu ve görünür kolon önbelleği.</summary>
public class BindingTests
{
    public BindingTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static OndaGrid MakeGrid(object source)
    {
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Kod", "Kod"));
        g.Columns.Add(new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Money));
        g.DataSource = source;
        return g;
    }

    static BindingList<Hisse> Hisseler() => new()
    {
        new Hisse { Kod = "AAA", Fiyat = 10 },
        new Hisse { Kod = "BBB", Fiyat = 30 },
        new Hisse { Kod = "CCC", Fiyat = 20 },
    };

    // Eylemi ayrı bir iş parçacığında çalıştırır; 5 sn içinde bitmezse (kilitlenme) test düşer.
    static void OtherThread(Action a)
    {
        Exception? error = null;
        var th = new Thread(() => { try { a(); } catch (Exception ex) { error = ex; } });
        th.Start();
        Assert.True(th.Join(5000), "iş parçacığı kilitlendi");
        Assert.Null(error);
    }

    // ---- IBindingList / BindingList ----

    [Fact]
    public void BindingList_ekle_sil_gridi_yeniler()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        Assert.Equal(3, g.RowCount);
        list.Add(new Hisse { Kod = "DDD", Fiyat = 5 });
        Assert.Equal(4, g.RowCount);
        list.RemoveAt(0);
        Assert.Equal(3, g.RowCount);
        list.Clear();
        Assert.Equal(0, g.RowCount);
        Assert.Equal(0, g.TotalCount);
    }

    [Fact]
    public void BindingList_ItemChanged_yalniz_cizim_ya_da_gorunum()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        g.FlushLive();
        // sıralama/filtre yok: kod değişimi yalnız yeniden çizim
        list[0].Kod = "ZZZ";
        Assert.Equal(1, g.LivePending);
        Assert.Equal("ZZZ", g.GetText(g.Columns[0], list[0]));
        g.FlushLive();
        Assert.Equal(0, g.LivePending);

        // Fiyata göre sıralı: fiyat değişince görünüm yeniden sıralanır
        g.Sort(g.Columns[1]);
        Assert.Same(list[0], g.VisibleRows[0]);
        list[0].Fiyat = 99;
        Assert.Equal(2, g.LivePending);
        g.FlushLive();
        Assert.Same(list[0], g.VisibleRows[2]);
    }

    [Fact]
    public void Ekleme_secimi_siralamayi_filtreyi_aramayi_korur()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        g.Sort(g.Columns[1], descending: true); // BBB 30, CCC 20, AAA 10
        g.SelectedItem = list[2];               // CCC
        g.Columns[0].FilterText = "";
        g.SearchText = "";
        list.Add(new Hisse { Kod = "DDD", Fiyat = 25 });
        list.Insert(0, new Hisse { Kod = "EEE", Fiyat = 1 });
        g.FlushLive();
        Assert.Same(list[3], g.SelectedItem); // CCC hâlâ seçili (şimdi 4. sırada kayıt)
        Assert.Equal("BBB", g.GetText(g.Columns[0], g.VisibleRows[0]));
        Assert.Equal("DDD", g.GetText(g.Columns[0], g.VisibleRows[1]));

        g.SearchText = "ccc";
        Assert.Equal(1, g.RowCount);
        list.Add(new Hisse { Kod = "CCC2", Fiyat = 2 });
        Assert.Equal(2, g.RowCount);            // arama korunur, yeni uyan kayıt görünür
        list.Add(new Hisse { Kod = "FFF", Fiyat = 3 });
        Assert.Equal(2, g.RowCount);            // uymayan kayıt görünmez
        Assert.Equal(7, g.TotalCount);
    }

    [Fact]
    public void Secilen_kayit_silinirse_secim_kalkar_digerleri_korunur()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        g.MultiSelect = true;
        g.SelectedItem = list[1];
        list.RemoveAt(1);
        Assert.Null(g.SelectedItem);
        Assert.Equal(2, g.RowCount);
    }

    // ---- ObservableCollection ----

    [Fact]
    public void ObservableCollection_degisiklikleri_izlenir()
    {
        var items = new ObservableCollection<Hisse>(Liste("AAA", "BBB", "CCC"));
        var g = MakeGrid(items);
        Assert.True(g.LiveListBound);
        items.Add(new Hisse { Kod = "DDD" });
        Assert.Equal(4, g.RowCount);
        items.Move(0, 3);
        Assert.Equal("BBB", g.GetText(g.Columns[0], g.VisibleRows[0]));
        items.RemoveAt(0);
        items[0] = new Hisse { Kod = "XXX" };
        Assert.Equal("XXX", g.GetText(g.Columns[0], g.VisibleRows[0]));
        items.Clear();
        Assert.Equal(0, g.RowCount);
    }

    [Fact]
    public void Ogeler_INotifyPropertyChanged_ise_tekil_degisim_algilanir()
    {
        var items = new ObservableCollection<Hisse>(Liste("AAA", "BBB", "CCC"));
        var g = MakeGrid(items);
        Assert.Equal(3, g.LiveItemSubscriptions);
        items[1].Fiyat = 77;
        Assert.NotEqual(0, g.LivePending);
        Assert.Equal("77,00 ₺", g.GetText(g.Columns[1], items[1]));
        g.FlushLive();
        // yeni eklenen öğeye de abone olunur, çıkan öğeden abonelik kalkar
        var removed = items[0];
        items.RemoveAt(0);
        var added = new Hisse { Kod = "NEW" };
        items.Add(added);
        g.FlushLive();
        Assert.Equal(0, removed.Subs);
        Assert.Equal(1, added.Subs);
        Assert.Equal(3, g.LiveItemSubscriptions);
    }

    [Fact]
    public void Duz_liste_INPC_ogeleri_yine_dinlenir_RefreshData_ile_abonelik_eslenir()
    {
        var a = new Hisse { Kod = "A" };
        var b = new Hisse { Kod = "B" };
        var list = new List<Hisse> { a, b };
        var g = MakeGrid(list);
        Assert.Equal(1, a.Subs);
        g.Sort(g.Columns[0], descending: true);
        a.Kod = "Z";
        g.FlushLive();
        Assert.Same(a, g.VisibleRows[0]);
        list.Remove(b);
        g.RefreshData();
        Assert.Equal(0, b.Subs);
    }

    [Fact]
    public void LiveUpdates_kapaliyken_degisiklik_izlenmez_acilinca_eslenir()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        g.LiveUpdates = false;
        Assert.False(g.LiveListBound);
        list.Add(new Hisse { Kod = "DDD" });
        Assert.Equal(3, g.RowCount);
        g.LiveUpdates = true;
        Assert.Equal(4, g.RowCount);
        Assert.True(g.LiveListBound);
    }

    // ---- DataTable / DataView ----

    [Fact]
    public void DataTable_satir_ekleme_silme_ve_derlenmis_okuyucu_DataRowView_de_dogru()
    {
        var t = new DataTable();
        t.Columns.Add("Kod", typeof(string));
        t.Columns.Add("Fiyat", typeof(decimal));
        t.Rows.Add("AAA", 10m);
        t.Rows.Add("BBB", 30m);
        t.AcceptChanges();
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Kod", "Kod"));
        g.Columns.Add(new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Number));
        g.DataSource = t;
        Assert.Equal(2, g.RowCount);
        Assert.Equal("BBB", g.GetValue(g.Columns[0], g.VisibleRows[1]));
        Assert.Equal(30m, g.GetValue(g.Columns[1], g.VisibleRows[1]));

        g.SelectedIndex = 1;
        var sel = g.SelectedItem;
        t.Rows.Add("CCC", 5m);
        Assert.Equal(3, g.RowCount);
        Assert.Same(sel, g.SelectedItem);                // DataRowView aynı kalır, seçim korunur
        t.Rows[0]["Fiyat"] = 99m;                        // satır değişimi (ItemChanged)
        Assert.Equal(99m, g.GetValue(g.Columns[1], g.VisibleRows[0]));
        t.Rows[1].Delete();
        Assert.Equal(2, g.RowCount);
    }

    [Fact]
    public void DataView_uzerinde_hucre_duzenleme_sorun_cikarmaz()
    {
        var t = new DataTable();
        t.Columns.Add("Kod", typeof(string));
        t.Columns.Add("Fiyat", typeof(decimal));
        t.Rows.Add("AAA", 10m);
        t.Rows.Add("BBB", 30m);
        t.AcceptChanges();
        var view = new DataView(t) { Sort = "Fiyat DESC" };
        var g = new OndaGrid { AllowEdit = true };
        g.Columns.Add(new OndaGridColumn("Kod", "Kod"));
        g.Columns.Add(new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Number));
        g.DataSource = view;
        var item = g.VisibleRows[1];                       // AAA
        Assert.True(g.TestSetCell(item, g.Columns[1], 50m));
        Assert.Equal(50m, t.Rows[0]["Fiyat"]);
        g.FlushLive();
        Assert.Equal(2, g.RowCount);
        Assert.Equal(DataRowState.Modified, t.Rows[0].RowState);
        Assert.False(((DataRowView)item).IsEdit);          // satır düzenleme durumunda kalmaz
    }

    [Fact]
    public void BindingSource_degisikliklerini_yansitir()
    {
        var list = Hisseler();
        var bs = new BindingSource { DataSource = list };
        var g = MakeGrid(bs);
        Assert.True(g.LiveListBound);
        list.Add(new Hisse { Kod = "DDD" });
        Assert.Equal(4, g.RowCount);
        bs.RemoveAt(0);
        Assert.Equal(3, g.RowCount);
    }

    // ---- Abonelik / iş parçacığı ----

    [Fact]
    public void Dispose_ve_kaynak_degisince_abonelik_kalkar()
    {
        var list = new CountingList<Hisse> { new Hisse { Kod = "A" } };
        var g = MakeGrid(list);
        Assert.Equal(1, list.Subs);
        g.DataSource = new List<Hisse>();
        Assert.Equal(0, list.Subs);
        g.DataSource = list;
        Assert.Equal(1, list.Subs);
        g.Dispose();
        Assert.Equal(0, list.Subs);

        var obs = new ObservableCollection<Hisse> { new Hisse { Kod = "A" } };
        var h = obs[0];
        var g2 = MakeGrid(obs);
        Assert.Equal(1, h.Subs);
        g2.Dispose();
        Assert.Equal(0, h.Subs);
    }

    [Fact]
    public void Baska_is_parcaciginden_olay_kilitlenmez_pencere_yokken()
    {
        var list = Hisseler();
        var g = MakeGrid(list);
        OtherThread(() => { for (int i = 0; i < 50; i++) list.Add(new Hisse { Kod = "T" + i }); list[0].Fiyat = 1; });
        Assert.Equal(53, g.RowCount);
    }

    [Fact]
    public void Baska_is_parcaciginden_olay_kilitlenmez_pencere_varken()
    {
        var items = new ObservableCollection<Hisse>(Liste("AAA", "BBB", "CCC"));
        var g = MakeGrid(items);
        _ = g.Handle;
        OtherThread(() => { for (int i = 0; i < 50; i++) items.Add(new Hisse { Kod = "T" + i }); items[0].Fiyat = 1; });
        Assert.NotEqual(0, g.LivePending);   // arayüz iş parçacığı bekleyen değişiklikleri birleştirir
        g.FlushLive();
        Assert.Equal(53, g.RowCount);
        g.Dispose();
    }

    [Fact]
    public void Zamanlayici_bekleyen_degisikligi_kendiliginden_uygular()
    {
        var items = new ObservableCollection<Hisse>(Liste("A", "B"));
        var g = MakeGrid(items);
        _ = g.Handle;
        items.Add(new Hisse { Kod = "C" });
        Assert.Equal(2, g.RowCount);           // pencere varken uygulama zamanlayıcıya kalır
        UiPump.PumpUntil(() => g.RowCount == 3);
        Assert.Equal(3, g.RowCount);
        Assert.Equal(0, g.LivePending);
        g.Dispose();
    }

    [Fact]
    public void Cok_olay_tek_bayrakta_birlesir()
    {
        var items = new ObservableCollection<Hisse>(Liste("AAA", "BBB", "CCC"));
        var g = MakeGrid(items);
        _ = g.Handle;
        int views = 0;
        g.ViewChanged += (_, _) => views++;
        for (int i = 0; i < 200; i++) items.Add(new Hisse { Kod = "K" + i });
        Assert.Equal(0, views);              // zamanlayıcı dönmeden hiçbiri uygulanmadı
        g.FlushLive();
        Assert.Equal(1, views);
        Assert.Equal(203, g.RowCount);
        g.Dispose();
    }

    // ---- VisCols önbelleği ----

    [Fact]
    public void Gorunur_kolon_onbellegi_Visible_ve_koleksiyon_degisince_yenilenir()
    {
        var g = MakeGrid(new List<Hisse>());
        var a = g.VisibleColumnsCached;
        Assert.Same(a, g.VisibleColumnsCached);            // değişmedi: aynı örnek
        Assert.Equal(2, a.Count);
        g.Columns[0].Visible = false;
        var b = g.VisibleColumnsCached;
        Assert.Single(b);
        Assert.Equal(2, a.Count);                           // eski liste bozulmaz
        g.Columns[0].Visible = true;
        Assert.Equal(2, g.VisibleColumnsCached.Count);
        g.Columns.Add(new OndaGridColumn("Kod", "Kod2"));
        Assert.Equal(3, g.VisibleColumnsCached.Count);
        g.Columns.RemoveAt(0);
        Assert.Equal("Fiyat", g.VisibleColumnsCached[0].Field);
        g.Columns.Reverse();
        Assert.Equal("Kod", g.VisibleColumnsCached[0].Field);
    }

    // ---- Derlenmiş okuyucu ----

    [Fact]
    public void Derlenmis_okuyucu_sinif_ve_turetilmis_orneklerde_dogru()
    {
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Ad", "Ad"));
        g.Columns.Add(new OndaGridColumn("Puan", "Puan", 80, OndaColumnKind.Number));
        g.DataSource = new List<TabanKayit> { new TabanKayit { Ad = "t", }, new TuremisKayit { Ad = "d" } };
        Assert.Equal("t", g.GetValue(g.Columns[0], g.AllRows[0]));
        Assert.Equal(1, g.GetValue(g.Columns[1], g.AllRows[0]));
        Assert.Equal(7, g.GetValue(g.Columns[1], g.AllRows[1]));   // sanal özellik türetilmişi okur
        Assert.Equal("d", g.GetValue(g.Columns[0], g.AllRows[1]));
    }

    [Fact]
    public void Derlenmis_okuyucu_deger_degisince_guncel_degeri_okur()
    {
        var h = new Hisse { Kod = "A", Fiyat = 1 };
        var g = MakeGrid(new List<Hisse> { h });
        Assert.Equal(1m, g.GetValue(g.Columns[1], h));
        h.Fiyat = 2;
        Assert.Equal(2m, g.GetValue(g.Columns[1], h));
    }

    // ---- ICommand ----

    [Fact]
    public void Button_komutu_CanExecute_Enabled_ve_Execute()
    {
        var cmd = new TestCommand();
        var b = new TestButton { Command = cmd, CommandParameter = "p" };
        Assert.True(b.Enabled);
        b.Press();
        Assert.Equal(1, cmd.Executed);
        Assert.Equal("p", cmd.LastParam);
        cmd.Set(false);
        Assert.False(b.Enabled);
        b.Press();
        Assert.Equal(1, cmd.Executed);           // CanExecute false: çalışmaz
        cmd.Set(true);
        Assert.True(b.Enabled);
        int clicks = 0;
        b.Click += (_, _) => clicks++;
        b.Press();
        Assert.Equal(1, clicks);                  // Click davranışı bozulmaz
        Assert.Equal(2, cmd.Executed);
        b.Dispose();
        Assert.Equal(0, cmd.Subs);
    }

    [Fact]
    public void Button_komut_degisince_eskisinden_ayrilir()
    {
        var c1 = new TestCommand();
        var c2 = new TestCommand();
        var b = new TestButton { Command = c1 };
        b.Command = c2;
        Assert.Equal(0, c1.Subs);
        Assert.Equal(1, c2.Subs);
        c2.Set(false);
        Assert.False(b.Enabled);
        b.Command = null;
        Assert.Equal(0, c2.Subs);
    }

    [Fact]
    public void SplitButton_komut_ana_dugmeyle_calisir()
    {
        var cmd = new TestCommand();
        var b = new OndaSplitButton { Command = cmd };
        b.OnClickForTest();
        Assert.Equal(1, cmd.Executed);
        cmd.Set(false);
        Assert.False(b.Enabled);
    }

    [Fact]
    public void Toolbar_dugmesi_komutu_Enabled_ve_tiklama()
    {
        var cmd = new TestCommand();
        var tb = new OndaToolbar();
        var btn = tb.AddButton("Kaydet");
        btn.Command = cmd;
        btn.CommandParameter = 5;
        tb.PerformClick(btn);
        Assert.Equal(1, cmd.Executed);
        Assert.Equal(5, cmd.LastParam);
        cmd.Set(false);
        Assert.False(btn.Enabled);
        tb.PerformClick(btn);
        Assert.Equal(1, cmd.Executed);
        cmd.Set(true);
        Assert.True(btn.Enabled);
        btn.Command = null;
        Assert.Equal(0, cmd.Subs);
    }

    [Fact]
    public void Komut_CanExecuteChanged_baska_is_parcaciginden_gelirse_patlamaz()
    {
        var cmd = new TestCommand();
        var b = new TestButton { Command = cmd };
        OtherThread(() => cmd.Set(false));
        Assert.False(b.Enabled);                  // pencere yok: doğrudan uygulanır
    }

    // ---- WinForms DataBindings ----

    public sealed class Model : INotifyPropertyChanged
    {
        string _ad = ""; decimal _tutar; DateTime? _tarih; bool _aktif, _acik; TimeSpan? _saat; int _sehirId; object? _secili;
        public event PropertyChangedEventHandler? PropertyChanged;
        void Set<T>(ref T f, T v, string n) { f = v; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n)); }
        public string Ad { get => _ad; set => Set(ref _ad, value, nameof(Ad)); }
        public decimal Tutar { get => _tutar; set => Set(ref _tutar, value, nameof(Tutar)); }
        public DateTime? Tarih { get => _tarih; set => Set(ref _tarih, value, nameof(Tarih)); }
        public bool Aktif { get => _aktif; set => Set(ref _aktif, value, nameof(Aktif)); }
        public bool Acik { get => _acik; set => Set(ref _acik, value, nameof(Acik)); }
        public TimeSpan? Saat { get => _saat; set => Set(ref _saat, value, nameof(Saat)); }
        public int SehirId { get => _sehirId; set => Set(ref _sehirId, value, nameof(SehirId)); }
        public object? Secili { get => _secili; set => Set(ref _secili, value, nameof(Secili)); }
    }

    // Gösterilmemiş formun denetimlerini (Visible false olsa da) oluşturur: Created olunca bağlamalar etkinleşir.
    static void CreateAll(Control c)
    {
        var m = typeof(Control).GetMethod("CreateControl", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(bool) }, null)!;
        m.Invoke(c, new object[] { true });
    }

    public sealed class Sehir { public int Id { get; set; } public string Ad { get; set; } = ""; public override string ToString() => Ad; }

    [Fact]
    public void DataBindings_cift_yonlu_calisir()
    {
        var sehirler = new List<Sehir> { new() { Id = 1, Ad = "Ankara" }, new() { Id = 2, Ad = "İzmir" } };
        var m = new Model { Ad = "Ali", Tutar = 12.5m, Tarih = new DateTime(2026, 5, 4), Aktif = true, Saat = TimeSpan.FromHours(9), SehirId = 2 };

        using var form = new Form { ShowInTaskbar = false };
        var tb = new OndaTextBox();
        var num = new OndaNumericUpDown { DecimalPlaces = 2, Maximum = 100000 };
        var dp = new OndaDatePicker();
        var chk = new OndaCheckBox();
        var sw = new OndaSwitch();
        var tp = new OndaTimePicker();
        var lk = new OndaLookup { DisplayMember = "Ad", ValueMember = "Id", DataSource = sehirler };
        var cb = new OndaComboBox();
        cb.Items.AddRange(sehirler);
        form.Controls.AddRange(new Control[] { tb, num, dp, chk, sw, tp, lk, cb });
        tb.DataBindings.Add("Text", m, "Ad", true, DataSourceUpdateMode.OnPropertyChanged);
        num.DataBindings.Add("Value", m, "Tutar", true, DataSourceUpdateMode.OnPropertyChanged);
        dp.DataBindings.Add("Value", m, "Tarih", true, DataSourceUpdateMode.OnPropertyChanged);
        chk.DataBindings.Add("Checked", m, "Aktif", true, DataSourceUpdateMode.OnPropertyChanged);
        sw.DataBindings.Add("Checked", m, "Acik", true, DataSourceUpdateMode.OnPropertyChanged);
        tp.DataBindings.Add("Value", m, "Saat", true, DataSourceUpdateMode.OnPropertyChanged);
        lk.DataBindings.Add("SelectedValue", m, "SehirId", true, DataSourceUpdateMode.OnPropertyChanged);
        cb.DataBindings.Add("SelectedItem", m, "Secili", true, DataSourceUpdateMode.OnPropertyChanged);
        _ = form.Handle;
        CreateAll(form);

        // kaynak -> kontrol
        Assert.Equal("Ali", tb.Text);
        Assert.Equal(12.5m, num.Value);
        Assert.Equal(new DateTime(2026, 5, 4), dp.Value);
        Assert.True(chk.Checked);
        Assert.False(sw.Checked);
        Assert.Equal(TimeSpan.FromHours(9), tp.Value);
        Assert.Equal(2, ((Sehir)lk.SelectedItem!).Id);
        m.Ad = "Veli"; m.Tutar = 7m; m.Acik = true; m.SehirId = 1;
        Assert.Equal("Veli", tb.Text);
        Assert.Equal(7m, num.Value);
        Assert.True(sw.Checked);
        Assert.Equal("Ankara", lk.Text);

        // kontrol -> kaynak
        tb.Text = "Ayşe";
        Assert.Equal("Ayşe", m.Ad);
        num.Value = 33.25m;
        Assert.Equal(33.25m, m.Tutar);
        dp.Value = new DateTime(2027, 1, 2);
        Assert.Equal(new DateTime(2027, 1, 2), m.Tarih);
        chk.Checked = false;
        Assert.False(m.Aktif);
        sw.Checked = false;
        Assert.False(m.Acik);
        tp.Value = TimeSpan.FromMinutes(615);
        Assert.Equal(TimeSpan.FromMinutes(615), m.Saat);
        lk.SelectedItem = sehirler[1];
        Assert.Equal(2, m.SehirId);
        cb.SelectedItem = sehirler[0];
        Assert.Same(sehirler[0], m.Secili);
    }

    // ---- Zaman uyumsuz ----

    static async Task<IEnumerable> Fail(CancellationToken ct) { await Task.Yield(); throw new InvalidOperationException("bağlantı yok"); }

    static List<Hisse> Liste(params string[] kodlar) => kodlar.Select(k => new Hisse { Kod = k }).ToList();

    [Fact]
    public void LoadAsync_veriyi_koyar_ve_IsLoading_kapanir()
    {
        UiPump.Run(async () =>
        {
            var g = MakeGrid(new List<Hisse>());
            var t = g.LoadAsync(async ct => { await Task.Delay(30, ct); return (IEnumerable)Liste("A", "B"); });
            Assert.True(g.IsLoading);
            await t;
            Assert.False(g.IsLoading);
            Assert.Equal(2, g.RowCount);
            // genel kolay yol
            await g.LoadAsync(async ct => { await Task.Yield(); return (IEnumerable<Hisse>)Liste("X"); });
            Assert.Equal(1, g.RowCount);
        });
    }

    [Fact]
    public void LoadAsync_yeni_cagri_oncekini_iptal_eder()
    {
        UiPump.Run(async () =>
        {
            var g = MakeGrid(new List<Hisse>());
            bool firstCanceled = false;
            var first = g.LoadAsync(async ct =>
            {
                try { await Task.Delay(5000, ct); } catch (OperationCanceledException) { firstCanceled = true; throw; }
                return (IEnumerable)Liste("ESKI");
            });
            var gate = new TaskCompletionSource<bool>();
            var second = g.LoadAsync(async ct => { await gate.Task; return (IEnumerable)Liste("YENI1", "YENI2"); });
            await first;                              // iptal edilen çağrı sessizce biter
            Assert.True(firstCanceled);
            Assert.True(g.IsLoading);                 // yenisi hâlâ sürüyor
            gate.SetResult(true);
            await second;
            Assert.False(g.IsLoading);
            Assert.Equal(2, g.RowCount);
            Assert.Equal("YENI1", g.GetText(g.Columns[0], g.VisibleRows[0]));
        });
    }

    [Fact]
    public void LoadAsync_dis_iptal_istisna_firlatir_ve_IsLoading_kapanir()
    {
        UiPump.Run(async () =>
        {
            var g = MakeGrid(new List<Hisse>());
            using var cts = new CancellationTokenSource();
            var t = g.LoadAsync(async ct => { await Task.Delay(5000, ct); return (IEnumerable)Liste("A"); }, cts.Token);
            Assert.True(g.IsLoading);
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => t);
            Assert.False(g.IsLoading);
            Assert.Equal(0, g.RowCount);
        });
    }

    [Fact]
    public void LoadAsync_hata_olursa_IsLoading_kapanir_istisna_cagirana_gider()
    {
        UiPump.Run(async () =>
        {
            var g = MakeGrid(new List<Hisse>());
            var t = g.LoadAsync(Fail);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => t);
            Assert.Equal("bağlantı yok", ex.Message);
            Assert.False(g.IsLoading);
        });
    }

    // ---- Lookup uzaktan arama ----

    [Fact]
    public void SearchProvider_debounce_son_cagri_kazanir_oncekiler_iptal()
    {
        UiPump.Run(async () =>
        {
            var calls = new List<string>();
            var lk = new OndaLookup { DisplayMember = "Kod", SearchDelay = 60 };
            lk.SearchProvider = async (text, ct) =>
            {
                calls.Add(text);
                await Task.Yield();
                return Liste(text + "1", text + "2");
            };
            lk.QueueSearch("a");
            lk.QueueSearch("ab");
            lk.QueueSearch("abc");
            Assert.Equal(OndaStrings.Current.Searching, lk.ListEmptyText);   // sonuç gelene dek "Aranıyor…"
            Assert.Empty(lk.RemoteItems);
            await UiPump.Until(() => lk.RemoteItems.Count == 2);
            Assert.Equal(new[] { "abc" }, calls);
            Assert.Equal(2, lk.RemoteItems.Count);
            Assert.Equal("", lk.ListEmptyText);
        });
    }

    [Fact]
    public void SearchProvider_suren_arama_yenisi_gelince_iptal_edilir_ve_eski_sonuc_yazilmaz()
    {
        UiPump.Run(async () =>
        {
            bool firstCanceled = false;
            var lk = new OndaLookup { DisplayMember = "Kod", SearchDelay = 0 };
            lk.SearchProvider = async (text, ct) =>
            {
                if (text == "yavas")
                {
                    try { await Task.Delay(5000, ct); } catch (OperationCanceledException) { firstCanceled = true; throw; }
                }
                return Liste(text);
            };
            lk.QueueSearch("yavas");
            await Task.Delay(50);
            lk.QueueSearch("hizli");
            await UiPump.Until(() => firstCanceled && lk.RemoteItems.Count == 1);
            Assert.Single(lk.RemoteItems);
            Assert.Equal("hizli", ((Hisse)lk.RemoteItems[0]).Kod);
        });
    }

    [Fact]
    public void SearchProvider_en_az_karakter_ve_hata_listeyi_bosaltir()
    {
        UiPump.Run(async () =>
        {
            int calls = 0;
            var lk = new OndaLookup { DisplayMember = "Kod", SearchDelay = 0, MinSearchLength = 3 };
            lk.SearchProvider = (text, ct) => { calls++; if (text == "hata") throw new InvalidOperationException(); return Task.FromResult<IEnumerable>(Liste(text)); };
            lk.QueueSearch("ab");
            await Task.Delay(80);
            Assert.Equal(0, calls);
            lk.QueueSearch("abc");
            await UiPump.Until(() => lk.RemoteItems.Count == 1);
            Assert.Equal(1, calls);
            Assert.Single(lk.RemoteItems);
            lk.QueueSearch("hata");
            await UiPump.Until(() => lk.ListEmptyText.Length == 0); // "Aranıyor…" kalkana dek
            Assert.Empty(lk.RemoteItems);
            Assert.Equal("", lk.ListEmptyText);
        });
    }

    [Fact]
    public void SearchProvider_yokken_yerel_suzme_aynen_calisir()
    {
        var lk = new OndaLookup { DisplayMember = "Kod", DataSource = Liste("Ankara", "İzmir") };
        Assert.Null(lk.SearchProvider);
        lk.QueueSearch("x");                       // sağlayıcı yok: etkisiz
        Assert.Empty(lk.RemoteItems);
        Assert.Equal("İzmir", lk.DisplayOf(lk.DataSource is IList l ? l[1] : null));
    }

    [Fact]
    public void ComboBox_da_SearchProvider_alir()
    {
        UiPump.Run(async () =>
        {
            var cb = new OndaComboBox { SearchDelay = 0 };
            cb.SearchProvider = (t, ct) => Task.FromResult<IEnumerable>(new[] { "x", "y" });
            cb.QueueSearch("q");
            await UiPump.Until(() => cb.RemoteItems.Count == 2);
        });
    }
}
