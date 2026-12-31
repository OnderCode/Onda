using System.ComponentModel;

namespace Onda;

/// <summary>Seçenek düğmesi. Aynı kapsayıcıda ve aynı GroupName'deki radiolardan yalnızca biri seçili olur.</summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaRadio))]
public class OndaRadio : OndaCheckableControl
{
    int Size_ => Dpi(18);

    protected override AccessibleRole A11yRole => AccessibleRole.RadioButton;

    /// <summary>Aynı kapsayıcıda aynı grup adına sahip radiolardan yalnız biri seçili olur.</summary>
    [Category("Onda"), DefaultValue("")]
    public string GroupName { get; set; } = "";

    protected override void Toggle() => Checked = true;

    protected override void OnCheckedChanged(EventArgs e)
    {
        if (Checked && Parent != null)
            foreach (var r in Parent.Controls.OfType<OndaRadio>())
                if (r != this && r.GroupName == GroupName) r.Checked = false;
        base.OnCheckedChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float k = DpiScale;
        var r = RtlRect(new RectangleF(Dpi(1), (Height - Size_) / 2f, Size_, Size_));

        if (Checked)
        {
            using var b = new SolidBrush(Enabled ? c.Primary : ColorX.Alpha(c.Primary, 100));
            g.FillEllipse(b, r);
            using var dot = new SolidBrush(Color.White);
            g.FillEllipse(dot, RectangleF.Inflate(r, -5.5f * k, -5.5f * k));
        }
        else
        {
            using var b = new SolidBrush(c.Surface);
            g.FillEllipse(b, r);
            using var p = new Pen(IsHover && Enabled ? c.Primary : c.BorderStrong, Dpi(1.5f));
            g.DrawEllipse(p, RectangleF.Inflate(r, -0.75f * k, -0.75f * k));
        }

        DrawFocus(g, r, Size_ / 2f);
        DrawLabel(g, Size_ + Dpi(10));
        PaintFindMark(g);
    }
}
