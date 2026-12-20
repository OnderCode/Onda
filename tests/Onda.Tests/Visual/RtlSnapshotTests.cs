using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Sağdan sola (RTL) görünüm: giriş, onay kutusu, anahtar, düğme, sekme ve grid yansıtılmış çizilir.</summary>
[Collection("Motion")]
public class RtlSnapshotTests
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
        public decimal Balance { get; set; }
    }

    [Fact]
    public void Rtl_form()
    {
        if (!CanRun()) return;
        Snapshot.Verify("rtl-form", () =>
        {
            var p = new OndaPanel { RightToLeft = RightToLeft.Yes };
            var name = new OndaTextBox { Label = "اسم العميل", Required = true, Icon = "", Width = 320, Text = "شركة النور للتجارة", Location = new Point(16, 12) };
            var phone = new OndaTextBox { Label = "رقم الهاتف", Width = 320, Placeholder = "05xx xxx xx xx", ShowClearButton = true, Text = "0501234567", Location = new Point(16, 84) };
            var cb = new OndaCheckBox { Text = "عميل مميز", Checked = true, Location = new Point(16, 156) };
            var sw = new OndaSwitch { Text = "نشط", Checked = true, Location = new Point(16, 188) };
            var btn = new OndaButton { Text = "حفظ", Icon = "", Location = new Point(16, 224), Kind = OndaButtonKind.Primary };
            var cancel = new OndaButton { Text = "إلغاء", Kind = OndaButtonKind.Secondary, Location = new Point(110, 224) };
            var grid = new OndaGrid { ShowFooter = false, Location = new Point(360, 12), Size = new Size(380, 200) };
            grid.Columns.Add(new OndaGridColumn("Code", "الرمز", 70));
            grid.Columns.Add(new OndaGridColumn("Name", "الاسم", 150));
            grid.Columns.Add(new OndaGridColumn("Balance", "الرصيد", 100, OndaColumnKind.Money));
            grid.DataSource = new List<Row>
            {
                new() { Code = "A1", Name = "شركة النور", Balance = 1250.5m },
                new() { Code = "B2", Name = "مؤسسة الأمل", Balance = 980m },
                new() { Code = "C3", Name = "متجر السلام", Balance = 45.25m },
            };
            var tabs = new OndaTabs { Location = new Point(360, 226), Size = new Size(380, 84) };
            foreach (var t in new[] { "العملاء", "الفواتير", "التقارير" }) tabs.TabPages.Add(new OndaTabPage(t));
            p.Controls.AddRange(new Control[] { name, phone, cb, sw, btn, cancel, grid, tabs });
            return p;
        }, new Size(760, 330));
    }
#endif
}
