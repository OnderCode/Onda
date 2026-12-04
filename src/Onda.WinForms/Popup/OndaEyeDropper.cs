using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Onda;

/// <summary>
/// Ekrandan renk alma (damlalık): ekranın o anki görüntüsü donmuş olarak bütün ekranları kaplar, imlecin yanında
/// büyüteç ve renk kodu görünür. Tık = renk al, Esc = vazgeç, oklar = imleci 1 piksel oynat.
/// </summary>
internal static class OndaEyeDropper
{
    /// <summary>Büyüteçte gösterilen kare sayısı (tek sayı; ortadaki imlecin altındaki pikseldir).</summary>
    internal const int Cells = 11;

    /// <summary>İmleç noktasının çevresindeki kaynak dikdörtgen (Cells x Cells).</summary>
    internal static Rectangle SourceRect(Point p) => new(p.X - Cells / 2, p.Y - Cells / 2, Cells, Cells);

    /// <summary>Büyüteç kutusunun konumu: imlecin sağ altı; taşarsa sola/yukarı çevrilir.</summary>
    internal static Point MagnifierOrigin(Point cursor, Size box, Rectangle bounds, int offset)
    {
        int x = cursor.X + offset, y = cursor.Y + offset;
        if (x + box.Width > bounds.Right) x = cursor.X - offset - box.Width;
        if (y + box.Height > bounds.Bottom) y = cursor.Y - offset - box.Height;
        return new Point(Math.Max(bounds.Left, x), Math.Max(bounds.Top, y));
    }

    /// <summary>Rengi seçtirir; vazgeçilirse null.</summary>
    internal static Color? Pick(IWin32Window? owner)
    {
        var vs = SystemInformation.VirtualScreen;
        using var shot = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(shot)) g.CopyFromScreen(vs.Location, Point.Empty, vs.Size);
        using var f = new DropperForm(shot, vs);
        if (owner != null) f.ShowDialog(owner); else f.ShowDialog();
        return f.Result;
    }

    sealed class DropperForm : Form
    {
        readonly Bitmap _shot;
        readonly Rectangle _vs;
        Point _pt;

        public Color? Result { get; private set; }

        public DropperForm(Bitmap shot, Rectangle vs)
        {
            _shot = shot; _vs = vs;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = vs;
            _pt = ClampPt(PointToClient(Cursor.Position));
        }

        Point ClampPt(Point p) => new(MathX.Clamp(p.X, 0, _shot.Width - 1), MathX.Clamp(p.Y, 0, _shot.Height - 1));

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Bounds = _vs;
            Activate();
        }

        protected override void OnMouseMove(MouseEventArgs e) { _pt = ClampPt(e.Location); Invalidate(); base.OnMouseMove(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _pt = ClampPt(e.Location); Result = _shot.GetPixel(_pt.X, _pt.Y); }
            DialogResult = DialogResult.OK;
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int dx = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0, dy = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            if (e.KeyCode == Keys.Escape) { Result = null; DialogResult = DialogResult.Cancel; }
            else if (e.KeyCode is Keys.Enter or Keys.Space) { Result = _shot.GetPixel(_pt.X, _pt.Y); DialogResult = DialogResult.OK; }
            else if (dx != 0 || dy != 0)
            {
                _pt = ClampPt(new Point(_pt.X + dx, _pt.Y + dy));
                Cursor.Position = PointToScreen(_pt);
                Invalidate();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.DrawImage(_shot, 0, 0, _shot.Width, _shot.Height);
            var c = OndaTheme.Colors;
            float s = DeviceDpi / 96f;
            int cell = (int)Math.Round(10 * s), box = cell * Cells;
            int labelH = (int)Math.Round(26 * s), pad = (int)Math.Round(5 * s);
            var size = new Size(box + pad * 2, box + pad * 2 + labelH);
            var o = MagnifierOrigin(_pt, size, ClientRectangle, (int)Math.Round(22 * s));
            var outer = new Rectangle(o, size);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.FillRound(g, ColorX.Alpha(Color.Black, 60), new RectangleF(outer.X + 2, outer.Y + 3, outer.Width, outer.Height), 10 * s);
            Gfx.FillRound(g, c.Surface, outer, 10 * s);
            Gfx.DrawRound(g, c.BorderStrong, outer, 10 * s, 1f);

            var grid = new Rectangle(outer.X + pad, outer.Y + pad, box, box);
            var st = g.Save();
            using (var clip = Gfx.Round(grid, 6 * s)) g.SetClip(clip, CombineMode.Intersect);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var br = new SolidBrush(Color.Black)) g.FillRectangle(br, grid);
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                var src = SourceRect(_pt);
                g.DrawImage(_shot, grid, src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            g.Restore(st);

            // ortadaki piksel çerçevesi
            var mid = new Rectangle(grid.X + cell * (Cells / 2), grid.Y + cell * (Cells / 2), cell, cell);
            using (var p1 = new Pen(Color.White, 2f * s)) g.DrawRectangle(p1, mid);
            using (var p2 = new Pen(ColorX.Alpha(Color.Black, 200), 1f)) g.DrawRectangle(p2, Rectangle.Inflate(mid, (int)Math.Round(2 * s), (int)Math.Round(2 * s)));

            var col = _shot.GetPixel(_pt.X, _pt.Y);
            var lr = new Rectangle(outer.X, grid.Bottom + pad / 2, outer.Width, labelH);
            var sw = new RectangleF(lr.X + 10 * s, lr.Y + (lr.Height - 14 * s) / 2f, 14 * s, 14 * s);
            Gfx.FillRound(g, col, sw, 4 * s);
            Gfx.DrawRound(g, c.BorderStrong, sw, 4 * s, 1f);
            Gfx.Text(g, OndaColorMath.ToHex(col), OndaTheme.FontSemibold, new Rectangle((int)(sw.Right + 8 * s), lr.Y, lr.Right - (int)(sw.Right + 8 * s), lr.Height), c.Text, Gfx.Left);

            // yönerge
            string hint = OndaStrings.Current.ColorPickerEyedropperHint;
            var hs = Gfx.Measure(hint, OndaTheme.Font);
            var hr = new Rectangle(ClientRectangle.Width / 2 - hs.Width / 2 - (int)(14 * s), (int)(18 * s), hs.Width + (int)(28 * s), (int)(34 * s));
            // birden çok ekranda yönerge geçerli ekranın üstünde kalsın
            var scr = Screen.FromPoint(PointToScreen(_pt)).Bounds;
            var scrClient = new Rectangle(PointToClient(scr.Location), scr.Size);
            hr.X = scrClient.X + scrClient.Width / 2 - hr.Width / 2;
            hr.Y = scrClient.Y + (int)(18 * s);
            Gfx.FillRound(g, ColorX.Alpha(c.Surface, 240), hr, hr.Height / 2f);
            Gfx.DrawRound(g, c.BorderStrong, hr, hr.Height / 2f, 1f);
            Gfx.Text(g, hint, OndaTheme.Font, hr, c.Text, Gfx.Center);
        }
    }
}
