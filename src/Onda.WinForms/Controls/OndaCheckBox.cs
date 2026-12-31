using System.ComponentModel;

namespace Onda;

/// <summary>Yuvarlak köşeli onay kutusu.</summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaCheckBox))]
public class OndaCheckBox : OndaCheckableControl
{
    int Box => Dpi(18);

    // İşaret çizilerek belirir: 0 = boş, 1 = tam işaretli
    readonly Tween _mark = new();
    bool _init;
    internal float MarkProgress => _mark.Value;
    internal bool StepMotion(int ms) => _mark.Advance(ms);

    protected override void OnCheckedChanged(EventArgs e)
    {
        if (_init && IsHandleCreated && Visible) { _mark.To(Checked ? 1f : 0f, Checked ? 240 : 140, OndaMotion.EaseOut); Animate(); }
        else _mark.Snap(Checked ? 1f : 0f);
        base.OnCheckedChanged(e);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); _init = true; _mark.Snap(Checked ? 1f : 0f); }

    protected override bool OnAnimate() => _mark.Advance();

    /// <summary>İşaretin ilk <paramref name="fraction"/> kadarını (uzunluğa göre) döndürür.</summary>
    internal static PointF[] PartialTick(PointF a, PointF b, PointF c, float fraction)
    {
        float l1 = Dist(a, b), l2 = Dist(b, c);
        float len = MathX.Clamp(fraction, 0f, 1f) * (l1 + l2);
        if (len <= 0.01f) return Array.Empty<PointF>();
        if (len <= l1) return new[] { a, Lerp(a, b, len / l1) };
        return new[] { a, b, Lerp(b, c, (len - l1) / l2) };
    }

    static float Dist(PointF p, PointF q) => (float)Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y));
    static PointF Lerp(PointF p, PointF q, float t) => new(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float k = DpiScale;
        var r = RtlRect(new RectangleF(Dpi(1), (Height - Box) / 2f, Box, Box));

        float t = MathX.Clamp(_mark.Value, 0f, 1f);
        var onColor = Enabled ? (IsHover ? ColorX.Shade(c.Primary, -0.08f) : c.Primary) : ColorX.Alpha(c.Primary, 100);
        var offBorder = IsHover && Enabled ? c.Primary : c.BorderStrong;

        // zemin önce dolar (ilk %40), işaret sonra çizilerek belirir
        float fillT = MathX.Clamp(t / 0.4f, 0f, 1f);
        Gfx.FillRound(g, ColorX.Blend(c.Surface, onColor, fillT), r, Dpi(4f));
        if (fillT < 1f) Gfx.DrawRound(g, ColorX.Blend(offBorder, onColor, fillT), r, Dpi(4f), Dpi(1.5f));

        float tickT = OndaMotion.EaseOut(MathX.Clamp((t - 0.25f) / 0.75f, 0f, 1f));
        var pts = PartialTick(new PointF(r.X + 4.5f * k, r.Y + 9.5f * k), new PointF(r.X + 7.8f * k, r.Y + 12.8f * k), new PointF(r.X + 13.5f * k, r.Y + 5.8f * k), tickT);
        if (pts.Length >= 2)
        {
            using var pen = new Pen(Color.White, Dpi(2f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            g.DrawLines(pen, pts);
        }

        DrawFocus(g, r, Dpi(4f));
        DrawLabel(g, Box + Dpi(10));
        PaintFindMark(g);
    }
}
