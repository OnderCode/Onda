using System.Drawing.Imaging;
using Onda.Demo.Pages;

namespace Onda.Demo;

/// <summary>Web sitesi için demo ekran görüntülerini otomatik üretir (--shots klasör: onda-1…6.png, 1440×900).</summary>
static class Screenshots
{
    public static async void Run(ShellForm f, string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            f.WindowState = FormWindowState.Normal;
            f.Bounds = new Rectangle(10, 10, 1440, 900);   // görüntüler ekrandan alınır: DrawToBitmap metin kutusu ipuçlarını çizmiyor
            OndaTheme.Apply(OndaThemeMode.Light);
            await Task.Delay(2200);
            f.Activate();
            SnapScreen(f, dir, "onda-1");                         // gösterge paneli (grafikler, pasta)

            f.ShowPage("prod");
            await Task.Delay(900);
            f.Activate();
            f.Page<ProductsPage>("prod")?.DemoSiteShot();   // çoklu seçim, koşullu biçim, kolon seçici
            await Task.Delay(900);
            SnapScreen(f, dir, "onda-2");
            f.Page<ProductsPage>("prod")?.DemoCloseChooser();

            f.ShowPage("formlayout");
            await Task.Delay(900);
            f.Page<FormLayoutPage>("formlayout")?.DemoFill(); // dolu form + doğrulama uyarısı
            await Task.Delay(900);
            f.Activate();
            SnapScreen(f, dir, "onda-3");

            OndaTheme.Apply(OndaThemeMode.Dark);
            f.ShowPage("invoices");
            await Task.Delay(900);
            f.Page<InvoicesPage>("invoices")?.DemoExpand();  // koyu tema, ana-detay
            await Task.Delay(900);
            f.Activate();
            SnapScreen(f, dir, "onda-4");
            OndaTheme.Apply(OndaThemeMode.Light);

            f.ShowPage("comp");
            await Task.Delay(1200);
            f.Activate();
            SnapScreen(f, dir, "onda-5");                         // bileşenler
#if ONDA_PRO
            f.ShowPage("kanban");
            await Task.Delay(1200);
            f.Activate();
            SnapScreen(f, dir, "onda-6");                         // Pro: iş panosu
#endif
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
                    f.Bounds = Program.Offscreen ? new Rectangle(-20000, -20000, sz.Width, sz.Height) : new Rectangle(10, 10, sz.Width, sz.Height);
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
        if (!Program.Offscreen) { f.TopMost = true; f.Activate(); } // önce öne getir: açılır panel sonradan kapanmasın, ekrandan alınan görüntüye başka program girmesin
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
        else if (key == "rewind" && f.Page<RewindPage>(key) is { } rw)
        {
            foreach (var state in new[] { "gecmis", "adim" })
            {
                rw.DemoState(state);
                await Task.Delay(state == "adim" ? 250 : 1100);
                Snap(f, dir, name + "-" + state);
            }
            rw.DemoState("");
        }
        else if (key == "peek" && f.Page<PeekPage>(key) is { } pk)
        {
            foreach (var state in new[] { "bekliyor", "kart", "hazir" })
            {
                pk.DemoState(state);
                await Task.Delay(state == "bekliyor" ? 260 : 1100);
                SnapScreen(f, dir, name + "-" + state);
            }
            pk.DemoState("");
            await Task.Delay(200);
        }
        else if (key == "trail" && f.Page<TrailPage>(key) is { } tr)
        {
            await tr.DemoEdit();
            OndaTrail.ShowList();
            await Task.Delay(600);
            SnapScreen(f, dir, name + "-liste");
            await TrailPage.Keyboard(Keys.Escape);
            await Task.Delay(200);
            // iki geri: kapanmış müşteri kartı yeniden açılır, imleç Vade'ye gider
            f.BeginInvoke(new Action(() => OndaTrail.GoBack()));
            await Task.Delay(300);
            f.BeginInvoke(new Action(() => OndaTrail.GoBack()));
            await Task.Delay(700);
            SnapScreen(f, dir, name + "-kart");
            Application.OpenForms.OfType<CustomerEditForm>().FirstOrDefault()?.Close();
            await Task.Delay(300);
        }
        else if (key == "find" && f.Page<FindPage>(key) is { } fi)
        {
            fi.DemoTab(0);
            OndaFind.Show(f, "vade");
            await Task.Delay(500);
            Snap(f, dir, name + "-yazinca");
            foreach (var (query, steps, state) in new[] { ("vade", 1, "alan"), ("vade 45", 5, "tablo"), ("koşul", 1, "bolum"), ("zzz", 0, "yok") })
            {
                fi.DemoTab(0);
                OndaFind.Show(f, "");
                OndaFind.Show(f, query);
                await Task.Delay(300);
                for (int i = 0; i < steps; i++) await TrailPage.Keyboard(Keys.Enter);
                await Task.Delay(400);
                Snap(f, dir, name + "-" + state);
            }
            OndaFind.Show(f, "");
            OndaFind.Close();
            fi.DemoTab(0);
        }
        else if (key == "link" && f.Page<LinkPage>(key) is { } li)
        {
            li.DemoOffer();
            await Task.Delay(500);
            Snap(f, dir, name + "-serit");
            li.DemoOpen();
            await Task.Delay(180); // alan parlarken
            Snap(f, dir, name + "-acildi");
        }
        else if (key == "postcard" && f.Page<PostcardPage>(key) is { } po)
        {
            foreach (var state in new[] { "onizleme", "karisik" })
            {
                po.DemoShow(state); // pencere modal açılır; bu akış modal döngü sürerken devam eder
                await Task.Delay(1100);
                var pv = Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != f && x.Visible && x.Controls.Count > 2);
                if (pv == null) continue;
                Snap(pv, dir, name + "-" + state);
                pv.Close();
                await Task.Delay(300);
            }
        }
        else if (key == "stamp" && f.Page<StampPage>(key) is { } ka)
        {
            foreach (var state in new[] { "acik", "iki", "menu" })
            {
                ka.DemoShow(state);
                await Task.Delay(500);
                SnapScreen(f, dir, name + "-" + state); // kaşe ayrı bir saydam penceredir, yalnız ekrandan alınır
            }
        }
        else if (key == "sticky" && f.Page<StickyPage>(key) is { } st)
        {
            foreach (var state in new[] { "oku", "yaz", "tablo" })
            {
                st.DemoShow(state);
                await Task.Delay(500);
                var note = Application.OpenForms.Cast<Form>().FirstOrDefault(x => x != f && x.Visible && x.Owner == f);
                if (note == null) continue;
                SnapWith(f, note, dir, name + "-" + state);
                note.Close();
                await Task.Delay(200);
            }
        }
        else if (key == "appshell" && f.Page<AppShellPage>(key) is { } ap)
        {
            foreach (var state in new[] { "yukleniyor", "hata", "bos" })
            {
                ap.DemoState(state);
                await Task.Delay(600);
                Snap(f, dir, name + "-sayfa-" + state);
            }
            ap.DemoState("");
            var shell = ap.OpenSample();
            shell.Bounds = new Rectangle(f.Left + 40, f.Top + 40, 1180, 740);
            await Task.Delay(900);
            Snap(shell, dir, name + "-bugun");
            shell.Navigate("OrdersPage");
            await Task.Delay(300);
            Snap(shell, dir, name + "-yukleniyor");
            await Task.Delay(900);
            Snap(shell, dir, name + "-siparisler");
            shell.Navigate("OrderPage", 1044);
            await Task.Delay(700);
            Snap(shell, dir, name + "-ayrinti");
            shell.Navigate("ReportPage");
            await Task.Delay(700);
            Snap(shell, dir, name + "-bos");
            shell.Palette.Show(shell);
            await Task.Delay(700);
            SnapScreen(shell, dir, name + "-palet");
            shell.Close();
            await Task.Delay(300);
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
                await TrailPage.Keyboard(Keys.End);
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
                await TrailPage.Keyboard(Keys.End);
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
        if (Program.Offscreen) { Snap(f, dir, name); return; } // üstteki ayrı pencereler bu görüntüde yoktur
        var b = f.Bounds;
        using var bmp = new Bitmap(b.Width, b.Height);
        using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    /// <summary>Pencere ve üstünde açılan küçük kart, ekrandaki yerinde.</summary>
    static void SnapWith(Form f, Form card, string dir, string name)
    {
        f.Refresh(); card.Refresh();
        using var bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
        using var top = new Bitmap(card.Width, card.Height);
        card.DrawToBitmap(top, new Rectangle(Point.Empty, card.Size));
        using (var g = Graphics.FromImage(bmp)) g.DrawImageUnscaled(top, card.Left - f.Left, card.Top - f.Top);
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    static void Snap(Control target, string dir, string name)
    {
        target.Refresh();
        using var bmp = new Bitmap(target.Width, target.Height);
        target.DrawToBitmap(bmp, new Rectangle(Point.Empty, target.Size));
        // DrawToBitmap üst üste duranları ters sırayla çizer: arama çubuğu gibi en üstteki küçük parçayı yeniden çiz
        if (target is Form && target.Controls.Count > 0 && target.Controls[0] is { Visible: true, Dock: DockStyle.None } top) top.DrawToBitmap(bmp, top.Bounds);
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }
}
