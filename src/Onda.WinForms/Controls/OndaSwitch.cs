using System.ComponentModel;

namespace Onda;

/// <summary>Animasyonlu açma/kapama anahtarı (toggle switch).</summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaSwitch))]
public class OndaSwitch : OndaCheckableControl
{
    int TrackW => Dpi(42);
    int TrackH => Dpi(24);
    int Knob => Dpi(18);
    // Topuz konumu: 0..1, esnek eğriyle hedefi hafifçe aşıp oturur (OndaMotion.EaseOutBack)
    readonly Tween _pos = new();

    /// <summary>Topuz konumu (aşma payı dahil; 0 = kapalı, 1 = açık).</summary>
    internal float KnobPosition => _pos.Value;
    internal bool StepMotion(int ms) => _pos.Advance(ms);

    protected override void OnCheckedChanged(EventArgs e)
    {
        if (IsHandleCreated && Visible) { _pos.To(Checked ? 1f : 0f, 300, OndaMotion.EaseOutBack); Animate(); }
        else _pos.Snap(Checked ? 1f : 0f);
        base.OnCheckedChanged(e);
    }

    protected override bool OnAnimate() => _pos.Advance();

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var track = RtlRect(new RectangleF(Dpi(1), (Height - TrackH) / 2f, TrackW, TrackH));
        float raw = _pos.Value;
        float p = MathX.Clamp(raw, 0f, 1f);

        var off = ColorX.Blend(c.BorderStrong, ColorX.Shade(c.BorderStrong, OndaTheme.Mode == OndaThemeMode.Light ? -0.1f : 0.1f), HoverT);
        var on = ColorX.Blend(c.Primary, ColorX.Shade(c.Primary, -0.1f), HoverT);
        var fill = ColorX.Blend(off, on, p);
        if (!Enabled) fill = ColorX.Alpha(fill, 100);

        Gfx.FillRound(g, fill, track, TrackH / 2f);
        float grow = IsPressed ? Dpi(4f) : 0;
        float kx = Dpi(1) + Dpi(3) + raw * (TrackW - Dpi(6) - Knob - grow);
        float ky = track.Y + (TrackH - Knob) / 2f;
        var knob = RtlRect(new RectangleF(kx, ky, Knob + grow, Knob)); // sağdan sola: kapalı konum sağda, açık konum solda
        using (var shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(shadow, knob.X, knob.Y + Dpi(1.2f), knob.Width, knob.Height);
        g.FillRoundedRectangleSafe(knob.X, knob.Y, knob.Width, knob.Height);

        DrawFocus(g, track, TrackH / 2f);
        DrawLabel(g, TrackW + Dpi(10));
        PaintFindMark(g);
    }
}

internal static class SwitchGfx
{
    public static void FillRoundedRectangleSafe(this Graphics g, float x, float y, float w, float h)
    {
        using var path = Gfx.Round(new RectangleF(x, y, w, h), h / 2f);
        using var b = new SolidBrush(Color.White);
        g.FillPath(b, path);
    }
}
