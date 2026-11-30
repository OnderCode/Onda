namespace Onda.Demo.Pages;

/// <summary>Adres girişi: sevk ve fatura adresi, "aynı adres" anahtarı, biçimlenmiş önizleme ve doğrulama.</summary>
sealed class AddressPage : PageBase
{
    readonly OndaCard _shipCard = new() { Title = "Sevk adresi", Icon = "" };
    readonly OndaCard _billCard = new() { Title = "Fatura adresi", Icon = "" };
    readonly OndaCard _previewCard = new() { Title = "Biçimlenmiş adres", Icon = "" };

    readonly OndaAddressPicker _ship = new() { Name = "ship", Required = true, AddressLayout = OndaAddressLayout.Compact };
    readonly OndaAddressPicker _bill = new() { Name = "bill", Required = true, AddressLayout = OndaAddressLayout.Stacked };
    readonly OndaSwitch _same = new() { Text = "Fatura adresi sevk adresiyle aynı", Width = 330 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "İl listesinde yazarak arayın (\"izm\", \"istanbul\"). Posta kodu girip il boşsa il kendiliğinden seçilir." };
    readonly OndaLabel _preview = new() { Style = OndaLabelStyle.Body };
    readonly OndaButton _save = new() { Text = "Kaydet", Icon = "", Width = 120 };
    readonly OndaButton _clear = new() { Text = "Temizle", Kind = OndaButtonKind.Soft, Width = 110 };

    static readonly Dictionary<string, string[]> Neighborhoods = new()
    {
        ["Ankara/Çankaya"] = new[] { "Kızılay", "Çankaya", "Bahçelievler", "Kavaklıdere", "Gaziosmanpaşa", "Oran", "Ayrancı", "Cebeci" },
        ["İstanbul/Kadıköy"] = new[] { "Caferağa", "Moda", "Fenerbahçe", "Göztepe", "Acıbadem", "Bostancı", "Erenköy", "Kozyatağı" },
        ["İzmir/Konak"] = new[] { "Alsancak", "Kemeraltı", "Güzelyalı", "Göztepe", "Mithatpaşa", "Kültür" },
    };

    public AddressPage() : base("Adres girişi",
        "Türkiye adresi: 81 il, 973 ilçe, posta kodu denetimi. İl değişince ilçe temizlenir; posta kodu seçili ille uyuşmalıdır.")
    {
        _ship.NeighborhoodProvider = Suggest;
        _bill.NeighborhoodProvider = Suggest;
        _ship.Value = new OndaAddress { Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay", AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420" };

        _ship.AddressChanged += (_, _) => { if (_same.Checked) _bill.Value = _ship.Value; UpdatePreview(); };
        _bill.AddressChanged += (_, _) => UpdatePreview();
        _ship.Resize += (_, _) => Relayout();
        _bill.Resize += (_, _) => Relayout();
        _same.CheckedChanged += (_, _) =>
        {
            _bill.ReadOnly = _same.Checked;
            if (_same.Checked) _bill.Value = _ship.Value;
            UpdatePreview();
        };
        _save.Click += (_, _) =>
        {
            bool ok = OndaValidate.All(_ship);
            if (!_same.Checked) ok &= OndaValidate.All(_bill);
            if (ok) OndaToast.Success("Adresler kaydedildi.", "Kaydedildi");
            else OndaToast.Warning("Eksik ya da hatalı alanları düzeltin.", "Adres kaydedilemedi");
        };
        _clear.Click += (_, _) =>
        {
            _same.Checked = false;
            _ship.Value = new OndaAddress();
            _bill.Value = new OndaAddress();
            UpdatePreview();
        };

        _shipCard.Controls.Add(_ship);
        _billCard.Controls.AddRange(new Control[] { _same, _bill });
        _previewCard.Controls.AddRange(new Control[] { _hint, _preview });
        Controls.AddRange(new Control[] { _shipCard, _billCard, _previewCard, _save, _clear });
        UpdatePreview();
    }

    static IEnumerable<string> Suggest(string province, string district)
        => Neighborhoods.TryGetValue(province + "/" + district, out var l) ? l : Array.Empty<string>();

    void UpdatePreview()
    {
        string Fmt(OndaAddress a) => a.IsEmpty ? "(boş)" : a.ToString();
        _preview.Text = "Sevk:  " + Fmt(_ship.Value) + "\n" + (_same.Checked ? "Fatura: sevk adresiyle aynı" : "Fatura:  " + Fmt(_bill.Value));
        Relayout();
    }

    protected override void LayoutPage(Rectangle r)
    {
        bool wide = r.Width >= 800;
        int half = (r.Width - Gap) / 2;
        int innerTop = _shipCard.ContentTop - 4;

        int shipW = wide ? half : r.Width;
        _shipCard.SetBounds(r.X, r.Y, shipW, 10);
        _ship.SetBounds(18, innerTop, shipW - 36, _ship.Height);
        // Compact düzen alanın genişliğine göre yükseklik değiştirir
        _ship.Width = shipW - 36;
        _shipCard.Height = innerTop + _ship.Height + 22;

        int billX = wide ? r.X + half + Gap : r.X;
        int billW = wide ? r.Width - half - Gap : r.Width;
        int billY = wide ? r.Y : _shipCard.Bottom + Gap;
        _billCard.SetBounds(billX, billY, billW, 10);
        _same.Location = new Point(18, innerTop + 2);
        _bill.SetBounds(18, innerTop + 42, billW - 36, _bill.Height);
        _bill.Width = billW - 36;
        _billCard.Height = innerTop + 42 + _bill.Height + 22;

        // Geniş ekranda önizleme sol sütunda sevk adresinin altında (sağdaki tek sütunlu fatura kartı uzun)
        int y = wide ? _shipCard.Bottom + Gap : _billCard.Bottom + Gap;
        int pw = wide ? shipW : r.Width;
        _previewCard.SetBounds(r.X, y, pw, 10);
        _hint.MaximumSize = new Size(pw - 36, 0);
        _hint.Location = new Point(18, innerTop);
        _preview.MaximumSize = new Size(pw - 36, 0);
        _preview.Location = new Point(18, _hint.Bottom + 10);
        _previewCard.Height = _preview.Bottom + 22;

        int by = _previewCard.Bottom + Gap;
        _save.Location = new Point(r.X, by);
        _clear.Location = new Point(_save.Right + 10, by);
    }
}
