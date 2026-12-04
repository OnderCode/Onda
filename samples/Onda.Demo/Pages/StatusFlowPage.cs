namespace Onda.Demo.Pages;

/// <summary>Durum akışı: sipariş detay ekranının üst şeridi (yatay) ve dar alan için dikey örnek.</summary>
sealed class StatusFlowPage : PageBase
{
    readonly OndaCard _order = new() { Title = "Sipariş SS-2026-001187 · Ege Yapı Malzemeleri", Icon = "" };
    readonly OndaCard _vert = new() { Title = "Dar alan (dikey)", Icon = "" };
    readonly OndaCard _log = new() { Title = "Olaylar", Icon = "" };
    readonly OndaStatusFlow _flow = new();
    readonly OndaStatusFlow _flowV = new() { Orientation = OndaFlowOrientation.Vertical };
    readonly OndaButton _next = new() { Text = "İlerlet", Icon = "", Width = 110 };
    readonly OndaButton _back = new() { Text = "Geri al", Icon = "", Kind = OndaButtonKind.Secondary, Width = 110 };
    readonly OndaButton _fail = new() { Text = "Hata ver", Icon = "", Kind = OndaButtonKind.Danger, Width = 110 };
    readonly OndaButton _reset = new() { Text = "Sıfırla", Kind = OndaButtonKind.Ghost, Width = 90 };
    readonly OndaSwitch _click = new() { Text = "Adımlara tıklanabilsin", Checked = true, Width = 230 };
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Caption };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };

    public StatusFlowPage() : base("Durum akışı",
        "Kayıt detay ekranının üst şeridi: her adımda ikon, ad ve tarih/kişi; tamamlanan kısma kadar dolan çizgi, süren adımda nabız. Dar alanda kendiliğinden dikey olur.")
    {
        var d = DateTime.Now.Date;
        _flow.AddStep("Teklif", d.AddDays(-9).ToString("d MMM") + " · Ayşe D.", "", OndaStepState.Done);
        _flow.AddStep("Onay", d.AddDays(-7).ToString("d MMM") + " · Mehmet A.", "", OndaStepState.Done);
        _flow.AddStep("Sevk", "", "", OndaStepState.Current);
        _flow.AddStep("Fatura", "", "");
        _flow.AddStep("Kapandı", "", "");
        _flow.AllowStepClick = true;
        _flow.StepClick += (_, e) => _status.Text = $"“{e.Step.Text}” adımına tıklandı ({e.Index + 1}. adım, {e.Step.State}).";
        _flow.CurrentChanged += (_, _) => _status.Text = _flow.CurrentIndex >= _flow.Steps.Count ? "Sipariş kapandı." : _flow.CurrentIndex < 0 ? "Akış başlamadı." : $"Geçerli adım: {_flow.Steps[_flow.CurrentIndex].Text} ({_flow.Steps[_flow.CurrentIndex].State}).";

        _flowV.AddStep("Fatura oluşturuldu", d.AddDays(-3).ToString("d MMM") + " · Sistem", "", OndaStepState.Done);
        _flowV.AddStep("Onaya gönderildi", d.AddDays(-3).ToString("d MMM") + " · Ayşe D.", "", OndaStepState.Done);
        _flowV.AddStep("Finans onayı", "Mehmet Aydın bekleniyor", "", OndaStepState.Current);
        _flowV.AddStep("GİB'e gönder (atlanabilir)", "", "", OndaStepState.Skipped);
        _flowV.AddStep("Tahsilat", "", "");

        _next.Click += (_, _) => { if (!_flow.Advance()) _status.Text = "İlerletilemedi: akış bitti ya da adım hatalı (önce Geri al)."; };
        _back.Click += (_, _) => { if (!_flow.GoBack()) _status.Text = "Geri alınacak adım yok."; };
        _fail.Click += (_, _) => { if (!_flow.Fail()) _status.Text = "Hata verilecek süren adım yok."; };
        _reset.Click += (_, _) => _flow.Reset();
        _click.CheckedChanged += (_, _) => _flow.AllowStepClick = _click.Checked;
        _hint.Text = "Klavye: akışa odaklanıp ← → ile gezin, Enter ile seçin. Adım alt yazısı sığmazsa … ile kısalır, üzerine gelince tamamı görünür.";
        _status.Text = "Geçerli adım: Sevk (Current).";

        _order.Controls.AddRange(new Control[] { _flow, _next, _back, _fail, _reset, _click, _status, _hint });
        _vert.Controls.Add(_flowV);
        Controls.AddRange(new Control[] { _order, _vert });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int top = _order.ContentTop;
        _order.SetBounds(r.X, r.Y, r.Width, top + 100 + 60 + 70);
        _flow.SetBounds(12, top, r.Width - 24, 100);
        int by = top + 112;
        _next.Location = new Point(18, by);
        _back.Location = new Point(_next.Right + 8, by);
        _fail.Location = new Point(_back.Right + 8, by);
        _reset.Location = new Point(_fail.Right + 8, by);
        _click.Location = new Point(_reset.Right + 20, by + 5);
        _status.SetBounds(18, by + 46, r.Width - 36, 20);
        _hint.SetBounds(18, by + 70, r.Width - 36, 20);
        _order.Height = _hint.Bottom + 18;

        int y2 = _order.Bottom + Gap;
        int w = Math.Min(380, r.Width);
        _vert.SetBounds(r.X, y2, w, Math.Max(220, Math.Min(r.Bottom - y2, _vert.ContentTop + _flowV.PreferredHeightFor(w - 24) + 16)));
        _flowV.SetBounds(12, _vert.ContentTop, w - 24, _flowV.PreferredHeightFor(w - 24));
    }
}
