namespace Onda.Demo.Pages;

/// <summary>Etiket girişi: müşteri etiketleri, ürün özellikleri ve e-posta alıcıları.</summary>
sealed class TagBoxPage : PageBase
{
    readonly OndaCard _customers = new() { Title = "Müşteri etiketleri", Icon = "\uE8EC" };
    readonly OndaCard _products = new() { Title = "Ürün özellikleri", Icon = "\uE7B8" };
    readonly OndaCard _mail = new() { Title = "E-posta alıcıları", Icon = "\uE715" };

    readonly OndaLabel _customersHint = new() { Style = OndaLabelStyle.Muted, Text = "Yazdıkça öneri açılır. Listede olmayanı Enter ya da virgülle oluşturun; çipleri sürükleyerek sıralayın." };
    readonly OndaLabel _productsHint = new() { Style = OndaLabelStyle.Muted, Text = "En çok 6 özellik. Aynı özellik iki kez eklenemez (mevcut çip yanıp söner)." };
    readonly OndaLabel _mailHint = new() { Style = OndaLabelStyle.Muted, Text = "Adresleri yapıştırabilirsiniz (virgül, noktalı virgül ya da satır sonu ayırır). Geçersiz adres kırmızı çıkar." };
    readonly OndaLabel _productsCount = new() { Style = OndaLabelStyle.Caption };
    readonly OndaLabel _mailStatus = new() { Style = OndaLabelStyle.Caption };

    readonly OndaTagBox _customerTags = new() { MaxLines = 3 };
    readonly OndaTagBox _productTags = new() { MaxTags = 6, Placeholder = "Özellik ekle…" };
    readonly OndaTagBox _mailTags = new() { Placeholder = "Alıcı ekle…", AllowCustom = true };
    readonly OndaSwitch _readOnly = new() { Text = "Salt okunur" };

    public TagBoxPage() : base("Etiket girişi", "Etiket çipleri: sarılan satırlar, öneri listesi, Backspace ile silme ve sürükleyerek sıralama.")
    {
        string[] groups = { "VIP", "Toptan", "Perakende", "Bayi", "Kurumsal", "Vadesi geçmiş", "Yeni müşteri", "İhracat", "Kampanya 2026", "Proje bazlı", "İzmir", "İstanbul", "Ankara", "Bursa" };
        for (int i = 0; i < groups.Length; i++) _customerTags.Suggestions.Add(new OndaTag(groups[i], OndaTag.PaletteColor(i)));
        _customerTags.Items.Add("VIP", OndaTag.PaletteColor(0));
        _customerTags.Items.Add("Toptan", OndaTag.PaletteColor(1));
        _customerTags.Items.Add("İzmir", OndaTag.PaletteColor(10));
        _customerTags.AutoColor = true;
        _customerTags.TagsChanged += (_, _) => Relayout();

        _productTags.AddSuggestions(new[] { "Paslanmaz", "Galvaniz", "304 kalite", "316 kalite", "Su geçirmez", "İthal", "Yerli üretim", "CE belgeli", "TSE belgeli", "Ağır hizmet" });
        _productTags.SetTags(new[] { "Paslanmaz", "304 kalite", "TSE belgeli" });
        _productTags.TagsChanged += (_, _) => { UpdateCount(); Relayout(); };

        _mailTags.AddSuggestions(new[] { "muhasebe@egeyapi.example", "satinalma@egeyapi.example", "ali.demir@firma.com.tr", "depo@egeyapi.example", "yonetim@egeyapi.example" });
        _mailTags.TagValidator = OndaRules.Email;
        _mailTags.SetTags(new[] { "muhasebe@egeyapi.example", "satinalma@egeyapi", "ali.demir@firma.com.tr" });
        _mailTags.TagsChanged += (_, _) => { UpdateMail(); Relayout(); };
        _readOnly.CheckedChanged += (_, _) => _mailTags.ReadOnly = _readOnly.Checked;

        foreach (var (card, ctrls) in new (OndaCard, Control[])[]
        {
            (_customers, new Control[] { _customersHint, _customerTags }),
            (_products, new Control[] { _productsHint, _productTags, _productsCount }),
            (_mail, new Control[] { _mailHint, _mailTags, _mailStatus, _readOnly }),
        })
        {
            foreach (var c in ctrls) card.Controls.Add(c);
            Controls.Add(card);
        }
        UpdateCount();
        UpdateMail();
    }

    void UpdateCount()
    {
        _productsCount.Text = $"{_productTags.Items.Count} / {_productTags.MaxTags} özellik";
        _productsCount.ForeColor = _productTags.Items.Count >= _productTags.MaxTags ? OndaTheme.Colors.Warning : OndaTheme.Colors.TextMuted;
    }

    void UpdateMail()
    {
        int bad = _mailTags.Items.Count(t => !OndaRules.Email(t.Text));
        _mailStatus.Text = bad == 0 ? $"{_mailTags.Items.Count} alıcı, hepsi geçerli" : $"{_mailTags.Items.Count} alıcı, {bad} geçersiz adres";
        _mailStatus.ForeColor = bad == 0 ? OndaTheme.Colors.Success : OndaTheme.Colors.Danger;
    }

    /// <summary>Kartın içini dizer: ipucu, etiket kutusu, altında isteğe bağlı durum satırı. Kartın yüksekliğini döner.</summary>
    static int Stack(OndaCard card, OndaLabel hint, OndaTagBox box, Control? below, Control? belowRight = null, int minHintH = 0)
    {
        int w = card.Width - 36, y = card.ContentTop - 4;
        hint.MaximumSize = new Size(w, 0);
        hint.Location = new Point(18, y);
        y += Math.Max(hint.Height, minHintH) + 10;
        box.SetBounds(18, y, w, box.Height);
        y += box.Height + 10;
        if (below != null) { below.Location = new Point(18, y + 6); }
        if (belowRight != null) belowRight.Location = new Point(card.Width - 18 - belowRight.Width, y);
        if (below != null || belowRight != null) y += 28;
        return y + 8;
    }

    protected override void LayoutPage(Rectangle r)
    {
        bool wide = r.Width >= 880;
        int half = (r.Width - Gap) / 2;
        if (wide)
        {
            _customers.Width = half;
            _products.SetBounds(r.X + half + Gap, r.Y, r.Width - half - Gap, 10);
            _customers.Left = r.X; _customers.Top = r.Y;
            _customersHint.MaximumSize = new Size(_customers.Width - 36, 0);
            _productsHint.MaximumSize = new Size(_products.Width - 36, 0);
            int hintH = Math.Max(_customersHint.Height, _productsHint.Height);
            int h1 = Stack(_customers, _customersHint, _customerTags, null, null, hintH);
            int h2 = Stack(_products, _productsHint, _productTags, _productsCount, null, hintH);
            int h = Math.Max(h1, h2);
            _customers.Height = h;
            _products.Height = h;
            _mail.SetBounds(r.X, r.Y + h + Gap, r.Width, 10);
        }
        else
        {
            _customers.SetBounds(r.X, r.Y, r.Width, 10);
            _customers.Height = Stack(_customers, _customersHint, _customerTags, null);
            _products.SetBounds(r.X, _customers.Bottom + Gap, r.Width, 10);
            _products.Height = Stack(_products, _productsHint, _productTags, _productsCount);
            _mail.SetBounds(r.X, _products.Bottom + Gap, r.Width, 10);
        }
        _mail.Height = Stack(_mail, _mailHint, _mailTags, _mailStatus, _readOnly);
    }
}
