using System.Globalization;
using Onda;
using SirketApp.Data;

namespace SirketApp.Pages;

/// <summary>Ana sayfa: özet kartları, son hareketler ve hızlı işlemler.</summary>
sealed class HomePage : OndaPage
{
    const int Gap = 20;
    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    readonly SummaryCard _customers = new("Müşteriler", "");
    readonly SummaryCard _balance = new("Toplam alacak", "");
    readonly SummaryCard _risk = new("Riskli müşteri", "");
    readonly OndaProgress _riskBar = new() { Kind = OndaProgressKind.Danger, ShowText = false };

    readonly OndaCard _activity = new() { Title = "Son hareketler", Icon = "" };
    readonly OndaTimeline _timeline = new() { NewestFirst = true };

    readonly OndaCard _actions = new() { Title = "Hızlı işlemler", Icon = "" };
    readonly OndaButton _newCustomer = new() { Text = "Yeni müşteri", Icon = "", Kind = OndaButtonKind.Primary };
    readonly OndaButton _openList = new() { Text = "Müşteri listesi", Icon = "", Kind = OndaButtonKind.Outline };
    readonly OndaButton _openSettings = new() { Text = "Görünüm ayarları", Icon = "", Kind = OndaButtonKind.Ghost };

    public HomePage()
    {
        Subtitle = "Hoş geldiniz. Bu şablon, kendi ekranlarınızı eklemeniz için hazır bir başlangıç noktasıdır.";
        _risk.SetBar(_riskBar);
        _activity.Controls.Add(_timeline);
        _actions.Controls.AddRange(new Control[] { _newCustomer, _openList, _openSettings });
        Content.Controls.AddRange(new Control[] { _customers, _balance, _risk, _activity, _actions });

        var now = DateTime.Now;
        _timeline.Items.Add(new OndaTimelineItem(now.AddMinutes(-12), "Fatura kesildi", "Akdeniz Gıda Ltd. Şti. • 18.450,00 ₺", OndaTimelineKind.Success, Environment.UserName));
        _timeline.Items.Add(new OndaTimelineItem(now.AddHours(-2), "Ödeme gecikti", "Deniz Yapı Malzemeleri • vadesi 3 gün geçti", OndaTimelineKind.Danger));
        _timeline.Items.Add(new OndaTimelineItem(now.AddHours(-5), "Yeni müşteri", "Vadi İnşaat kaydedildi", OndaTimelineKind.Info, Environment.UserName));
        _timeline.Items.Add(new OndaTimelineItem(now.AddDays(-1).AddHours(-1), "Teklif onaylandı", "Hisar Otomotiv • 42 kalem", OndaTimelineKind.Success));
        _timeline.Items.Add(new OndaTimelineItem(now.AddDays(-2), "Bakiye hatırlatması", "Fırat Elektrik'e e-posta gönderildi", OndaTimelineKind.Warning));

        _newCustomer.Click += (_, _) => Shell?.Navigate<CustomersPage>()?.NewRecord();
        _openList.Click += (_, _) => Shell?.Navigate<CustomersPage>();
        _openSettings.Click += (_, _) => Shell?.Navigate<SettingsPage>();
    }

    protected override Task LoadAsync(CancellationToken cancellationToken)
    {
        var all = SampleData.Customers;
        int risky = all.Count(c => c.Status == "Riskli");
        _customers.Set(all.Count.ToString("N0", Tr), $"{all.Count(c => c.Active)} çalışılan");
        _balance.Set(all.Where(c => c.Balance > 0).Sum(c => c.Balance).ToString("C0", Tr), "pozitif bakiyelerin toplamı");
        _risk.Set(risky.ToString("N0", Tr), all.Count == 0 ? "kayıt yok" : $"müşterilerin %{100.0 * risky / all.Count:0}");
        _riskBar.Value = all.Count == 0 ? 0 : 100f * risky / all.Count;
        return Task.CompletedTask;
    }

    protected override void LayoutContent(Rectangle r)
    {
        // Üstte üç özet kartı
        int cardW = (r.Width - Gap * 2) / 3, cardH = 144;
        _customers.SetBounds(r.X, r.Y, cardW, cardH);
        _balance.SetBounds(r.X + cardW + Gap, r.Y, cardW, cardH);
        _risk.SetBounds(r.X + (cardW + Gap) * 2, r.Y, r.Right - (r.X + (cardW + Gap) * 2), cardH);

        // Altta solda hareketler, sağda hızlı işlemler
        int y = r.Y + cardH + Gap, h = r.Bottom - y;
        int sideW = Math.Min(320, Math.Max(240, r.Width / 3));
        _activity.SetBounds(r.X, y, r.Width - sideW - Gap, h);
        _actions.SetBounds(_activity.Right + Gap, y, sideW, h);

        int top = _activity.ContentTop;
        _timeline.SetBounds(12, top, _activity.Width - 24, _activity.Height - top - 12);

        int by = _actions.ContentTop + 4, bw = _actions.Width - 36;
        foreach (var b in new[] { _newCustomer, _openList, _openSettings })
        {
            b.SetBounds(18, by, bw, b.Height);
            by += b.Height + 10;
        }
    }

    /// <summary>Başlık, büyük değer ve açıklamadan oluşan özet kartı.</summary>
    sealed class SummaryCard : OndaCard
    {
        readonly OndaLabel _value = new() { Style = OndaLabelStyle.Header, AutoSize = false };
        readonly OndaLabel _note = new() { Style = OndaLabelStyle.Muted, AutoSize = false };

        public SummaryCard(string title, string icon)
        {
            Title = title;
            Icon = icon;
            Controls.Add(_value);
            Controls.Add(_note);
        }

        Control? _bar;

        /// <summary>Açıklamanın altında isteğe bağlı bir çubuk gösterir.</summary>
        public void SetBar(Control bar)
        {
            if (_bar != null) Controls.Remove(_bar);
            _bar = bar;
            Controls.Add(bar);
            PerformLayout();
        }

        public void Set(string value, string note)
        {
            _value.Text = value;
            _note.Text = note;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int top = ContentTop + 2;
            _value.SetBounds(18, top, Width - 36, 36);
            _note.SetBounds(18, top + 38, Width - 36, 22);
            _bar?.SetBounds(18, Height - 20, Width - 36, 6);
        }
    }
}
