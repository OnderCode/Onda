namespace Onda.Demo.Pages;

/// <summary>
/// Kaynak üretici demosu: solda öznitelikli <see cref="Personel"/> sınıfının kaynağı, sağda bu sınıftan
/// derleme anında üretilmiş kolonlarla tablo; "Yeni personel" ve çift tık üretilmiş formu açar.
/// </summary>
sealed class GeneratorPage : PageBase
{
    readonly OndaCard _sourceCard = new() { Title = "Personel.cs", Icon = "" };
    readonly OndaPanel _sourceScroll = new() { UseSurface = true, AutoScroll = true };
    readonly OndaLabel _source = new() { Style = OndaLabelStyle.Code, AutoSize = true };

    readonly OndaButton _new = new() { Text = "Yeni personel", Icon = "", Kind = OndaButtonKind.Primary, Width = 150 };
    readonly OndaButton _edit = new() { Text = "Düzenle", Icon = "", Kind = OndaButtonKind.Outline, Width = 120 };
    readonly OndaButton _code = new() { Text = "Üretilen kodu göster", Icon = "", Kind = OndaButtonKind.Soft, Width = 190 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Caption, Text = "Satıra çift tıklayın: form da derleme anında üretildi." };
    readonly OndaGrid _grid = new();

    readonly OndaDrawer _drawer = new() { Side = OndaDrawerSide.Right, Width = 760, MinWidth = 420, Title = "Üretilen kod", Subtitle = "PersonelOndaForm.g.cs  •  derleme anında, yansımasız" };
    readonly OndaLabel _generated = new() { Style = OndaLabelStyle.Code, AutoSize = true, Location = new Point(0, 0) };

    readonly List<Personel> _people = SamplePeople();

    public GeneratorPage() : base("Kaynak üretici", "Sınıfa öznitelik yazın; kayıt formu ve tablo kolonları derleme anında üretilsin. Çalışma anında yansıma yok, AOT ve kırpma dostu.")
    {
        _source.Text = ReadSource();
        _sourceScroll.Controls.Add(_source);
        _sourceCard.Controls.Add(_sourceScroll);

        PersonelOndaForm.Configure(_grid);   // kolonlar [OndaColumn] / özellik türlerinden üretildi
        _grid.Columns.First(c => c.Field == nameof(Personel.Durum)).BadgeColor = v => v switch
        {
            PersonelDurum.Aktif => OndaTheme.Colors.Success,
            PersonelDurum.Izinde => OndaTheme.Colors.Warning,
            _ => OndaTheme.Colors.TextMuted,
        };
        _grid.DataSource = _people;

        _generated.Text = PersonelOndaForm.GeneratedSource.Replace("\n", Environment.NewLine);
        _drawer.Content.Controls.Add(_generated);
        _drawer.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => _drawer.Close());
        _drawer.AddButton("Panoya kopyala", OndaButtonKind.Primary, (_, _) =>
        {
            Clipboard.SetText(_generated.Text);
            OndaToast.Success("Üretilen kod panoya kopyalandı.");
        });

        _new.Click += (_, _) => AddNew();
        _edit.Click += (_, _) => EditSelected();
        _code.Click += (_, _) => ShowCode();
        _grid.RowActivated += (_, e) => Edit((Personel)e.Item);
        _grid.SelectionChanged += (_, _) => _edit.Enabled = _grid.SelectedItem != null;
        _edit.Enabled = false;

        Controls.AddRange(new Control[] { _sourceCard, _new, _edit, _code, _hint, _grid });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int leftW = Math.Min(430, Math.Max(320, r.Width * 42 / 100));
        _sourceCard.SetBounds(r.X, r.Y, leftW, r.Height);
        int top = _sourceCard.ContentTop;
        _sourceScroll.SetBounds(16, top, Math.Max(0, _sourceCard.Width - 32), Math.Max(0, _sourceCard.Height - top - 16));

        int x = r.X + leftW + Gap, w = r.Right - x;
        _new.SetBounds(x, r.Y, _new.Width, 36);
        _edit.SetBounds(_new.Right + 10, r.Y, _edit.Width, 36);
        _code.SetBounds(r.Right - _code.Width, r.Y, _code.Width, 36);
        // dar ekranda "Üretilen kodu göster" Düzenle'nin üstüne binmesin: alt satıra in
        int gridY = r.Y + 52;
        if (_code.Left < _edit.Right + 10)
        {
            _code.Location = new Point(x, r.Y + 46);
            gridY = r.Y + 98;
        }
        _hint.Location = new Point(x, gridY);
        gridY += _hint.Height + 8;
        _grid.SetBounds(x, gridY, Math.Max(0, w), Math.Max(0, r.Bottom - gridY));
    }

    void AddNew()
    {
        var p = new Personel { IseGiris = DateTime.Today, DogumTarihi = new DateTime(1995, 1, 1), IzinGun = 14 };
        if (!PersonelOndaForm.Edit(FindForm(), p, isNew: true, title: "Yeni personel")) return;
        _people.Add(p);
        _grid.RefreshData();
        _grid.SelectedItem = p;
        OndaToast.Success($"{p.AdSoyad} eklendi.");
    }

    void EditSelected()
    {
        if (_grid.SelectedItem is Personel p) Edit(p);
    }

    void Edit(Personel p)
    {
        if (!PersonelOndaForm.Edit(FindForm(), p)) return;
        _grid.RefreshData();
        OndaToast.Success($"{p.AdSoyad} güncellendi.");
    }

    void ShowCode()
    {
        var form = FindForm();
        if (form == null || _drawer.IsOpen) return;
        _drawer.Show(form);
    }

    /// <summary>Personel.cs gömülü kaynak olarak derlenir; sayfada gerçek dosya gösterilir.</summary>
    static string ReadSource()
    {
        using var s = typeof(GeneratorPage).Assembly.GetManifestResourceStream("Personel.cs.txt");
        if (s == null) return "";
        using var r = new StreamReader(s);
        return r.ReadToEnd().Replace("\r\n", "\n").Replace("\n", Environment.NewLine).TrimEnd();
    }

    static List<Personel> SamplePeople()
    {
        Personel P(string ad, string dep, string unvan, PersonelDurum d, decimal maas, int yil, int ay, bool uzak) => new()
        {
            AdSoyad = ad, Departman = dep, Unvan = unvan, Durum = d, BrutMaas = maas, IseGiris = new DateTime(yil, ay, 1),
            DogumTarihi = new DateTime(1980 + (ad.Length * 7) % 20, 1 + ad.Length % 12, 1 + ad.Length % 27),
            IzinGun = 14 + (2026 - yil) / 5 * 6, Uzaktan = uzak,
        };
        return new List<Personel>
        {
            P("Ayşe Yılmaz", "Muhasebe", "Muhasebe müdürü", PersonelDurum.Aktif, 92_500m, 2014, 3, false),
            P("Mehmet Kaya", "Satış", "Bölge satış sorumlusu", PersonelDurum.Aktif, 68_000m, 2019, 9, false),
            P("Zeynep Demir", "Bilgi İşlem", "Yazılım uzmanı", PersonelDurum.Aktif, 85_000m, 2021, 2, true),
            P("Emre Şahin", "Lojistik", "Depo şefi", PersonelDurum.Izinde, 54_000m, 2017, 6, false),
            P("Elif Çelik", "İnsan Kaynakları", "İK uzmanı", PersonelDurum.Aktif, 61_500m, 2020, 11, true),
            P("Burak Öztürk", "Satış", "Satış temsilcisi", PersonelDurum.Aktif, 47_000m, 2023, 4, false),
            P("Selin Arslan", "Muhasebe", "Muhasebe uzmanı", PersonelDurum.Aktif, 58_000m, 2022, 1, false),
            P("Can Doğan", "Bilgi İşlem", "Sistem yöneticisi", PersonelDurum.Aktif, 79_000m, 2018, 8, true),
            P("Deniz Koç", "Lojistik", "Sevkiyat sorumlusu", PersonelDurum.Ayrildi, 45_500m, 2016, 5, false),
            P("Gizem Aydın", "Satış", "Satış müdürü", PersonelDurum.Aktif, 98_000m, 2012, 10, false),
        };
    }
}
