namespace Onda.Atolye.Samples;

sealed class ListViewSample : Sample<OndaListView>
{
    sealed class Urun
    {
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public decimal Fiyat { get; set; }
        public int Stok { get; set; }
    }

    readonly List<Urun> _urunler = new()
    {
        new Urun { Kod = "U-001", Ad = "Çalışma masası", Fiyat = 4250, Stok = 14 },
        new Urun { Kod = "U-002", Ad = "Ofis koltuğu", Fiyat = 3890, Stok = 3 },
        new Urun { Kod = "U-003", Ad = "Masa lambası", Fiyat = 349.9m, Stok = 120 },
        new Urun { Kod = "U-004", Ad = "Dosya dolabı", Fiyat = 2890, Stok = 22 },
        new Urun { Kod = "U-005", Ad = "Monitör standı", Fiyat = 540, Stok = 35 },
    };

    public override string Title => "Hazır liste (OndaListView)";
    public override string Group => "Veri";
    public override string Summary => "Başlık, arama kutusu, Yeni / Düzenle / Sil düğmeleri ve Excel çıktısı hazır gelen tablo. CRUD ekranlarının iskeleti olarak kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "DataSource", "SearchPlaceholder", "ConfirmDelete", "ExcelFileName" };

    protected override OndaListView Create(OndaPanel stage)
    {
        var list = new OndaListView { Dock = DockStyle.Fill, Title = "Ürünler", ExcelFileName = "Urunler" };
        list.Grid.Columns.Add(new OndaGridColumn("Kod", "Kod", 90));
        list.Grid.Columns.Add(new OndaGridColumn("Ad", "Ürün adı", 240) { Fill = true });
        list.Grid.Columns.Add(new OndaGridColumn("Fiyat", "Birim fiyat", 130, OndaColumnKind.Money));
        list.Grid.Columns.Add(new OndaGridColumn("Stok", "Stok", 90, OndaColumnKind.Number));
        list.DataSource = _urunler;
        stage.Controls.Add(list);
        return list;
    }

    [Senaryo("Başlık ve arama metni", "Title ve SearchPlaceholder liste üstündeki metinleri belirler.")]
    void Texts()
    {
        C.Title = "Stok kartları";
        C.SearchPlaceholder = "Kod ya da ürün adı ara…";
    }

    [Senaryo("Yeni ve Düzenle olayları", "NewRequested / EditRequested düğmeler, çift tık, Enter ve Ctrl+N ile tetiklenir; pencereyi siz açarsınız.")]
    void NewAndEdit()
    {
        C.NewRequested += (s, e) => OndaToast.Info("Yeni ürün penceresi açılacak.");
        C.EditRequested += (s, e) => OndaToast.Info(((Urun)e.Item).Ad, "Düzenlenecek ürün");
        OndaToast.Success("Yeni'ye basın ya da bir satırı çift tıklayın.");
    }

    [Senaryo("Silme ve onay", "Silmeden önce onay sorulur (ConfirmDelete); DeleteRequested'da kaydı listeden siz çıkarırsınız.")]
    void Delete()
    {
        C.DeleteRequested += (s, e) =>
        {
            _urunler.Remove((Urun)e.Item);
            C.Grid.RefreshData();
            OndaToast.Warning($"{((Urun)e.Item).Ad} silindi.");
        };
        C.DeleteMessage = "Seçili ürün silinsin mi?";
        OndaToast.Success("Bir satır seçip Sil'e basın.");
    }

    [Senaryo("Onaysız sil", "ConfirmDelete = false iken Sil doğrudan DeleteRequested'a gider; Geri al gibi bir akışla birlikte kullanılır.")]
    void NoConfirm() => C.ConfirmDelete = false;

    [Senaryo("Kodla işlem", "PerformNew / PerformEdit / PerformDelete düğmeye basılmış gibi çalışır; SelectedItem ile satır seçilir.")]
    void Perform()
    {
        C.SelectedItem = _urunler[1];
        C.PerformEdit();
    }

    [Senaryo("Excel dosya adı", "ExcelFileName dışa aktarılan dosyanın önerilen adını verir; tablonun içindeki grid de Grid özelliğiyle erişilir.")]
    void ExcelName()
    {
        C.ExcelFileName = "Stok-Raporu";
        C.Grid.Striped = false;
        OndaToast.Info("Excel düğmesi \"Stok-Raporu\" adını önerecek.");
    }
}
