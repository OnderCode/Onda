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

    static void Snap(Control target, string dir, string name)
    {
        target.Refresh();
        using var bmp = new Bitmap(target.Width, target.Height);
        target.DrawToBitmap(bmp, new Rectangle(Point.Empty, target.Size));
        bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }
}
