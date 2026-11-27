using System.ComponentModel;

namespace Onda;

/// <summary>Kayan göstergeli sekme/segment seçici. Örn: Tümü | Aktif | Pasif.</summary>
[ToolboxItem(true), DefaultEvent("SelectedIndexChanged")]
public class OndaSegmented : OndaControl
{
    string[] _items = { "Bir", "İki", "Üç" };
    int _sel, _hover = -1;
    float _pos;

    public event EventHandler? SelectedIndexChanged;

    public OndaSegmented()
    {
        Size = new Size(300, 38);
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string[] Items
    {
        get => _items;
        set { _items = value ?? Array.Empty<string>(); _sel = Math.Clamp(_sel, 0, Math.Max(0, _items.Length - 1)); _pos = _sel; Invalidate(); }
    }

    [Category("Onda"), DefaultValue(0)]
    public int SelectedIndex
    {
        get => _sel;
        set
        {
            int v = Math.Clamp(value, 0, Math.Max(0, _items.Length - 1));
            if (v == _sel) return;
            _sel = v;
            if (IsHandleCreated && Visible) Animate(); else _pos = v;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)] public string? SelectedText => _sel >= 0 && _sel < _items.Length ? _items[_sel] : null;

    protected override bool OnAnimate()
    {
        if (Math.Abs(_pos - _sel) < 0.01f) { _pos = _sel; return false; }
        _pos += (_sel - _pos) * 0.28f;
        return true;
    }

    float SegW => _items.Length == 0 ? Width : (Width - 8f) / _items.Length;

    int IndexAt(int x) => _items.Length == 0 ? -1 : Math.Clamp((int)((x - 4) / SegW), 0, _items.Length - 1);

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int h = IndexAt(e.X); if (h != _hover) { _hover = h; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { _hover = -1; base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left && IndexAt(e.X) is int i && i >= 0) SelectedIndex = i; }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) SelectedIndex--;
        else if (e.KeyCode == Keys.Right) SelectedIndex++;
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float rad = OndaTheme.Radius;
        var track = new RectangleF(0, 0, Width, Height);
        Gfx.FillRound(g, ColorX.Blend(c.SurfaceAlt, c.Background, 0.3f), track, rad + 1);
        Gfx.DrawRound(g, c.Border, track, rad + 1);
        if (_items.Length == 0) return;

        float w = SegW;
        var thumb = new RectangleF(4 + _pos * w, 4, w, Height - 8);
        using (var sh = new SolidBrush(Color.FromArgb(OndaTheme.Mode == OndaThemeMode.Light ? 22 : 60, 0, 0, 0)))
        using (var sp = Gfx.Round(new RectangleF(thumb.X, thumb.Y + 1.5f, thumb.Width, thumb.Height), rad - 1))
            g.FillPath(sh, sp);
        Gfx.FillRound(g, OndaTheme.Mode == OndaThemeMode.Light ? c.Surface : ColorX.Shade(c.SurfaceAlt, 0.08f), thumb, rad - 1);
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), thumb, rad - 1, 1.5f);

        for (int i = 0; i < _items.Length; i++)
        {
            var r = new Rectangle((int)(4 + i * w), 0, (int)w, Height);
            bool sel = i == _sel;
            var col = sel ? c.Text : i == _hover ? ColorX.Blend(c.TextMuted, c.Text, 0.6f) : c.TextMuted;
            Gfx.Text(g, _items[i], sel ? OndaTheme.FontSemibold : OndaTheme.Font, r, col, Gfx.Center);
        }
    }
}
