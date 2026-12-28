using System.Runtime.InteropServices;

namespace Onda.Demo.Pages;

/// <summary>Nerede kalmıştım: iş bölününce son değiştirilen alana tek tuşla dönme (uydurma veri).</summary>
sealed class TrailPage : PageBase
{
    /// <summary>Sayfadaki sipariş.</summary>
    public sealed class Order
    {
        public string No { get; set; } = "";
    }

    readonly OndaButton _call = new() { Text = "Telefon geldi: müşteri kartını aç", Icon = "\uE717", Kind = OndaButtonKind.Primary, Width = 290 };
    readonly OndaButton _back = new() { Text = "Kaldığım yere dön", Icon = "\uE72B", Kind = OndaButtonKind.Secondary, Width = 190 };
    readonly OndaButton _list = new() { Text = "Son yerler", Icon = "\uE81C", Kind = OndaButtonKind.Secondary, Width = 130 };
    readonly OndaSwitch _values = new() { Text = "Değerleri göster", Checked = true, Width = 180 };

    readonly OndaCard _card = new() { Title = "Sipariş S-2417" };
    readonly OndaLookup _customer = new() { Label = "Müşteri", DisplayMember = "Name", ValueMember = "Code", PopupWidth = 460 };
    readonly OndaDatePicker _due = new() { Label = "Teslim tarihi", Value = DateTime.Today.AddDays(5) };
    readonly OndaTextBox _discount = new() { Label = "İndirim", Kind = OndaInputKind.Decimal, Suffix = "%", Text = "5" };
    readonly OndaTextBox _note = new() { Label = "Teslim notu" };
    readonly OndaSwitch _partial = new() { Text = "Kısmi teslimat olabilir" };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly OndaGrid _grid = new() { AllowEdit = true };
    int _caller = 3;

    public TrailPage() : base("Nerede kalmıştım", "Bir alanı değiştirin, sonra başka sayfaya ya da kayda geçin. Ctrl+Shift+Backspace sizi doğru kaydın doğru alanına geri götürür.")
    {
        _customer.Columns.Add(new OndaGridColumn("Name", "Müşteri", 260) { Fill = true });
        _customer.Columns.Add(new OndaGridColumn("City", "Şehir", 110));
        _customer.DataSource = DemoData.Customers;
        _customer.SelectedItem = DemoData.Customers[0];

        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 90) { ReadOnly = true });
        _grid.Columns.Add(new OndaGridColumn("Name", "Ürün", 220) { Fill = true, ReadOnly = true });
        _grid.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number));
        _grid.Columns.Add(new OndaGridColumn("Price", "Fiyat", 120, OndaColumnKind.Money));
        _grid.DataSource = DemoData.Products.Take(60).ToList();

        // Kart sipariş kaydını gösteriyor: listede "Sipariş S-2417 · Teslim notu" yazar
        OndaTrail.Register("Sipariş", (Order o) => o.No);
        OndaTrail.SetRecord(_card, new Order { No = "S-2417" });

        _call.Click += (_, _) => CustomerEditForm.OpenCard(DemoData.Customers[_caller++ % DemoData.Customers.Count].Code);
        _back.Click += (_, _) => OndaTrail.GoBack();
        _list.Click += (_, _) => OndaTrail.ShowList();
        _values.CheckedChanged += (_, _) => OndaTrail.ShowValues = _values.Checked;
        _hint.Text = "Ctrl+Shift basılı kalırsa liste açılır: her Backspace bir alta iner, bırakınca gider  ·  Bu demodaki bütün sayfalarda çalışır";
        Controls.AddRange(new Control[] { _call, _back, _list, _values, _hint, _card, _grid });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int x = r.X;
        foreach (var b in new Control[] { _call, _back, _list }) { b.Location = new Point(x, r.Y); x += b.Width + 10; }
        _values.Location = new Point(x + 8, r.Y + (_call.Height - _values.Height) / 2);
        _hint.Location = new Point(r.X, r.Y + 50);
        int top = r.Y + 84, cw = Math.Min(460, r.Width * 2 / 5);
        _card.SetBounds(r.X, top, cw, 400);
        _card.Height = Math.Min(r.Bottom - top, Rows(_card, Row(_customer), Row(_due, _discount), Row(_note), Row(_partial)) + 10);
        _grid.SetBounds(r.X + cw + Gap, top, r.Width - cw - Gap, r.Bottom - top);
    }

    // ---------------- Ekran turu ----------------

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    /// <summary>Ekran turu: gerçek tuş iletileriyle birkaç alanı değiştirir (yalnız kullanıcının değiştirdikleri izlenir).</summary>
    public async Task DemoEdit()
    {
        OndaTrail.Clear();
        // her turda aynı değerlerden başla
        _discount.Text = "5"; _note.Text = ""; _partial.Checked = false; DemoData.Customers[3].DueDays = 30;
        ((Product)_grid.VisibleRows[4]).Price = 177.46m;
        SelectText(_discount);
        await Keyboard("12");
        _grid.Focus(); _grid.SelectedIndex = 4;
        await Keyboard(Keys.Home, Keys.Right, Keys.Right, Keys.Right);
        await Keyboard("184,50");
        await Keyboard(Keys.Enter);
        _note.FocusInput();
        await Keyboard("Depo girişi arka sokaktan");
        using (var t = new System.Windows.Forms.Timer { Interval = 700 })
        {
            // telefon: müşteri kartı açılır, bir alan değişir, kaydedilir
            t.Tick += async (_, _) =>
            {
                t.Stop();
                if (Application.OpenForms.OfType<CustomerEditForm>().FirstOrDefault() is { } f) await f.DemoCall();
            };
            t.Start();
            CustomerEditForm.OpenCard(DemoData.Customers[3].Code);
        }
        await Task.Delay(200);
        _partial.Focus();
        await Keyboard(Keys.Space);
        await Task.Delay(300);
        _customer.FocusInput();
    }

    internal static void SelectText(OndaTextBox box)
    {
        box.FocusInput();
        box.Controls.OfType<TextBox>().First().SelectAll();
    }

    internal static async Task Keyboard(string text)
    {
        // ilk harf hücre düzenlemesini başlatıp odağı kutuya taşıyabilir: her harfte odağa yeniden bakılır
        foreach (char c in text)
        {
            PostMessage(Target(), 0x102, (IntPtr)c, IntPtr.Zero);
            await Task.Delay(15);
        }
        await Task.Delay(100);
    }

    internal static async Task Keyboard(params Keys[] keys)
    {
        foreach (var k in keys)
        {
            PostMessage(Target(), 0x100, (IntPtr)(int)k, IntPtr.Zero);
            PostMessage(Target(), 0x101, (IntPtr)(int)k, IntPtr.Zero);
            await Task.Delay(60);
        }
    }

    [DllImport("user32.dll")] static extern IntPtr GetFocus();
    static IntPtr Target() => GetFocus();
}
