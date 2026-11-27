using System.ComponentModel;

namespace Onda;

/// <summary>Yuvarlak köşeli onay kutusu.</summary>
[ToolboxItem(true)]
public class OndaCheckBox : OndaCheckableControl
{
    int Box => Dpi(18);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float k = DpiScale;
        var r = new RectangleF(Dpi(1), (Height - Box) / 2f, Box, Box);

        if (Checked)
        {
            Gfx.FillRound(g, Enabled ? (IsHover ? ColorX.Shade(c.Primary, -0.08f) : c.Primary) : ColorX.Alpha(c.Primary, 100), r, Dpi(4f));
            using var pen = new Pen(Color.White, Dpi(2f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            g.DrawLines(pen, new[] { new PointF(r.X + 4.5f * k, r.Y + 9.5f * k), new PointF(r.X + 7.8f * k, r.Y + 12.8f * k), new PointF(r.X + 13.5f * k, r.Y + 5.8f * k) });
        }
        else
        {
            Gfx.FillRound(g, c.Surface, r, Dpi(4f));
            Gfx.DrawRound(g, IsHover && Enabled ? c.Primary : c.BorderStrong, r, Dpi(4f), Dpi(1.5f));
        }

        DrawFocus(g, r, Dpi(4f));
        DrawLabel(g, Box + Dpi(10));
    }
}
