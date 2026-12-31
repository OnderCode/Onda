using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using Xunit;

namespace Onda.Tests.Visual;

/// <summary>
/// Görsel regresyon: kontrolü sabit boyutta, animasyonsuz çizip <c>Snapshots/&lt;ad&gt;.png</c> ile karşılaştırır.
/// Yazı yumuşatma makineden makineye biraz değiştiği için görüntüler gri tona çevrilip yarı boyuta indirilerek
/// karşılaştırılır; yerleşim kayması, kesilen yazı, renk/tema bozulması gibi gerçek değişiklikler eşiği rahatça aşar.
/// Kayıtlı görüntüleri yenilemek için: <c>$env:ONDA_UPDATE_SNAPSHOTS=1; dotnet test …</c>
/// </summary>
static class Snapshot
{
    /// <summary>Bir pikselin "farklı" sayıldığı parlaklık farkı (0..255).</summary>
    const int PixelThreshold = 56;
    /// <summary>Farklı piksellerin izin verilen en büyük oranı.</summary>
    const double MaxDiffRatio = 0.012;

    /// <summary>
    /// En büyük görüntü. Windows bir pencereyi ekrandan büyük açtırmaz; CI makinesinin ekranı 1024×768 sayılır.
    /// Daha büyük görüntü yerelde geçer, orada kenarı kesildiği için düşer: bunu burada yakala.
    /// </summary>
    static readonly Size MaxSize = new(1024, 768);

    static bool Update => Environment.GetEnvironmentVariable("ONDA_UPDATE_SNAPSHOTS") == "1";

    /// <summary>Kontrolü açık ve koyu temada çizip karşılaştırır.</summary>
    public static void Verify(string name, Func<Control> create, Size size, [CallerFilePath] string sourceFile = "")
    {
        Assert.True(size.Width <= MaxSize.Width && size.Height <= MaxSize.Height, $"{name}: {size.Width}×{size.Height} çok büyük, en çok {MaxSize.Width}×{MaxSize.Height}.");
        foreach (var mode in new[] { OndaThemeMode.Light, OndaThemeMode.Dark })
            VerifyOne($"{name}-{(mode == OndaThemeMode.Light ? "light" : "dark")}", mode, create, size, sourceFile);
    }

    static void VerifyOne(string name, OndaThemeMode mode, Func<Control> create, Size size, string sourceFile)
    {
        using var actual = RunSta(() => Render(mode, create, size));
        string file = name + ".png";
        string baseline = Path.Combine(AppContext.BaseDirectory, "Visual", "Snapshots", file);

        if (Update)
        {
            var dir = Path.Combine(Path.GetDirectoryName(sourceFile)!, "Snapshots");
            Directory.CreateDirectory(dir);
            actual.Save(Path.Combine(dir, file), ImageFormat.Png);
            return;
        }

        if (!File.Exists(baseline))
        {
            string outPath = SaveFailure(name, actual, null);
            Assert.Fail($"Kayıtlı görüntü yok: {file}. Oluşturmak için ONDA_UPDATE_SNAPSHOTS=1 ile çalıştırın. Çizilen: {outPath}");
        }

        using var expected = new Bitmap(baseline);
        if (expected.Size != actual.Size)
        {
            string outPath = SaveFailure(name, actual, null);
            Assert.Fail($"{file}: boyut değişti ({expected.Width}×{expected.Height} → {actual.Width}×{actual.Height}). Çizilen: {outPath}");
        }

        var (ratio, diff) = Compare(expected, actual);
        using (diff)
        {
            if (ratio > MaxDiffRatio)
            {
                string outPath = SaveFailure(name, actual, diff);
                Assert.Fail($"{file}: piksellerin %{ratio * 100:0.00}'ı farklı (izin verilen %{MaxDiffRatio * 100:0.0}). Çizilen ve fark görüntüsü: {outPath}");
            }
        }
    }

    /// <summary>Kontrolü ekran dışındaki bir formda, 96 DPI ve animasyonsuz çizer.</summary>
    static Bitmap Render(OndaThemeMode mode, Func<Control> create, Size size)
    {
        bool anim = OndaTheme.Animations;
        var oldMode = OndaTheme.Mode;
        var oldAccent = OndaTheme.Accent;
        var oldStrings = OndaStrings.Current;
        try
        {
            OndaTheme.Animations = false;
            OndaStrings.Current = OndaStrings.Turkish();
            OndaTheme.Apply(mode, Color.FromArgb(37, 99, 235));

            using var host = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-20000, -20000),
                ClientSize = size,
                BackColor = OndaTheme.Colors.Background,
            };
            var c = create();
            c.Bounds = new Rectangle(Point.Empty, size);
            host.Controls.Add(c);
            host.Show();
            host.ActiveControl = null;   // odak halkası/seçim çizilmesin: görüntü belirli olsun
            for (int i = 0; i < 3; i++) { Application.DoEvents(); host.PerformLayout(); }
            host.Refresh();

            var bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.Clear(OndaTheme.Colors.Background);
            host.DrawToBitmap(bmp, new Rectangle(Point.Empty, size));
            host.Close();
            return bmp;
        }
        finally
        {
            OndaTheme.Animations = anim;
            OndaStrings.Current = oldStrings;
            OndaTheme.Apply(oldMode, oldAccent);
        }
    }

    /// <summary>Gri ton + 2×2 ortalama ile karşılaştırır; farklı piksel oranını ve kırmızı işaretli fark görüntüsünü döner.</summary>
    internal static (double Ratio, Bitmap Diff) Compare(Bitmap a, Bitmap b)
    {
        var la = Luma(a);
        var lb = Luma(b);
        int w = a.Width / 2, h = a.Height / 2, bad = 0;
        var diff = new Bitmap(Math.Max(1, w), Math.Max(1, h));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int va = Avg(la, a.Width, x, y), vb = Avg(lb, b.Width, x, y);
                bool off = Math.Abs(va - vb) > PixelThreshold;
                if (off) bad++;
                diff.SetPixel(x, y, off ? Color.Red : Color.FromArgb(vb / 3 + 170, vb / 3 + 170, vb / 3 + 170));
            }
        return (w * h == 0 ? 0 : (double)bad / (w * h), diff);
    }

    static int Avg(byte[] l, int stride, int x, int y)
    {
        int i = y * 2 * stride + x * 2;
        return (l[i] + l[i + 1] + l[i + stride] + l[i + stride + 1]) / 4;
    }

    static byte[] Luma(Bitmap bmp)
    {
        var r = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var raw = new byte[data.Stride * bmp.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, raw, 0, raw.Length);
            var l = new byte[bmp.Width * bmp.Height];
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    int p = y * data.Stride + x * 4;
                    l[y * bmp.Width + x] = (byte)((raw[p] * 29 + raw[p + 1] * 150 + raw[p + 2] * 77) >> 8);
                }
            return l;
        }
        finally { bmp.UnlockBits(data); }
    }

    static string SaveFailure(string name, Bitmap actual, Bitmap? diff)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "snapshot-failures");
        Directory.CreateDirectory(dir);
        actual.Save(Path.Combine(dir, name + ".actual.png"), ImageFormat.Png);
        diff?.Save(Path.Combine(dir, name + ".diff.png"), ImageFormat.Png);
        return dir;
    }

    static T RunSta<T>(Func<T> f)
    {
        T result = default!;
        Exception? error = null;
        var t = new Thread(() => { try { result = f(); } catch (Exception ex) { error = ex; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error != null) throw new InvalidOperationException("Çizim başarısız: " + error.Message, error);
        return result;
    }
}
