using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Onda.Atolye;

/// <summary>
/// Visual Studio araç kutusu ikonlarını üretir (--toolbox-icons klasör): her bileşenin Atölye ikonu 16 px PNG olarak,
/// <c>Onda.&lt;Tür&gt;.bmp</c> adıyla yazılır (ToolboxBitmap içeriği PNG de olabilir; ad .bmp olmalı).
/// </summary>
static class ToolboxIcons
{
    public static void Write(string dir)
    {
        Directory.CreateDirectory(dir);
        var asm = typeof(OndaControl).Assembly;
        using var font = new Font("Segoe Fluent Icons", 13f, GraphicsUnit.Pixel);
        foreach (var s in Sample.All())
        {
            var t = s.ComponentType;
            if (t.Assembly != asm || !typeof(Control).IsAssignableFrom(t) || t.IsGenericType || typeof(Form).IsAssignableFrom(t)) continue;
            string glyph = s.Icon.Length > 0 ? s.Icon : "\uE8A9";
            using var bmp = new Bitmap(16, 16, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var b = new SolidBrush(Color.FromArgb(37, 99, 235));
                g.DrawString(glyph, font, b, new RectangleF(0, 0.5f, 16, 16), sf);
            }
            bmp.Save(Path.Combine(dir, $"Onda.{t.Name}.bmp"), ImageFormat.Png);
        }
    }
}
