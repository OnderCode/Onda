using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;

namespace Onda;

/// <summary>Sayfa komutlarını çizer. Graphics'in koordinat birimi milimetre olmalıdır (PageUnit = Millimeter ya da ScaleTransform).</summary>
internal static class PrintRenderer
{
    /// <summary>Tek sayfayı çizer (kâğıt zemini dahil değil; yalnız içerik).</summary>
    public static void Draw(Graphics g, PrintPageData page)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        using var near = PrintMetrics.NewFormat(StringAlignment.Near);
        using var center = PrintMetrics.NewFormat(StringAlignment.Center);
        using var far = PrintMetrics.NewFormat(StringAlignment.Far);

        foreach (var cmd in page.Cmds)
        {
            switch (cmd)
            {
                case PrintBox b:
                    DrawBox(g, b);
                    break;
                case PrintLine l:
                    using (var pen = new Pen(PrintMetrics.Of(l.Ink), Math.Max(0.05f, l.Width))) g.DrawLine(pen, l.X1, l.Y1, l.X2, l.Y2);
                    break;
                case PrintText t:
                    if (t.Text.Length == 0) break;
                    using (var br = new SolidBrush(PrintMetrics.Of(t.Ink)))
                        g.DrawString(t.Text, PrintMetrics.GetFont(t.Font), br, new RectangleF(t.X, t.Y, t.W, t.H),
                            t.Align == StringAlignment.Center ? center : t.Align == StringAlignment.Far ? far : near);
                    break;
                case PrintPicture p:
                    g.DrawImage(p.Image, new RectangleF(p.X, p.Y, p.W, p.H));
                    break;
                case PrintDraw d:
                    var state = g.Save();
                    g.TranslateTransform(d.X, d.Y);
                    d.Draw(g);
                    g.Restore(state);
                    break;
            }
        }
    }

    static void DrawBox(Graphics g, PrintBox b)
    {
        var r = new RectangleF(b.X, b.Y, b.W, b.H);
        if (b.Radius > 0.01f)
        {
            using var path = Gfx.Round(r, b.Radius);
            if (b.Fill is { } f) using (var br = new SolidBrush(PrintMetrics.Of(f))) g.FillPath(br, path);
            if (b.Stroke is { } s) using (var pen = new Pen(PrintMetrics.Of(s), b.StrokeWidth)) g.DrawPath(pen, path);
        }
        else
        {
            if (b.Fill is { } f) using (var br = new SolidBrush(PrintMetrics.Of(f))) g.FillRectangle(br, r);
            if (b.Stroke is { } s) using (var pen = new Pen(PrintMetrics.Of(s), b.StrokeWidth)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        }
    }

    /// <summary>Koordinat birimini milimetre yapar ve ölçeği ayarlar: 1 mm = <paramref name="pxPerMm"/> piksel. Yazı tipleri dünya biriminde (mm) olduğundan ölçekle birlikte büyür/küçülür.</summary>
    public static void UseMillimeters(Graphics g, float pxPerMm)
    {
        g.PageUnit = GraphicsUnit.Pixel;
        g.PageScale = 1f;
        g.ResetTransform();
        g.ScaleTransform(pxPerMm, pxPerMm);
    }

    /// <summary>Sayfayı beyaz zeminle verilen piksel boyutunda bir bitmap'e çizer (küçük resimler için).</summary>
    public static Bitmap Thumbnail(PrintLayout layout, PrintPageData page, int widthPx)
    {
        float scale = widthPx / layout.PageW;
        int h = Math.Max(1, (int)Math.Round(layout.PageH * scale));
        var bmp = new Bitmap(Math.Max(1, widthPx), h);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        UseMillimeters(g, scale);
        Draw(g, page);
        return bmp;
    }
}

/// <summary>Sayfalanmış belgeyi System.Drawing.Printing üzerinden yazıcıya ya da PDF yazıcısına gönderir.</summary>
internal static class PrintOutput
{
    /// <summary>Yazıcıda A4 kâğıt; yatayda sayfa döndürülür.</summary>
    internal static PrintDocument Create(PrintLayout layout, string documentName, string? printerName = null, string? fileName = null)
    {
        var pd = new PrintDocument { DocumentName = documentName, PrintController = new StandardPrintController() };
        if (printerName != null) pd.PrinterSettings.PrinterName = printerName;
        if (fileName != null) { pd.PrinterSettings.PrintToFile = true; pd.PrinterSettings.PrintFileName = fileName; }
        pd.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        pd.DefaultPageSettings.Landscape = layout.Landscape;
        try { pd.DefaultPageSettings.PaperSize = FindA4(pd.PrinterSettings); } catch { /* yazıcı özel boyutu kabul etmedi: varsayılan kâğıtla devam */ }
        pd.OriginAtMargins = false;

        int index = 0, last = layout.Count - 1;
        pd.BeginPrint += (_, _) =>
        {
            index = 0; last = layout.Count - 1;
            var ps = pd.PrinterSettings;
            if (ps.PrintRange == PrintRange.SomePages)
            {
                index = MathX.Clamp(ps.FromPage - 1, 0, layout.Count - 1);
                last = MathX.Clamp(ps.ToPage - 1, index, layout.Count - 1);
            }
        };
        pd.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            // Graphics'in başlangıcı yazdırılabilir alanın köşesidir; kâğıdın köşesine çek (1/100 inç → mm)
            g.PageUnit = GraphicsUnit.Millimeter;
            g.TranslateTransform(-e.PageSettings.HardMarginX * 0.254f, -e.PageSettings.HardMarginY * 0.254f);
            PrintRenderer.Draw(g, layout.Pages[index]);
            index++;
            e.HasMorePages = index <= last;
        };
        return pd;
    }

    static PaperSize FindA4(PrinterSettings settings)
    {
        try
        {
            foreach (PaperSize p in settings.PaperSizes)
                if (p.Kind == PaperKind.A4) return p;
        }
        catch (Exception ex) { OndaDiagnostics.Report("Print", ex); } // yazıcı kâğıt listesi okunamadı: A4 varsayılır
        return new PaperSize("A4", 827, 1169);
    }

    /// <summary>"Microsoft Print to PDF" yazıcısının adı; yoksa null.</summary>
    internal static string? FindPdfPrinter()
    {
        try
        {
            foreach (string name in PrinterSettings.InstalledPrinters)
                if (string.Equals(name, "Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase)) return name;
        }
        catch (Exception ex) { OndaDiagnostics.Report("Print", ex); } // yazıcı listesi okunamadı: PDF yazıcısı yok sayılır
        return null;
    }

    /// <summary>Kurulu yazıcı var mı?</summary>
    internal static bool HasPrinter()
    {
        try { return PrinterSettings.InstalledPrinters.Count > 0; } catch { return false; }
    }
}
