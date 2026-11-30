using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;

namespace Onda.Demo.Pages;

/// <summary>İmza alanı: teslim tutanağı; hıza göre kalınlaşan kalem, PNG / SVG çıktısı ve veritabanı metni.</summary>
sealed class SignaturePage : PageBase
{
    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    readonly OndaCard _form = new() { Title = "Teslim tutanağı", Icon = "" };
    readonly OndaCard _out = new() { Title = "Çıktı", Icon = "" };

    readonly OndaTextBox _receiver = new() { Label = "Teslim alan", Placeholder = "Ad Soyad", Required = true, Text = "Mehmet Demir" };
    readonly OndaDatePicker _date = new() { Label = "Teslim tarihi", Value = DateTime.Today };
    readonly OndaLabel _padLabel = new() { Style = OndaLabelStyle.Caption, Text = "Teslim alanın imzası" };
    readonly OndaSignaturePad _pad = new() { Required = true, Height = 176 };

    /// <summary>Ekran turu (--tour) için örnek imza çizer: el yazısı benzeri iki vuruş.</summary>
    internal void DemoSign()
    {
        static OndaSignatureStroke Curve(Func<double, PointF> f, int n, int t0)
        {
            var pts = new List<OndaInkPoint>();
            for (int i = 0; i <= n; i++)
            {
                double u = (double)i / n;
                var p = f(u);
                // hız değişsin diye zaman eşit aralıklı değil: ortada hızlı, uçlarda yavaş
                int t = t0 + (int)(600 * (u - Math.Sin(2 * Math.PI * u) / (2 * Math.PI)));
                pts.Add(new OndaInkPoint(p.X, p.Y, t));
            }
            return new OndaSignatureStroke(pts);
        }
        var first = Curve(u =>
        {
            double a = u * Math.PI * 7;
            return new PointF((float)(60 + u * 230 + Math.Sin(a) * 14), (float)(95 - Math.Sin(a * 0.5 + 0.4) * 34 * (1 - u * 0.4) + Math.Cos(a) * 9));
        }, 160, 0);
        var second = Curve(u =>
        {
            double a = u * Math.PI * 2.2;
            return new PointF((float)(300 + u * 120), (float)(72 + Math.Sin(a) * 22 + u * 20));
        }, 60, 900);
        var underline = Curve(u => new PointF((float)(70 + u * 330), (float)(128 - Math.Sin(u * Math.PI) * 8)), 40, 1500);
        _pad.LoadStrokes(new[] { first, second, underline }, 470, 176);
    }
    readonly OndaLabel _penLabel = new() { Style = OndaLabelStyle.Caption, Text = "Kalem kalınlığı" };
    readonly OndaLabel _colorLabel = new() { Style = OndaLabelStyle.Caption, Text = "Kalem rengi" };
    readonly OndaSegmented _penWidth = new() { Items = new[] { "İnce", "Orta", "Kalın" }, SelectedIndex = 1 };
    readonly OndaSegmented _penColor = new() { Items = new[] { "Tema", "Lacivert", "Siyah", "Mavi" }, SelectedIndex = 0 };
    readonly OndaButton _confirm = new() { Text = "Onayla", Kind = OndaButtonKind.Primary, Icon = "", Size = new Size(130, 38) };
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Muted, Text = "İmza bekleniyor" };

    readonly OndaLabel _outHint = new() { Style = OndaLabelStyle.Muted, Text = "Dışa aktarılan PNG: saydam, imzaya kırpılmış ve ortalanmış. Belgeye olduğu gibi yerleştirilir." };
    readonly PaperBox _paper = new() { Height = 150 };
    readonly OndaLabel _dbSize = new() { Style = OndaLabelStyle.Title, Text = "Veritabanında 0 KB" };
    readonly OndaLabel _dbInfo = new() { Style = OndaLabelStyle.Muted, Text = "Henüz imza yok" };
    readonly OndaButton _copySvg = new() { Text = "SVG kopyala", Kind = OndaButtonKind.Secondary, Icon = "", Size = new Size(140, 38) };
    readonly OndaButton _savePng = new() { Text = "PNG kaydet", Kind = OndaButtonKind.Secondary, Icon = "", Size = new Size(140, 38) };

    public SignaturePage() : base("İmza alanı", "Teslim fişi, servis formu ve sözleşme onayı için: hıza göre kalınlaşan yumuşak kalem; PNG, SVG ve veritabanı metni olarak dışa aktarılır.")
    {
        foreach (var c in new Control[] { _receiver, _date, _padLabel, _pad, _penLabel, _penWidth, _colorLabel, _penColor, _confirm, _status })
            _form.Controls.Add(c);
        foreach (var c in new Control[] { _outHint, _paper, _dbSize, _dbInfo, _copySvg, _savePng })
            _out.Controls.Add(c);
        Controls.Add(_form);
        Controls.Add(_out);

        _receiver.TextChanged += (_, _) => UpdateCaption();
        _date.ValueChanged += (_, _) => UpdateCaption();
        _pad.SignatureChanged += (_, _) => { UpdateCaption(); UpdateOutput(); if (!_pad.IsEmpty) SetStatus("İmza alındı, onaylayabilirsiniz", OndaTheme.Colors.TextMuted); else SetStatus("İmza bekleniyor", OndaTheme.Colors.TextMuted); };
        _paper.SizeChanged += (_, _) => UpdateOutput();

        _penWidth.SelectedIndexChanged += (_, _) =>
        {
            (float min, float max) = _penWidth.SelectedIndex switch { 0 => (0.8f, 2.4f), 2 => (1.8f, 5f), _ => (1.1f, 3.4f) };
            _pad.MinPenWidth = 0.3f;
            _pad.MaxPenWidth = max;
            _pad.MinPenWidth = min;
        };
        _penColor.SelectedIndexChanged += (_, _) =>
        {
            Color pen = _penColor.SelectedIndex switch
            {
                1 => Color.FromArgb(20, 30, 70),
                2 => Color.FromArgb(22, 22, 26),
                3 => Color.FromArgb(30, 90, 200),
                _ => Color.Empty,
            };
            _pad.PenColor = pen;
            _pad.ExportPenColor = pen;   // boşsa varsayılan koyu lacivert
            UpdateOutput();
        };

        _confirm.Click += (_, _) => Confirm();
        _copySvg.Click += (_, _) => CopySvg();
        _savePng.Click += (_, _) => SavePng();

        UpdateCaption();
        UpdateOutput();
    }

    void SetStatus(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    void UpdateCaption()
    {
        string name = _receiver.Text.Trim();
        var d = _date.Value ?? DateTime.Today;
        _pad.Caption = name.Length > 0 ? $"{name} • {d:dd.MM.yyyy} {DateTime.Now:HH:mm}" : $"{d:dd.MM.yyyy} {DateTime.Now:HH:mm}";
    }

    void Confirm()
    {
        if (!OndaValidate.All(_form))
        {
            SetStatus(_pad.HasError ? "Önce imzalayın" : "Eksik alan var", OndaTheme.Colors.Danger);
            return;
        }
        UpdateCaption();
        SetStatus($"Tutanak onaylandı • {DateTime.Now:HH:mm}", OndaTheme.Colors.Success);
        OndaToast.Success("Teslim tutanağı onaylandı.");
    }

    void UpdateOutput()
    {
        string data = _pad.ToData();
        int points = _pad.Strokes.Sum(s => s.Points.Count);
        double kb = Encoding.UTF8.GetByteCount(data) / 1024.0;
        _dbSize.Text = $"Veritabanında {kb.ToString("0.0", Tr)} KB";
        _dbInfo.Text = _pad.IsEmpty ? "Henüz imza yok" : $"{_pad.Strokes.Count} vuruş • {points} nokta • {data.Length.ToString("N0", Tr)} karakter";
        _copySvg.Enabled = _savePng.Enabled = !_pad.IsEmpty;

        var inner = _paper.ClientSize;
        if (inner.Width > 40 && inner.Height > 40 && !_pad.IsEmpty)
            _paper.SetImage(_pad.ToImage(inner.Width - 24, inner.Height - 24, transparent: true, trim: true));
        else
            _paper.SetImage(null);
    }

    void CopySvg()
    {
        try
        {
            Clipboard.SetText(_pad.ToSvg());
            OndaToast.Success("SVG panoya kopyalandı.");
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            OndaToast.Show("Pano şu an kullanılamıyor.", OndaMessageKind.Warning);
        }
    }

    void SavePng()
    {
        using var dlg = new SaveFileDialog { Filter = "PNG görseli|*.png", FileName = "imza.png", Title = "İmzayı kaydet" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        _pad.SavePng(dlg.FileName, 800, 320);
        OndaToast.Success("İmza kaydedildi.");
    }

    protected override void LayoutPage(Rectangle r)
    {
        bool wide = r.Width >= 880;
        int leftW = wide ? Math.Min(680, r.Width - Gap - 360) : r.Width;
        _form.SetBounds(r.X, r.Y, leftW, 10);
        _form.Height = LayoutForm();
        if (wide) _out.SetBounds(r.X + leftW + Gap, r.Y, r.Width - leftW - Gap, 10);
        else _out.SetBounds(r.X, _form.Bottom + Gap, r.Width, 10);
        _out.Height = LayoutOut();
        if (wide) _out.Height = Math.Max(_out.Height, _form.Height);
    }

    int LayoutForm()
    {
        int inner = _form.Width - 36, y = _form.ContentTop;
        int nameW = (int)(inner * 0.58), dateW = inner - nameW - 14;
        _receiver.SetBounds(18, y, nameW, _receiver.Height);
        _date.SetBounds(18 + nameW + 14, y, dateW, _date.Height);
        y += Math.Max(_receiver.Height, _date.Height) + 4;

        _padLabel.Location = new Point(18, y);
        y += 24;
        _pad.SetBounds(18, y, inner, 176);
        y += 176 + 14;

        int col = (inner - 14) / 2;
        _penLabel.Location = new Point(18, y);
        _colorLabel.Location = new Point(18 + col + 14, y);
        y += 22;
        _penWidth.SetBounds(18, y, col, 38);
        _penColor.SetBounds(18 + col + 14, y, col, 38);
        y += 38 + 18;

        _confirm.Location = new Point(18, y);
        _status.Location = new Point(18 + _confirm.Width + 14, y + (_confirm.Height - _status.Height) / 2);
        return y + _confirm.Height + 18;
    }

    int LayoutOut()
    {
        int inner = _out.Width - 36, y = _out.ContentTop;
        _outHint.MaximumSize = new Size(inner, 0);
        _outHint.Location = new Point(18, y - 4);
        y += _outHint.Height + 10;
        _paper.SetBounds(18, y, inner, 150);
        y += 150 + 14;
        _dbSize.Location = new Point(18, y);
        y += _dbSize.Height + 2;
        _dbInfo.MaximumSize = new Size(inner, 0);
        _dbInfo.Location = new Point(18, y);
        y += _dbInfo.Height + 14;
        _copySvg.Location = new Point(18, y);
        _savePng.Location = new Point(18 + _copySvg.Width + 10, y);
        return y + _copySvg.Height + 18;
    }

    /// <summary>Belge sayfasını andıran beyaz alan: dışa aktarılan saydam PNG olduğu gibi üstüne konur.</summary>
    sealed class PaperBox : Control
    {
        Bitmap? _img;

        public PaperBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public void SetImage(Bitmap? bmp)
        {
            _img?.Dispose();
            _img = bmp;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _img?.Dispose(); _img = null; }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor.A == 255 ? Parent.BackColor : OndaTheme.Colors.Surface);
            g.Smooth();
            var box = new RectangleF(0, 0, Width, Height);
            float rad = 8f;
            Gfx.FillRound(g, Color.White, box, rad);
            Gfx.DrawRound(g, OndaTheme.Colors.Border, box, rad);
            if (_img != null)
            {
                g.PixelOffsetMode = PixelOffsetMode.None;
                g.DrawImageUnscaled(_img, (Width - _img.Width) / 2, (Height - _img.Height) / 2);
            }
            else
            {
                Gfx.Text(g, "İmza yok", OndaTheme.Font, new Rectangle(0, 0, Width, Height), Color.FromArgb(150, 154, 168), Gfx.Center);
            }
        }
    }
}
