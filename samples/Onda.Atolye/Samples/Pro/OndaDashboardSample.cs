#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaDashboardSample : Sample<OndaDashboard>
{
    string _savedLayout = "";

    public override string Title => "Yönetici panosu";
    public override string Group => "Onda Pro";
    public override string Summary => "Kutucuklardan oluşan pano: kullanıcı kutucukları sürükleyip boyutlandırır, tam ekran yapar, kaldırır; düzen kaydedilip geri yüklenir. Gösterge paneli için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Columns", "RowHeight", "TileGap", "Locked", "Responsive", "SelectedTile" };

    protected override OndaDashboard Create(OndaPanel stage)
    {
        var dash = new OndaDashboard { Dock = DockStyle.Fill, Columns = 12, RowHeight = 80 };

        var trend = new OndaChart { Dock = DockStyle.Fill, ShowCard = false, ChartType = OndaChartType.Area, Labels = new[] { "Oca", "Şub", "Mar", "Nis", "May", "Haz" } };
        trend.Series.Add(new OndaSeries("Satış", new double[] { 820e3, 760e3, 910e3, 980e3, 1.05e6, 1.1e6 }));

        var share = new OndaPieChart { Dock = DockStyle.Fill, ShowCard = false, LegendPosition = OndaLegendPosition.Bottom };
        share.SetData(new[] { ("Mağaza", 52.0), ("Web", 31.0), ("Bayi", 17.0) });

        var note = new OndaLabel { Dock = DockStyle.Fill, Text = "3 faturanın vadesi bu hafta doluyor." };

        dash.Tiles.Add(new OndaDashboardTile("trend", "Aylık satış", "") { Col = 0, Row = 0, ColSpan = 7, RowSpan = 4, MinColSpan = 4, MinRowSpan = 3, Content = trend });
        dash.Tiles.Add(new OndaDashboardTile("share", "Kanal payı", "") { Col = 7, Row = 0, ColSpan = 5, RowSpan = 4, MinColSpan = 3, MinRowSpan = 3, Content = share });
        dash.Tiles.Add(new OndaDashboardTile("note", "Hatırlatma", "") { Col = 0, Row = 4, ColSpan = 4, RowSpan = 2, Content = note });
        stage.Controls.Add(dash);
        return dash;
    }

    [Senaryo("Kutucuk ekle", "Tiles koleksiyonuna OndaDashboardTile eklenir: konum (Col, Row), boyut (ColSpan, RowSpan) ve Content denetimi.")]
    void AddTile()
    {
        var label = new OndaLabel { Dock = DockStyle.Fill, Text = "Depo doluluğu %68" };
        C.Tiles.Add(new OndaDashboardTile("depot", "Depo", "") { Col = 4, Row = 4, ColSpan = 4, RowSpan = 2, Content = label });
    }

    [Senaryo("Kutucuğu taşı ve boyutlandır", "MoveTile ve ResizeTile kutucuğu koddan yerleştirir; çakışmayı pano kendi çözer.")]
    void MoveAndResize()
    {
        var tile = C.Tiles["note"]!;
        C.MoveTile(tile, 8, 4);
        C.ResizeTile(tile, 4, 2);
    }

    [Senaryo("Düzeni kaydet ve yükle", "SaveLayout düzeni metin olarak verir; LoadLayout aynı düzeni geri getirir. İlk uygulamada kaydeder, ikincisinde yükler.")]
    void SaveAndRestore()
    {
        if (_savedLayout.Length == 0)
        {
            _savedLayout = C.SaveLayout();
            OndaToast.Success("Düzen kaydedildi. Kutucukları taşıyıp tekrar uygulayın.");
        }
        else
        {
            C.LoadLayout(_savedLayout);
            OndaToast.Info("Kayıtlı düzen yüklendi.");
        }
    }

    [Senaryo("Kilitle", "Locked true olunca kullanıcı kutucukları taşıyamaz ya da boyutlandıramaz; salt gösterim panosu için.")]
    void Lock() => C.Locked = !C.Locked;

    [Senaryo("Gizle ve geri getir", "HideTile kutucuğu kaldırır, HiddenTiles listeler, ShowTile geri getirir.")]
    void HideAndShow()
    {
        var hidden = C.HiddenTiles.FirstOrDefault();
        if (hidden != null) C.ShowTile(hidden);
        else C.HideTile(C.Tiles["share"]!);
    }

    [Senaryo("Olayları dinle", "TileRemoved ve LayoutChanged kutucuk kaldırılınca ya da düzen değişince tetiklenir; düzeni burada saklarsınız.")]
    void HandleEvents()
    {
        C.TileRemoved += (s, e) => OndaToast.Info($"\"{e.Tile.Title}\" kaldırıldı");
        C.LayoutChanged += (s, e) => OndaToast.Success("Düzen değişti, kaydedebilirsiniz.");
        OndaToast.Success("Şimdi bir kutucuğu taşıyın ya da ⋯ menüsünden kaldırın.");
    }
}
#endif
