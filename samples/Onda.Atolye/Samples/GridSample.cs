namespace Onda.Atolye.Samples;

sealed class GridSample : Sample<OndaGrid>
{
    sealed class Hareket
    {
        public string Tarih { get; set; } = "";
        public string Islem { get; set; } = "";
        public int Adet { get; set; }
    }

    sealed class Urun
    {
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public string Kategori { get; set; } = "";
        public decimal Fiyat { get; set; }
        public int Stok { get; set; }
        public bool Satista { get; set; } = true;
        public DateTime Eklendi { get; set; }
        public double Doluluk { get; set; }
        public List<Hareket> Hareketler { get; set; } = new();
    }

    string? _layout;

    public override string Title => "Tablo (OndaGrid)";
    public override string Group => "Veri";
    public override string Summary => "Büyük veri listelerinin ana bileşeni: sıralama, filtre satırı, arama, toplamlar, satır içi düzenleme, ana-detay, çoklu seçim ve kolon düzeni hazır gelir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "DataSource", "AllowEdit", "MultiSelect", "ShowFilterRow", "ShowFooter", "Striped", "FrozenColumnCount" };

    static List<Urun> Data() => new()
    {
        new Urun { Kod = "U-001", Ad = "Çalışma masası", Kategori = "Mobilya", Fiyat = 4250, Stok = 14, Eklendi = new DateTime(2026, 1, 12), Doluluk = 80,
            Hareketler = { new Hareket { Tarih = "03.02.2026", Islem = "Giriş", Adet = 20 }, new Hareket { Tarih = "21.03.2026", Islem = "Satış", Adet = -6 } } },
        new Urun { Kod = "U-002", Ad = "Ofis koltuğu", Kategori = "Mobilya", Fiyat = 3890, Stok = 3, Eklendi = new DateTime(2026, 2, 5), Doluluk = 15,
            Hareketler = { new Hareket { Tarih = "10.02.2026", Islem = "Giriş", Adet = 12 }, new Hareket { Tarih = "05.04.2026", Islem = "Satış", Adet = -9 } } },
        new Urun { Kod = "U-003", Ad = "Masa lambası", Kategori = "Aydınlatma", Fiyat = 349.9m, Stok = 120, Eklendi = new DateTime(2026, 2, 18), Doluluk = 95,
            Hareketler = { new Hareket { Tarih = "20.02.2026", Islem = "Giriş", Adet = 150 }, new Hareket { Tarih = "02.05.2026", Islem = "Satış", Adet = -30 } } },
        new Urun { Kod = "U-004", Ad = "Kablosuz klavye", Kategori = "Donanım", Fiyat = 690, Stok = 0, Satista = false, Eklendi = new DateTime(2026, 3, 2), Doluluk = 0,
            Hareketler = { new Hareket { Tarih = "04.03.2026", Islem = "Giriş", Adet = 40 }, new Hareket { Tarih = "28.05.2026", Islem = "Satış", Adet = -40 } } },
        new Urun { Kod = "U-005", Ad = "Monitör 27\"", Kategori = "Donanım", Fiyat = 7450, Stok = 8, Eklendi = new DateTime(2026, 3, 21), Doluluk = 40,
            Hareketler = { new Hareket { Tarih = "25.03.2026", Islem = "Giriş", Adet = 20 }, new Hareket { Tarih = "11.06.2026", Islem = "Satış", Adet = -12 } } },
        new Urun { Kod = "U-006", Ad = "Dosya dolabı", Kategori = "Mobilya", Fiyat = 2890, Stok = 22, Eklendi = new DateTime(2026, 4, 9), Doluluk = 70,
            Hareketler = { new Hareket { Tarih = "12.04.2026", Islem = "Giriş", Adet = 25 }, new Hareket { Tarih = "30.06.2026", Islem = "Satış", Adet = -3 } } },
        new Urun { Kod = "U-007", Ad = "Fare altlığı", Kategori = "Aksesuar", Fiyat = 129.5m, Stok = 260, Eklendi = new DateTime(2026, 4, 30), Doluluk = 100,
            Hareketler = { new Hareket { Tarih = "02.05.2026", Islem = "Giriş", Adet = 300 }, new Hareket { Tarih = "15.07.2026", Islem = "Satış", Adet = -40 } } },
        new Urun { Kod = "U-008", Ad = "Web kamerası", Kategori = "Donanım", Fiyat = 1190, Stok = 5, Eklendi = new DateTime(2026, 5, 14), Doluluk = 25,
            Hareketler = { new Hareket { Tarih = "16.05.2026", Islem = "Giriş", Adet = 15 }, new Hareket { Tarih = "09.08.2026", Islem = "Satış", Adet = -10 } } },
    };

    protected override OndaGrid Create(OndaPanel stage)
    {
        var grid = new OndaGrid { Dock = DockStyle.Fill };
        grid.Columns.Add(new OndaGridColumn("Kod", "Kod", 90));
        grid.Columns.Add(new OndaGridColumn("Ad", "Ürün adı", 240) { Fill = true });
        grid.Columns.Add(new OndaGridColumn("Kategori", "Kategori", 130));
        grid.Columns.Add(new OndaGridColumn("Fiyat", "Birim fiyat", 130, OndaColumnKind.Money));
        grid.Columns.Add(new OndaGridColumn("Stok", "Stok", 90, OndaColumnKind.Number));
        grid.DataSource = Data();
        stage.Controls.Add(grid);
        return grid;
    }

    [Senaryo("Kolon türleri", "OndaColumnKind: Check, Date, Progress, Badge gibi türler hücreyi uygun biçimde çizer.")]
    void ColumnKinds()
    {
        C.Columns.First(c => c.Field == "Kategori").Kind = OndaColumnKind.Badge;
        C.Columns.Add(new OndaGridColumn("Satista", "Satışta", 90, OndaColumnKind.Check));
        C.Columns.Add(new OndaGridColumn("Eklendi", "Eklenme", 120, OndaColumnKind.Date));
        C.Columns.Add(new OndaGridColumn("Doluluk", "Doluluk", 140, OndaColumnKind.Progress) { ProgressMax = 100 });
        C.RefreshData();
    }

    [Senaryo("Veri bağla", "DataSource herhangi bir listeyi alır; kayıt ekleyip sildikten sonra RefreshData çağrılır.")]
    void BindData()
    {
        var yeni = Data();
        yeni.Add(new Urun { Kod = "U-009", Ad = "Yeni eklenen ürün", Kategori = "Aksesuar", Fiyat = 99, Stok = 10, Eklendi = DateTime.Today });
        C.DataSource = yeni;
        OndaToast.Info($"{C.TotalCount} kayıt yüklendi.");
    }

    [Senaryo("Filtre satırı", "ShowFilterRow başlığın altındaki kutuları açıp kapatır; ClearFilters ya da kolonun FilterText'i kodla ayarlanır.")]
    void FilterRow()
    {
        C.ShowFilterRow = true;
        C.Columns.First(c => c.Field == "Kategori").FilterText = "Donanım";
        OndaToast.Info($"{C.RowCount} / {C.TotalCount} kayıt görünüyor.", "Filtre: Donanım");
    }

    [Senaryo("Arama", "SearchText görünen bütün kolonlarda arar; Türkçe karakterleri sadeleştirir ve eşleşmeyi vurgular.")]
    void Search()
    {
        C.ClearFilters();
        C.SearchText = "mobilya";
    }

    [Senaryo("Sıralama", "Sort(kolon, descending) kodla sıralar; kullanıcı da başlığa tıklayarak sıralayabilir.")]
    void SortRows() => C.Sort(C.Columns.First(c => c.Field == "Fiyat"), descending: true);

    [Senaryo("Toplamlar", "ShowTotal kolon toplamını alt şeritte gösterir; Sum süzülmüş satırların toplamını koddan verir.")]
    void Totals()
    {
        var stok = C.Columns.First(c => c.Field == "Stok");
        stok.ShowTotal = true;
        C.Columns.First(c => c.Field == "Fiyat").ShowTotal = true;
        C.ShowFooter = true;
        OndaToast.Info($"Toplam stok: {C.Sum(stok):N0}");
    }

    [Senaryo("Satır içi düzenleme", "AllowEdit hücreyi çift tıkla düzenletir; değişen hücreler işaretlenir, HasChanges/ChangeCount takip eder, AcceptChanges sıfırlar.")]
    void InlineEdit()
    {
        C.AllowEdit = true;
        C.Columns.First(c => c.Field == "Kod").ReadOnly = true;
        C.CellValidating += (s, e) =>
        {
            if (e.Column.Field == "Stok" && e.NewValue is int n && n < 0)
                e.Error = "Stok negatif olamaz.";
        };
        C.CellValueChanged += (s, e) => OndaToast.Info($"{e.Column.Caption}: {e.OldValue} → {e.NewValue}  ({C.ChangeCount} değişiklik)");
        OndaToast.Success("Bir hücreyi çift tıklayıp değiştirin.");
    }

    [Senaryo("Ana-detay", "DetailSource satırın alt kayıtlarını verir; DetailGridSetup iç tablonun kolonlarını tanımlar.")]
    void MasterDetail()
    {
        C.DetailSource = o => ((Urun)o).Hareketler;
        C.DetailGridSetup = d =>
        {
            d.Columns.Add(new OndaGridColumn("Tarih", "Tarih", 120));
            d.Columns.Add(new OndaGridColumn("Islem", "İşlem", 120));
            d.Columns.Add(new OndaGridColumn("Adet", "Adet", 90, OndaColumnKind.Number));
        };
        C.RefreshData();
        C.ExpandRow(C.VisibleRows[0]);
    }

    [Senaryo("Çoklu seçim", "MultiSelect onay kutuları ekler; SelectedItems işaretli kayıtları, SetSelected/SelectAll kodla seçim yapar.")]
    void MultiSelect()
    {
        C.MultiSelect = true;
        C.SetSelected(C.VisibleRows[0], true);
        C.SetSelected(C.VisibleRows[2], true);
        OndaToast.Info(string.Join(", ", C.SelectedItems.Cast<Urun>().Select(u => u.Ad)), $"{C.SelectedCount} ürün seçili");
    }

    [Senaryo("Koşullu biçim", "FormatRules satır ya da hücreyi koşula göre renklendirir: stok bittiyse kırmızı, azsa uyarı rengi.")]
    void ConditionalFormat()
    {
        var stok = C.Columns.First(c => c.Field == "Stok");
        C.FormatRules.Clear();
        C.FormatRules.Add(OndaFormatRule.Row(it => !((Urun)it).Satista, OndaFormatTone.Muted));
        C.FormatRules.Add(OndaFormatRule.EqualTo(stok, 0, OndaFormatTone.Danger, applyToRow: true));
        C.FormatRules.Add(OndaFormatRule.LessThan(stok, 10, OndaFormatTone.Warning));
        C.Invalidate();
    }

    [Senaryo("Kolon düzeni kaydet / yükle", "SaveLayout genişlik, sıra ve görünürlüğü metin olarak verir; LoadLayout geri yükler, ResetLayout varsayılana döner.")]
    void Layout()
    {
        if (_layout == null)
        {
            C.SetColumnVisible(C.Columns.First(c => c.Field == "Kategori"), false);
            _layout = C.SaveLayout();
            C.ResetLayout();
            OndaToast.Info("Düzen kaydedildi ve sıfırlandı. Senaryoyu tekrar uygulayın.");
        }
        else
        {
            C.LoadLayout(_layout);
            _layout = null;
            OndaToast.Success("Kayıtlı düzen geri yüklendi (Kategori gizli).");
        }
    }

#if ONDA_PRO
    [Senaryo("Gruplama (Onda Pro)", "GroupBy(kolon) satırları o kolonun değerine göre gruplar; grup satırında sayı ve toplamlar görünür. ExpandAll/CollapseAll ile açılıp kapanır.")]
    void GroupByCategory()
    {
        var kategori = C.Columns.First(c => c.Field == "Kategori");
        C.GroupBy(kategori);
        C.ExpandAll();
    }
#endif
}
