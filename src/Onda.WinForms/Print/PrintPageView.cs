using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Önizlemedeki yakınlaştırma kipi.</summary>
internal enum PrintZoomMode { FitPage, FitWidth, Actual, Custom }

/// <summary>
/// Sayfaları gri zemin üzerinde gölgeli beyaz kâğıtlar olarak alt alta çizer. Sayfa kâğıdı temadan bağımsız beyazdır.
/// Dikey ve yatay kaydırma, Ctrl + tekerlek yakınlaştırma, sürükleyerek gezdirme.
/// </summary>
internal sealed class PrintPageView : PrintScrollSurface
{
    PrintLayout? _layout;
    float _z = 1f;                 // piksel / mm
    float _scrollX, _targetX;
    PrintZoomMode _mode = PrintZoomMode.FitPage;
    int _current;
    int _navPage = -1;             // programla gidilen sayfa (kullanıcı kaydırana kadar geçerli sayfa odur)
    float[] _tops = Array.Empty<float>();
    float _pageHpx, _pageWpx;
    bool _panning;
    Point _panFrom;
    float _panScrollX, _panScrollY;

    /// <summary>Geçerli sayfa değişince.</summary>
    public event EventHandler? CurrentPageChanged;

    /// <summary>Yakınlaştırma değişince.</summary>
    public event EventHandler? ZoomChanged;

    public PrintPageView()
    {
        Cursor = Cursors.Default;
    }

    // Boşluk ve sayfa arası eşit: "sayfaya sığdır"da alttaki sonraki sayfanın ucu görünmez
    float Pad => Dpi(22);
    float Gap => Dpi(22);

    /// <summary>Geçerli sayfa (0 tabanlı); sayfa yoksa -1.</summary>
    public int CurrentPage => _layout == null || _layout.Count == 0 ? -1 : _current;

    /// <summary>Sayfa sayısı.</summary>
    public int PageCount => _layout?.Count ?? 0;

    /// <summary>Yakınlaştırma kipi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PrintZoomMode ZoomMode
    {
        get => _mode;
        set { _mode = value; ApplyMode(true); }
    }

    /// <summary>Gösterilen yakınlaştırma yüzdesi (gerçek boyut 100).</summary>
    public int ZoomPercent => PrintPreviewMath.Percent(_z, DeviceDpi);

    protected override string SurfaceName => OndaStrings.Current.PrintPreviewTitle;

    protected override float ContentHeight => _layout == null ? 0f : PrintPreviewMath.ContentHeight(Heights(), Pad, Gap);

    float[] Heights()
    {
        int n = _layout?.Count ?? 0;
        var h = new float[n];
        for (int i = 0; i < n; i++) h[i] = _pageHpx;
        return h;
    }

    float ContentWidth => _pageWpx + Pad * 2;
    float MaxScrollX => Math.Max(0f, ContentWidth - Width);

    // ---------------- Yerleşim ----------------

    /// <summary>Yeni sayfalama yükler; geçerli sayfa korunur.</summary>
    public void SetLayout(PrintLayout layout)
    {
        int keep = _current;
        _layout = layout;
        _current = MathX.Clamp(keep, 0, Math.Max(0, layout.Count - 1));
        ApplyMode(false);
        GoToPage(_current, false);
        Invalidate();
    }

    void Recalc()
    {
        if (_layout == null) { _tops = Array.Empty<float>(); _pageHpx = _pageWpx = 0; return; }
        _pageWpx = _layout.PageW * _z;
        _pageHpx = _layout.PageH * _z;
        _tops = PrintPreviewMath.PageTops(Heights(), Pad, Gap);
    }

    float ModeZoom() => _mode switch
    {
        PrintZoomMode.FitPage => PrintPreviewMath.FitPage(Width, Height, _layout!.PageW, _layout.PageH, Pad),
        PrintZoomMode.FitWidth => PrintPreviewMath.FitWidth(Width, _layout!.PageW, Pad),
        PrintZoomMode.Actual => PrintPreviewMath.ActualPxPerMm(DeviceDpi),
        _ => _z,
    };

    /// <summary>Kipe göre yakınlaştırmayı yeniden hesaplar; sayfa konumunu korur.</summary>
    void ApplyMode(bool raise)
    {
        if (_layout == null || Width <= 0 || Height <= 0) { Recalc(); return; }
        float z = _mode == PrintZoomMode.Custom ? _z : ModeZoom();
        SetZoom(z, Height / 2f, raise);
        if (_mode == PrintZoomMode.FitPage) GoToPage(_current, false);
    }

    /// <summary>Yakınlaştırmayı değiştirir; <paramref name="anchorY"/> görünümdeki satırın içeriği yerinde kalır.</summary>
    void SetZoom(float z, float anchorY, bool raise)
    {
        if (_layout == null) return;
        int page = MathX.Clamp(_current, 0, Math.Max(0, _layout.Count - 1));
        float oldPh = _pageHpx;
        float frac = oldPh > 0f && _tops.Length > page ? (ScrollY + anchorY - _tops[page]) / oldPh : 0f;
        bool changed = Math.Abs(z - _z) > 0.0001f;
        _z = z;
        Recalc();
        float y = _tops.Length > page ? _tops[page] + frac * _pageHpx - anchorY : 0f;
        TargetY = ScrollY = MathX.Clamp(y, 0f, MaxScroll);
        _targetX = _scrollX = MathX.Clamp(_scrollX, 0f, MaxScrollX);
        Invalidate();
        if (changed && raise) ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_layout != null && Width > 0 && Height > 0) ApplyMode(true);
    }

    protected override void OnDpiScaleChanged() { if (_layout != null) ApplyMode(true); }

    // ---------------- Gezinme ----------------

    /// <summary>Sayfaya gider (0 tabanlı).</summary>
    public void GoToPage(int page, bool smooth = true)
    {
        if (_layout == null || _layout.Count == 0) return;
        page = MathX.Clamp(page, 0, _layout.Count - 1);
        _navPage = page;
        SetCurrent(page);
        SetScroll(PrintPreviewMath.ScrollForPage(_tops, page, Pad, ContentHeight, Height), smooth);
    }

    /// <summary>Sonraki sayfaya geçer.</summary>
    public void NextPage() => GoToPage(_current + 1);

    /// <summary>Önceki sayfaya döner.</summary>
    public void PrevPage() => GoToPage(_current - 1);

    /// <summary>İlk sayfaya gider.</summary>
    public void FirstPage() => GoToPage(0);

    /// <summary>Son sayfaya gider.</summary>
    public void LastPage() => GoToPage(PageCount - 1);

    void SetCurrent(int page)
    {
        if (page == _current) return;
        _current = page;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnUserScroll() => _navPage = -1;

    protected override void OnScrolled()
    {
        if (_layout == null || _layout.Count == 0 || _navPage >= 0) return;
        int p = PrintPreviewMath.CurrentPage(_tops, Heights(), ScrollY, Height);
        if (p >= 0) SetCurrent(p);
    }

    void ScrollXTo(float x)
    {
        _targetX = _scrollX = MathX.Clamp(x, 0f, MaxScrollX);
        Invalidate();
    }

    // ---------------- Fare / klavye ----------------

    protected override bool HandleWheel(MouseEventArgs e)
    {
        var mods = ModifierKeys;
        if ((mods & Keys.Control) != 0 && _layout != null)
        {
            OnUserScroll();
            _mode = PrintZoomMode.Custom;
            SetZoom(PrintPreviewMath.WheelZoom(_z, e.Delta, DeviceDpi), e.Y, true);
            return true;
        }
        if ((mods & Keys.Shift) != 0)
        {
            ScrollXTo(_scrollX - e.Delta / 120f * WheelStep);
            return true;
        }
        return false;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && !DraggingBar && (MaxScroll > 0 || MaxScrollX > 0))
        {
            _panning = true; _panFrom = e.Location; _panScrollX = _scrollX; _panScrollY = ScrollY;
            Cursor = Cursors.SizeAll;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_panning) return;
        OnUserScroll();
        SetScroll(_panScrollY - (e.Y - _panFrom.Y), false);
        ScrollXTo(_panScrollX - (e.X - _panFrom.X));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_panning) { _panning = false; Cursor = Cursors.Default; }
        base.OnMouseUp(e);
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Up or Keys.Down or Keys.Left or Keys.Right || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        float step = Dpi(70);
        switch (e.KeyCode)
        {
            case Keys.Down: OnUserScroll(); SetScroll(TargetY + step, true); e.Handled = true; break;
            case Keys.Up: OnUserScroll(); SetScroll(TargetY - step, true); e.Handled = true; break;
            case Keys.Right: ScrollXTo(_scrollX + step); e.Handled = true; break;
            case Keys.Left: ScrollXTo(_scrollX - step); e.Handled = true; break;
        }
    }

    // ---------------- Çizim ----------------

    Color Backdrop => OndaTheme.Mode == OndaThemeMode.Dark ? ColorX.Blend(C.Background, Color.Black, 0.38f) : ColorX.Blend(C.Background, C.Text, 0.11f);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Backdrop);
        if (_layout == null || _layout.Count == 0) return;

        float x0 = ContentWidth <= Width ? (Width - _pageWpx) / 2f : Pad - _scrollX;
        var vis = new RectangleF(0, ScrollY, Width, Height);
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        for (int i = 0; i < _layout.Count; i++)
        {
            float top = _tops[i];
            if (top + _pageHpx < vis.Top - 4 || top > vis.Bottom + 4) continue;
            var r = new Rectangle((int)Math.Round(x0), (int)Math.Round(top - ScrollY), Math.Max(1, (int)Math.Round(_pageWpx)), Math.Max(1, (int)Math.Round(_pageHpx)));

            // yumuşak gölge
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int k = 6; k >= 1; k--)
            {
                var sr = new RectangleF(r.X - k * 0.6f * DpiScale, r.Y - k * 0.2f * DpiScale + Dpi(2), r.Width + k * 1.2f * DpiScale, r.Height + k * 1.4f * DpiScale);
                Gfx.FillRound(g, Color.FromArgb((dark ? 34 : 15) / 2 + 2, 0, 0, 0), sr, Dpi(2f) + k);
            }
            g.SmoothingMode = SmoothingMode.None;
            using (var paper = new SolidBrush(Color.White)) g.FillRectangle(paper, r);

            // sayfa içeriği: koordinat birimi milimetre
            var state = g.Save();
            g.SetClip(r);
            PrintRenderer.UseMillimeters(g, _z);
            g.TranslateTransform(r.X / _z, r.Y / _z);
            PrintRenderer.Draw(g, _layout.Pages[i]);
            g.Restore(state);
            g.ResetTransform();
            g.PageUnit = GraphicsUnit.Pixel;
            g.PageScale = 1f;
            g.ResetClip();

            using var pen = new Pen(Color.FromArgb(dark ? 60 : 38, 0, 0, 0));
            g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        g.Smooth();
        PaintScrollbar(g);
        if (_scrollX >= 0 && MaxScrollX > 0)
        {
            float tw = Math.Max(Dpi(30), Width * (Width / ContentWidth));
            float tx = (Width - tw - Dpi(8)) * (_scrollX / MaxScrollX) + Dpi(4);
            Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, 90), new RectangleF(tx, Height - Dpi(8), tw, Dpi(4)), Dpi(2f));
        }
        if (ShowFocusRing)
            Gfx.DrawRound(g, ColorX.Alpha(C.Primary, 150), new RectangleF(1, 1, Width - 2, Height - 2), Dpi(2f), 2f);
    }
}
