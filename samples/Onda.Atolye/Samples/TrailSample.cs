namespace Onda.Atolye.Samples;

sealed class TrailSample : Sample<OndaPanel>
{
    public override string Title => "Nerede kalmıştım";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "OndaTrail elle değiştirilen alanları hatırlar. Önce kutulardan birkaçını değiştirin, sonra Ctrl+Shift+Backspace'e basın: imleç son değiştirdiğiniz alana döner. Ctrl+Shift basılı kalırsa liste açılır.";
    public override string Icon => "\uE72B";
    public override string[] KeyProperties => new[] { "Enabled", "Visible" };

    sealed class Urun
    {
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public decimal Fiyat { get; set; }
    }

    protected override OndaPanel Create(OndaPanel stage)
    {
        var form = new OndaPanel { Size = new Size(560, 296), UseSurface = true };
        var ad = new OndaTextBox { Label = "Ad soyad", Bounds = new Rectangle(0, 0, 270, 70) };
        var tarih = new OndaDatePicker { Label = "Teslim tarihi", Bounds = new Rectangle(290, 0, 270, 70), Value = DateTime.Today };
        var acil = new OndaSwitch { Text = "Acil", Location = new Point(0, 84) };
        var grid = new OndaGrid
        {
            AllowEdit = true, Bounds = new Rectangle(0, 126, 560, 170), ShowFilterRow = false,
            DataSource = new List<Urun> { new() { Kod = "K1", Ad = "Koli 40x30", Fiyat = 120m }, new() { Kod = "K2", Ad = "Bant 45 mm", Fiyat = 35m }, new() { Kod = "K3", Ad = "Etiket", Fiyat = 18m } },
        };
        form.Controls.AddRange(new Control[] { ad, tarih, acil, grid });
        stage.Controls.Add(form);

        OndaTrail.Enable();
        OndaTrail.Register("Ürün", (Urun u) => u.Kod, u => u.Ad);
        OndaTrail.SetRecord(form, "Sipariş");
        form.Disposed += (_, _) => OndaTrail.Disable();
        return form;
    }

    [Senaryo("Geri dön", "GoBack son değiştirilen yere gider; imleç oradaysa bir öncekine. Hiçbir şey değiştirmediyseniz bunu söyler.")]
    void Back() => OndaTrail.GoBack();

    [Senaryo("Son yerler", "ShowList listeyi açık bırakır: ok tuşları ya da fareyle seçin, Enter gider, Esc kapatır.")]
    void List() => OndaTrail.ShowList();

    [Senaryo("Değerleri gizle / göster", "ShowValues = false: listede eski ve yeni değer yazılmaz. Ekranı başkalarının gördüğü yerler için.")]
    void Values()
    {
        OndaTrail.ShowValues = !OndaTrail.ShowValues;
        OndaTrail.ShowList();
    }

    [Senaryo("Geçmişi sil", "Clear bütün yerleri unutur; örneğin kullanıcı değişince çağrılır.")]
    void Forget() => OndaTrail.Clear();
}
