using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Önizlemenin solundaki sayfa küçük resimleri şeridi: tıklayınca sayfaya gider, seçili sayfa vurgulanır.</summary>
internal sealed class PrintThumbStrip : PrintScrollSurface
{
    PrintLayout? _layout;
    int _selected, _hover = -1;
    readonly Dictionary<int, Bitmap> _cache = new();

    /// <summary>Bir küçük resme tıklanınca (0 tabanlı sayfa).</summary>
    public event EventHandler<int>? PageClicked;

    int ThumbW => Dpi(104);
    int ThumbH => _layout == null ? 0 : PrintPreviewMath.ThumbHeight(ThumbW, _layout.PageW, _layout.PageH);
    int LabelH => Dpi(26);
    int Pad => Dpi(16);
    int ItemH => ThumbH + LabelH + Pad;

    protected override string SurfaceName => OndaStrings.Current.PrintPreviewTitle;

    protected override float ContentHeight => _layout == null ? 0f : Pad + _layout.Count * ItemH;

    protected override float WheelStep => Dpi(70);

    /// <summary>Sayfalamayı yükler; küçük resimler yeniden üretilir.</summary>
    public void SetLayout(PrintLayout layout)
    {
        _layout = layout;
        ClearCache();
        _selected = MathX.Clamp(_selected, 0, Math.Max(0, layout.Count - 1));
        ClampScroll();
        Invalidate();
    }

    /// <summary>Seçili sayfa (0 tabanlı); şerit gerekirse kayarak onu gösterir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Selected
    {
        get => _selected;
        set
        {
            if (_layout == null) return;
            int v = MathX.Clamp(value, 0, Math.Max(0, _layout.Count - 1));
            if (v == _selected) return;
            _selected = v;
            EnsureSelectedVisible();
            Invalidate();
        }
    }

    void EnsureSelectedVisible()
    {
        if (_layout == null) return;
        float top = Pad + _selected * ItemH - Pad / 2f;
        SetScroll(PrintPreviewMath.EnsureVisible(TargetY, top, ItemH, Height), true);
    }

    void ClearCache()
    {
        foreach (var b in _cache.Values) b.Dispose();
        _cache.Clear();
    }

    Bitmap Thumb(int i)
    {
        if (!_cache.TryGetValue(i, out var bmp))
        {
            bmp = PrintRenderer.Thumbnail(_layout!, _layout!.Pages[i], ThumbW);
            _cache[i] = bmp;
        }
        return bmp;
    }

    protected override void OnDpiScaleChanged() => ClearCache();

    // ---------------- Fare ----------------

    int ItemAt(Point p)
    {
        if (_layout == null || p.X >= Width - Dpi(12)) return -1;
        float y = p.Y + ScrollY - Pad;
        if (y < 0) return -1;
        int i = (int)(y / ItemH);
        if (i >= _layout.Count) return -1;
        return y - i * ItemH <= ThumbH + LabelH ? i : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = DraggingBar ? -1 : ItemAt(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hover != -1) { _hover = -1; Cursor = Cursors.Default; Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left || DraggingBar) return;
        int i = ItemAt(e.Location);
        if (i >= 0) PageClicked?.Invoke(this, i);
    }

    protected override void OnScrolled() => Invalidate();

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var c = C;
        g.Clear(c.Surface);
        g.Smooth();
        if (_layout != null)
        {
            int x = (Width - Dpi(1) - ThumbW) / 2;
            for (int i = 0; i < _layout.Count; i++)
            {
                float top = Pad + i * ItemH - ScrollY;
                if (top + ItemH < 0 || top > Height) continue;
                var r = new Rectangle(x, (int)Math.Round(top), ThumbW, ThumbH);
                bool sel = i == _selected, hot = i == _hover;
                float radius = Dpi(3f);

                // hafif gölge
                Gfx.FillRound(g, Color.FromArgb(OndaTheme.Mode == OndaThemeMode.Dark ? 70 : 22, 0, 0, 0), new RectangleF(r.X, r.Y + Dpi(1.5f), r.Width, r.Height), radius);

                var state = g.Save();
                using (var clip = Gfx.Round(r, radius)) g.SetClip(clip, CombineMode.Intersect);
                g.DrawImage(Thumb(i), r);
                g.Restore(state);

                if (sel) Gfx.DrawRound(g, c.Primary, RectangleF.Inflate(r, Dpi(2), Dpi(2)), radius + Dpi(2), Dpi(2f));
                else Gfx.DrawRound(g, hot ? c.BorderStrong : ColorX.Alpha(c.Border, 255), r, radius, 1f);

                var lr = new Rectangle(r.X, r.Bottom + Dpi(3), r.Width, LabelH - Dpi(4));
                Gfx.Text(g, (i + 1).ToString(), sel ? OndaTheme.FontSemiboldSmall : OndaTheme.FontSmall, lr, sel ? ColorX.Readable(c.Primary) : c.TextMuted, Gfx.Center);
            }
        }
        PaintScrollbar(g);
        using var pen = new Pen(c.Border);
        g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ClearCache();
        base.Dispose(disposing);
    }
}
