namespace Onda.Atolye.Samples;

sealed class FindSample : Sample<OndaPanel>
{
    public override string Title => "Bu pencerede ara";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "OndaFind penceredeki alan adlarında, değerlerde ve tablo hücrelerinde arar; kapalı sekmeleri de. Ctrl+F'e basıp \"vade\" yazın, Enter ile sonuçlar arasında gezin. Esc kapatır, imleç bulunan alanda kalır.";
    public override string Icon => "\uE721";
    public override string[] KeyProperties => new[] { "Enabled", "Visible" };

    sealed class Hareket
    {
        public string Belge { get; set; } = "";
        public string Aciklama { get; set; } = "";
        public decimal Tutar { get; set; }
    }

    OndaTextBox _gizli = null!;

    protected override OndaPanel Create(OndaPanel stage)
    {
        var form = new OndaPanel { Size = new Size(600, 250), UseSurface = true };
        var tabs = new OndaTabs { Bounds = new Rectangle(0, 0, 600, 250) };
        var genel = new OndaTabPage("Genel") { UseSurface = true }; var finans = new OndaTabPage("Finans") { UseSurface = true }; var hareket = new OndaTabPage("Hareketler") { UseSurface = true };
        genel.Controls.Add(new OndaTextBox { Label = "Ünvan", Text = "Örnek Ltd. Şti.", Bounds = new Rectangle(0, 14, 290, 62) });
        genel.Controls.Add(new OndaTextBox { Label = "Şehir", Text = "Ankara", Bounds = new Rectangle(306, 14, 290, 62) });
        genel.Controls.Add(new OndaSwitch { Text = "Vadeli satış yapılabilir", Bounds = new Rectangle(0, 90, 290, 28) });
        finans.Controls.Add(new OndaTextBox { Label = "Vade", Text = "45", Suffix = "gün", Bounds = new Rectangle(0, 14, 290, 62) });
        finans.Controls.Add(new OndaTextBox { Label = "Vade farkı", Text = "2,5", Suffix = "%", Bounds = new Rectangle(306, 14, 290, 62) });
        _gizli = new OndaTextBox { Label = "Vade özel notu", Text = "yalnız yetkili görür", Bounds = new Rectangle(0, 90, 290, 62), Visible = false };
        finans.Controls.Add(_gizli);
        hareket.Controls.Add(new OndaGrid
        {
            Bounds = new Rectangle(0, 14, 596, 186), ShowFilterRow = false,
            DataSource = new List<Hareket> { new() { Belge = "F-101", Aciklama = "Satış, vade 45 gün", Tutar = 1250m }, new() { Belge = "F-102", Aciklama = "Havale", Tutar = 900m }, new() { Belge = "F-103", Aciklama = "Satış, vade 30 gün", Tutar = 480m } },
        });
        tabs.TabPages.Add(genel); tabs.TabPages.Add(finans); tabs.TabPages.Add(hareket);
        form.Controls.Add(tabs);
        stage.Controls.Add(form);

        OndaFind.Enable();
        form.Disposed += (_, _) => OndaFind.Disable();
        return form;
    }

    [Senaryo("Aramayı aç", "Show çubuğu açar. Kutu, son arananla dolu gelir.")]
    void Open() => OndaFind.Show(C);

    [Senaryo("\"vade 45\" ara", "Sözcükler alanın adında ve değerinde birlikte aranır: adı Vade, değeri 45 olan alan ve hücre bulunur.")]
    void Query() => OndaFind.Show(C, "vade 45");

    [Senaryo("Gizli alanı göster / gizle", "Programın gizlediği alan (Visible = false) aranmaz. Gösterince Finans sekmesindeki sayı bir artar.")]
    void Hidden()
    {
        _gizli.Visible = !_gizli.Visible;
        OndaFind.Show(C, "");
        OndaFind.Show(C, "vade");
    }

    [Senaryo("Kapat", "Close, Esc ile aynıdır: imleç bulunan alanda kalır, sonuç yoksa eski yerine döner.")]
    void Shut() => OndaFind.Close();
}
