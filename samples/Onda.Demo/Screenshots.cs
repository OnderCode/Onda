using System.Drawing.Imaging;
using Onda.Demo.Pages;

namespace Onda.Demo;

/// <summary>Web sitesi için demo ekran görüntülerini otomatik üretir (--shots klasör).</summary>
static class Screenshots
{
    public static async void Run(ShellForm f, string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            f.WindowState = FormWindowState.Normal;
            f.Bounds = new Rectangle(10, 10, 1440, 900);
            await Task.Delay(2200);
            Snap(f, dir, "01-gosterge-paneli");

            f.ShowPage("cust");
            f.Page<CustomersPage>("cust")?.DemoSearch("ist");
            await Task.Delay(1200);
            Snap(f, dir, "02-musteriler");

            var c = DemoData.Customers.First(x => x.City == "İstanbul");
            using (var card = new CustomerEditForm(c, isNew: false) { StartPosition = FormStartPosition.Manual, Location = new Point(40, 40) })
            {
                card.Show(f);
                await Task.Delay(1000);
                Snap(card, dir, "03-musteri-karti");
                card.Close();
            }

            f.ShowPage("prod");
            await Task.Delay(1200);
            Snap(f, dir, "04-urunler-gruplama");

            OndaTheme.Apply(OndaThemeMode.Dark);
            f.ShowPage("dash");
            await Task.Delay(1200);
            Snap(f, dir, "05-koyu-tema");

            f.ShowPage("comp");
            await Task.Delay(1200);
            Snap(f, dir, "06-bilesenler");
            OndaTheme.Apply(OndaThemeMode.Light);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(dir, "hata.txt"), ex.ToString());
        }
        f.Close();
    }

    /// <summary>Tasarım turu ve doküman görselleri: her sayfa, açık/koyu tema, iki pencere boyutu (--tour klasör).</summary>
    public static async void Tour(ShellForm f, string dir, bool docsOnly)
    {
        try
        {
            Directory.CreateDirectory(dir);
            f.WindowState = FormWindowState.Normal;
            var sizes = docsOnly ? new[] { new Size(1440, 900) } : new[] { new Size(1240, 780), new Size(1700, 1020) };
            foreach (var mode in new[] { OndaThemeMode.Light, OndaThemeMode.Dark })
            {
                OndaTheme.Apply(mode);
                foreach (var sz in sizes)
                {
                    f.Bounds = new Rectangle(10, 10, sz.Width, sz.Height);
                    await Task.Delay(500);
                    // ONDA_TOUR_PAGES=report,print: yalnız bu sayfalar (hızlı kontrol)
                    var only = (Environment.GetEnvironmentVariable("ONDA_TOUR_PAGES") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var (key, _) in f.PageKeys)
                    {
                        if (only.Length > 0 && !only.Contains(key)) continue;
                        f.ShowPage(key);
                        await Task.Delay(900);
                        string theme = mode == OndaThemeMode.Dark ? "koyu" : "acik";
                        string name = docsOnly ? $"{key}-{theme}" : $"{theme}-{sz.Width}-{key}";
                        if (key == "signature") { f.Page<SignaturePage>(key)?.DemoSign(); await Task.Delay(300); }
                        Snap(f, dir, name);
                        await Extra(f, key, dir, name);
                    }
                }
            }
            OndaTheme.Apply(OndaThemeMode.Light);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(dir, "hata.txt"), ex.ToString());
        }
        f.Close();
    }

    /// <summary>Üst katman/açılır pencere gösteren sayfalar: ekranın kendisinden ikinci bir görüntü (…-acik.png).</summary>
    static async Task Extra(ShellForm f, string key, string dir, string name)
    {
        f.Activate();   // önce öne getir: açılır panel sonradan odak kaybedip kapanmasın
        await Task.Delay(200);
        if (key == "tour" && f.Page<TourPage>(key) is { } tp)
        {
            tp.DemoTour.Start(f);
            await Task.Delay(900);
            tp.DemoTour.Next();
            await Task.Delay(900);
            SnapScreen(f, dir, name + "-run");
            tp.DemoTour.Stop();
            await Task.Delay(300);
        }
        else if (key == "prod" && f.Page<ProductsPage>(key) is { } pp)
        {
            pp.DemoSelectAndChoose();
            await Task.Delay(700);
            SnapScreen(f, dir, name + "-chooser");
            pp.DemoCloseChooser();
            await Task.Delay(200);
        }
        else if (key == "print")
        {
            // Önizleme modal açılır; modal döngü sürerken bu async akış devam eder
            f.BeginInvoke(new Action(() => OndaPrintPreview.Show(f, PrintPage.DemoInvoice())));
            await Task.Delay(1500);
            var pv = Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != f && x.Visible);
            if (pv != null)
            {
                Snap(pv, dir, name + "-preview");
                SendKeys.SendWait("{END}");
                await Task.Delay(700);
                Snap(pv, dir, name + "-preview-last");
                pv.Close();
                await Task.Delay(400);
            }
        }
#if ONDA_PRO
        else if (key == "report" && f.Page<ReportDesignerPage>(key) is { } rp)
        {
            rp.DemoSelect();
            await Task.Delay(500);
            Snap(f, dir, name + "-select");
            f.BeginInvoke(new Action(rp.DemoPreview));
            await Task.Delay(1800);
            var pv = Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != f && x.Visible);
            if (pv != null)
            {
                Snap(pv, dir, name + "-preview");
                SendKeys.SendWait("{END}");
                await Task.Delay(700);
                Snap(pv, dir, name + "-preview-last");
                pv.Close();
                await Task.Delay(400);
            }
        }
#endif
        else if (key == "notify" && f.Page<NotificationsPage>(key) is { } np)
        {
            np.DemoBell.ShowPanel();
            await Task.Delay(700);
            SnapScreen(f, dir, name + "-open");
            np.DemoBell.HidePanel();
            await Task.Delay(300);
        }
    }

    /// <summary>Formun ekrandaki alanını (üstündeki katmanlarla birlikte) kaydeder.</summary>
    static void SnapScreen(Form f, string dir, string name)
    {
        Application.DoEvents();
        var b = f.Bounds;
        using var bmp = new Bitmap(b.Width, b.Height);
        using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    static void Snap(Control target, string dir, string name)
    {
        target.Refresh();
        using var bmp = new Bitmap(target.Width, target.Height);
        target.DrawToBitmap(bmp, new Rectangle(Point.Empty, target.Size));
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }
}
