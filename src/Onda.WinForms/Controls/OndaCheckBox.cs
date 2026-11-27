using System.ComponentModel;

namespace Onda;

/// <summary>Yuvarlak köşeli onay kutusu.</summary>
[ToolboxItem(true)]
public class OndaCheckBox : OndaCheckableControl
{
    const int Box = 18;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var r = new RectangleF(1, (Height - Box) / 2f, Box, Box);

        if (Checked)
        {
            Gfx.FillRound(g, Enabled ? (IsHover ? ColorX.Shade(c.Primary, -0.08f) : c.Primary) : ColorX.Alpha(c.Primary, 100), r, 4);
            using var pen = new Pen(Color.White, 2f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            g.DrawLines(pen, new[] { new PointF(r.X + 4.5f, r.Y + 9.5f), new PointF(r.X + 7.8f, r.Y + 12.8f), new PointF(r.X + 13.5f, r.Y + 5.8f) });
        }
        else
        {
            Gfx.FillRound(g, c.Surface, r, 4);
            Gfx.DrawRound(g, IsHover && Enabled ? c.Primary : c.BorderStrong, r, 4, 1.5f);
        }

        DrawFocus(g, r, 4);
        DrawLabel(g, Box + 10);
    }
}
