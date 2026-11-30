using Xunit;

namespace Onda.Tests.Visual;

/// <summary>
/// Bileşenlerin açık ve koyu temadaki görünümü kayıtlı görüntülerle karşılaştırılır (tasarım bozulursa test düşer).
/// Yalnız .NET 10'da ve %100 ekran ölçeğinde çalışır: .NET Framework'ün çizimi küçük farklar gösterir.
/// </summary>
[Collection("Motion")]
public class SnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    sealed class Row
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string City { get; set; } = "";
        public string Status { get; set; } = "";
        public decimal Balance { get; set; }
        public DateTime Date { get; set; }
    }

    static Control Stack(params Control[] items)
    {
        var p = new OndaPanel();
        int y = 12;
        foreach (var c in items)
        {
            c.Location = new Point(16, y);
            p.Controls.Add(c);
            y += c.Height + 12;
        }
        return p;
    }

    [Fact]
    public void Buttons()
    {
        if (!CanRun()) return;
        Snapshot.Verify("buttons", () =>
        {
            var p = new OndaPanel();
            int x = 16;
            foreach (var (text, kind, icon) in new[]
            {
                ("Kaydet", OndaButtonKind.Primary, ""), ("Vazgeç", OndaButtonKind.Secondary, ""),
                ("Dışa aktar", OndaButtonKind.Outline, ""), ("Filtre", OndaButtonKind.Ghost, ""),
                ("Sil", OndaButtonKind.Danger, ""),
            })
            {
                var b = new OndaButton { Text = text, Kind = kind, Icon = icon, Location = new Point(x, 16) };
                p.Controls.Add(b);
                x += b.Width + 10;
            }
            return p;
        }, new Size(640, 70));
    }

    [Fact]
    public void Inputs()
    {
        if (!CanRun()) return;
        Snapshot.Verify("inputs", () =>
        {
            var name = new OndaTextBox { Label = "Ünvan", Required = true, Width = 300, Text = "Akdeniz Gıda Ltd. Şti." };
            var vkn = new OndaTextBox { Label = "Vergi kimlik no", Kind = OndaInputKind.Vkn, Width = 300, Text = "1234567890" };
            var iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban, Width = 300 };
            iban.SetError("Geçersiz IBAN.");
            var money = new OndaTextBox { Label = "Bakiye", Kind = OndaInputKind.Money, Width = 300, Text = "18450,5" };
            return Stack(name, vkn, iban, money);
        }, new Size(340, 400));
    }

    [Fact]
    public void Selection()
    {
        if (!CanRun()) return;
        Snapshot.Verify("selection", () =>
        {
            var seg = new OndaSegmented { Items = new[] { "Gün", "Hafta", "Ay", "Yıl" }, SelectedIndex = 2, Width = 320 };
            var sw = new OndaSwitch { Text = "Satışta", Checked = true };
            var cb = new OndaCheckBox { Text = "E-fatura mükellefi", Checked = true };
            var cb2 = new OndaCheckBox { Text = "Kara listede" };
            var rating = new OndaRating { AllowHalf = true, Value = 3.5f, ShowValue = true };
            var bar = new OndaProgress { Value = 64, Width = 320, ShowText = true };
            return Stack(seg, sw, cb, cb2, rating, bar);
        }, new Size(360, 280));
    }

    [Fact]
    public void Card_and_empty_state()
    {
        if (!CanRun()) return;
        Snapshot.Verify("card-empty", () =>
        {
            var card = new OndaCard { Title = "Son siparişler", Icon = "" };
            var empty = new OndaEmptyState
            {
                Icon = "", Title = "Henüz sipariş yok", Description = "İlk siparişi oluşturduğunuzda burada görünür.",
                PrimaryText = "Yeni sipariş",
            };
            card.Controls.Add(empty);
            card.Layout += (_, _) => empty.SetBounds(1, card.ContentTop, card.Width - 2, card.Height - card.ContentTop - 1);
            return card;
        }, new Size(420, 300));
    }

    [Fact]
    public void Grid()
    {
        if (!CanRun()) return;
        Snapshot.Verify("grid", () =>
        {
            var g = new OndaGrid();
            g.Columns.Add(new OndaGridColumn("Code", "Kod", 80));
            g.Columns.Add(new OndaGridColumn("Name", "Ünvan", 200) { Fill = true });
            g.Columns.Add(new OndaGridColumn("City", "Şehir", 100));
            g.Columns.Add(new OndaGridColumn("Status", "Durum", 100, OndaColumnKind.Badge)
            {
                BadgeColor = v => (v as string) == "Riskli" ? OndaTheme.Colors.Danger : OndaTheme.Colors.Success,
            });
            g.Columns.Add(new OndaGridColumn("Date", "Son sipariş", 110, OndaColumnKind.Date));
            g.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 130, OndaColumnKind.Money));
            g.DataSource = new List<Row>
            {
                new() { Code = "C-0001", Name = "Akdeniz Gıda Ltd. Şti.", City = "Antalya", Status = "Aktif", Balance = 18450.5m, Date = new DateTime(2026, 11, 28) },
                new() { Code = "C-0002", Name = "Boğaziçi Lojistik A.Ş.", City = "İstanbul", Status = "Aktif", Balance = 129042.36m, Date = new DateTime(2026, 11, 26) },
                new() { Code = "C-0003", Name = "Çınar Mobilya", City = "Bursa", Status = "Riskli", Balance = -3743.51m, Date = new DateTime(2026, 9, 3) },
                new() { Code = "C-0004", Name = "Deniz Yapı Malzemeleri", City = "İzmir", Status = "Aktif", Balance = 238093.35m, Date = new DateTime(2026, 11, 29) },
                new() { Code = "C-0005", Name = "Ege Tekstil San. Tic.", City = "Denizli", Status = "Aktif", Balance = 1009.54m, Date = new DateTime(2026, 11, 21) },
            };
            return g;
        }, new Size(820, 340));
    }

    [Fact]
    public void Timeline()
    {
        if (!CanRun()) return;
        Snapshot.Verify("timeline", () =>
        {
            var now = new DateTime(2026, 11, 30, 15, 0, 0);
            var t = new OndaTimeline { Now = now, NewestFirst = true };
            t.Items.Add(new OndaTimelineItem(now.AddMinutes(-12), "Fatura kesildi", "Akdeniz Gıda • 18.450,00 ₺", OndaTimelineKind.Success, "Ayşe Demir"));
            t.Items.Add(new OndaTimelineItem(now.AddHours(-3), "Ödeme gecikti", "Deniz Yapı • vadesi 3 gün geçti", OndaTimelineKind.Danger));
            t.Items.Add(new OndaTimelineItem(now.AddDays(-1), "Teklif onaylandı", "Hisar Otomotiv • 42 kalem", OndaTimelineKind.Info));
            return t;
        }, new Size(460, 340));
    }

    [Fact]
    public void Heatmap()
    {
        if (!CanRun()) return;
        Snapshot.Verify("heatmap", () =>
        {
            var today = new DateTime(2026, 11, 30);
            var h = new OndaCalendarHeatmap { Today = today, ValueUnit = "sipariş" };
            var values = new List<KeyValuePair<DateTime, double>>();
            for (int i = 0; i < 371; i++)
            {
                var d = today.AddDays(-i);
                bool weekend = d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
                double v = weekend ? (i % 3) : 8 + (i * 37 % 29) + (d.Month == 11 ? 12 : 0);
                if (i % 23 == 5) v = 0;
                values.Add(new KeyValuePair<DateTime, double>(d, v));
            }
            h.SetValues(values);
            return h;
        }, new Size(860, 200));
    }

    [Fact]
    public void Signature()
    {
        if (!CanRun()) return;
        Snapshot.Verify("signature", () =>
        {
            var pad = new OndaSignaturePad { Caption = "Mehmet Demir • 30.11.2026 15:00" };
            var pts = new List<OndaInkPoint>();
            for (int i = 0; i <= 120; i++)
            {
                double u = i / 120.0, a = u * Math.PI * 6;
                pts.Add(new OndaInkPoint((float)(50 + u * 260 + Math.Sin(a) * 12), (float)(80 - Math.Sin(a * 0.5) * 28 + Math.Cos(a) * 8), (int)(u * 700 + Math.Sin(a) * 40)));
            }
            var line = new List<OndaInkPoint>();
            for (int i = 0; i <= 30; i++) line.Add(new OndaInkPoint(60 + i * 9, 120 - (float)Math.Sin(i / 30.0 * Math.PI) * 6, 800 + i * 12));
            pad.LoadStrokes(new[] { new OndaSignatureStroke(pts), new OndaSignatureStroke(line) }, 420, 170);
            return pad;
        }, new Size(420, 170));
    }

    [Fact]
    public void Address_picker()
    {
        if (!CanRun()) return;
        Snapshot.Verify("address", () =>
        {
            var p = new OndaAddressPicker { AddressLayout = OndaAddressLayout.Compact, Required = true };
            p.Value = new OndaAddress { Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay", AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420" };
            return p;
        }, new Size(520, 260));
    }
#endif
}
