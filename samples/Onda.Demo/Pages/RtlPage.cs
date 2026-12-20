namespace Onda.Demo.Pages;

/// <summary>Sağdan sola (RTL): Arapça örnek metinlerle form, onay kutuları, grid ve sekmeler; anahtarla yön değişir.</summary>
sealed class RtlPage : PageBase
{
    sealed record Customer(string Code, string Name, string City, decimal Balance);

    readonly OndaSwitch _rtl = new() { Text = "Sağdan sola (RTL)", Checked = true, Width = 220 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "RightToLeft = Yes: düzen, metin hizası, ikonlar, açılır düğmeler, kolonlar ve kaydırma çubuğu yansır." };
    readonly OndaCard _form = new() { Title = "نموذج العميل", Icon = "" };
    readonly OndaCard _data = new() { Title = "العملاء", Icon = "" };
    readonly OndaTextBox _name = new() { Label = "اسم العميل", Required = true, Icon = "", Text = "شركة النور للتجارة", Placeholder = "أدخل الاسم" };
    readonly OndaTextBox _phone = new() { Label = "رقم الهاتف", ShowClearButton = true, Text = "0501234567", HelperText = "مثال: 05xx xxx xx xx" };
    readonly OndaComboBox _city = new() { Label = "المدينة" };
    readonly OndaDatePicker _date = new() { Label = "تاريخ التسجيل", Value = new DateTime(2026, 3, 15) };
    readonly OndaNumericUpDown _limit = new() { Label = "حد الائتمان", Suffix = "ر.س", Minimum = 0, Maximum = 100000, Increment = 500, DecimalPlaces = 0 };
    readonly OndaTextBox _notes = new() { Label = "ملاحظات", Multiline = true, MinLines = 3, MaxLength = 120, ShowCounter = true, Placeholder = "اكتب ملاحظة قصيرة" };
    readonly OndaCheckBox _vip = new() { Text = "عميل مميز", Checked = true };
    readonly OndaCheckBox _tax = new() { Text = "خاضع لضريبة القيمة المضافة" };
    readonly OndaSwitch _active = new() { Text = "الحساب نشط", Checked = true };
    readonly OndaButton _save = new() { Text = "حفظ", Icon = "", Width = 120 };
    readonly OndaButton _cancel = new() { Text = "إلغاء", Kind = OndaButtonKind.Secondary, Width = 110 };
    readonly OndaTabs _tabs = new();
    readonly OndaGrid _grid = new() { ShowFooter = true };

    public RtlPage() : base("Sağdan sola", "Arapça, İbranice, Farsça gibi sağdan sola yazılan diller için RightToLeft desteği. Anahtarla yönü değiştirin.")
    {
        foreach (var c in new[] { "الرياض", "جدة", "مكة المكرمة", "المدينة المنورة", "الدمام", "تبوك" }) _city.Items.Add(c);
        _city.SelectedItem = "جدة";
        _limit.Value = 25000;

        _grid.Columns.Add(new OndaGridColumn("Code", "الرمز", 80));
        _grid.Columns.Add(new OndaGridColumn("Name", "اسم العميل", 200) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("City", "المدينة", 120));
        _grid.Columns.Add(new OndaGridColumn("Balance", "الرصيد", 120, OndaColumnKind.Money) { ShowTotal = true });
        _grid.DataSource = new List<Customer>
        {
            new("C-001", "شركة النور للتجارة", "جدة", 18450.5m),
            new("C-002", "مؤسسة الأمل للمقاولات", "الرياض", 129042.36m),
            new("C-003", "متجر السلام", "الدمام", -3743.51m),
            new("C-004", "مصنع الخليج للأغذية", "تبوك", 238093.35m),
            new("C-005", "مكتبة المعرفة", "مكة المكرمة", 1009.54m),
            new("C-006", "شركة الواحة للنقل", "المدينة المنورة", 9500m),
        };

        foreach (var t in new[] { "العملاء", "الفواتير", "التقارير" }) _tabs.TabPages.Add(new OndaTabPage(t));
        _tabs.TabPages[0].Icon = "";
        _tabs.TabPages[1].Icon = "";
        _tabs.TabPages[1].Badge = "3";
        _tabs.TabPages[2].Icon = "";

        _form.Controls.AddRange(new Control[] { _name, _phone, _city, _date, _limit, _notes, _vip, _tax, _active, _save, _cancel });
        _data.Controls.AddRange(new Control[] { _tabs, _grid });
        Controls.AddRange(new Control[] { _rtl, _hint, _form, _data });

        _save.Click += (_, _) => { if (_name.ValidateInput()) OndaToast.Success("تم الحفظ بنجاح"); };
        _cancel.Click += (_, _) => { _name.Clear(); _phone.Clear(); };
        _rtl.CheckedChanged += (_, _) => { Direction(); Relayout(); };
        Direction();
    }

    // Yön tek yerden verilir: kart ve içindekiler RightToLeft'i ebeveynden alır.
    void Direction()
    {
        var d = _rtl.Checked ? RightToLeft.Yes : RightToLeft.No;
        _form.RightToLeft = d;
        _data.RightToLeft = d;
        _hint.Text = _rtl.Checked
            ? "RightToLeft = Yes: düzen, metin hizası, ikonlar, açılır düğmeler, kolonlar ve kaydırma çubuğu yansır."
            : "RightToLeft = No: soldan sağa (varsayılan).";
    }

    protected override void LayoutPage(Rectangle r)
    {
        _rtl.SetBounds(r.X, r.Y - 6, 220, 28);
        _hint.Location = new Point(r.X + 232, r.Y - 2);

        int top = r.Y + 36, h = Math.Max(300, r.Height - 36);
        int formW = Math.Max(420, Math.Min(520, r.Width / 2 - 10));
        int dataW = r.Width - formW - Gap;
        // Düzen kartı sırası: RTL'de form sağda, veri solda (sayfa yerleşimi elle yansıtılır; kart içi yansıma kontrollerdedir)
        bool rtl = _rtl.Checked;
        _form.SetBounds(rtl ? r.Right - formW : r.X, top, formW, h);
        _data.SetBounds(rtl ? r.X : r.Right - dataW, top, dataW, h);

        LayoutForm(formW, h);
        _tabs.SetBounds(1, _data.ContentTop, _data.Width - 2, 44);
        _grid.SetBounds(12, _data.ContentTop + 52, _data.Width - 24, _data.Height - _data.ContentTop - 52 - 12);
    }

    // Kart içinde kontrolleri soldan sağa hesaplayıp RTL'de yansıtır (WinForms konumları kendiliğinden yansıtmaz).
    void LayoutForm(int w, int h)
    {
        int inner = w - 36, col = (inner - 14) / 2, y = _form.ContentTop + 4;
        bool rtl = _rtl.Checked;
        int X(int x, int width) => rtl ? w - x - width : x;
        void Put(Control c, int x, int yy, int width, int? height = null) => c.SetBounds(X(x, width), yy, width, height ?? c.Height);

        Put(_name, 18, y, col); Put(_phone, 18 + col + 14, y, col);
        y += _name.Height + 6;
        Put(_city, 18, y, col); Put(_date, 18 + col + 14, y, col);
        y += _city.Height + 6;
        Put(_limit, 18, y, col);
        Put(_vip, 18 + col + 14, y + 6, col, 26); Put(_tax, 18 + col + 14, y + 34, col, 26);
        y += _limit.Height + 6;
        int notesH = Math.Max(100, h - y - 120);
        Put(_notes, 18, y, inner, notesH);
        y += notesH + 12;
        Put(_active, 18, y, 200, 28);
        y += 38;
        Put(_save, 18, y, 120, 36); Put(_cancel, 18 + 130, y, 110, 36);
    }
}
