namespace Onda.Demo.Pages;

/// <summary>Sayfa iskeleti: başlık, alt başlık ve içerik yerleşimi.</summary>
abstract class PageBase : OndaPanel
{
    protected const int M = 28, Gap = 20, ContentY = 100;
    readonly OndaLabel _title = new() { Style = OndaLabelStyle.Header };
    readonly OndaLabel _sub = new() { Style = OndaLabelStyle.Muted };

    protected PageBase(string title, string subtitle)
    {
        Dock = DockStyle.Fill;
        _title.Text = title;
        _sub.Text = subtitle;
        _title.Location = new Point(M - 3, 22);
        _sub.Location = new Point(M - 1, 62);
        Controls.Add(_title);
        Controls.Add(_sub);
        Resize += (_, _) => Relayout();
    }

    protected string Subtitle { set => _sub.Text = value; }

    protected void Relayout()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        LayoutPage(new Rectangle(M, ContentY, ClientSize.Width - M * 2, ClientSize.Height - ContentY - M));
    }

    /// <summary>İçerik alanına kontrolleri yerleştirir (her boyut değişiminde).</summary>
    protected abstract void LayoutPage(Rectangle r);

    /// <summary>Sayfa her gösterildiğinde.</summary>
    public virtual void OnShown() => Relayout();

    /// <summary>Kontrolleri kart içine satır satır, eşit genişlikte dizer; kartın gereken yüksekliğini döner.</summary>
    protected static int Rows(OndaCard card, params Control[][] rows)
    {
        int inner = card.Width - 36, y = card.ContentTop;
        foreach (var row in rows)
        {
            int cw = (inner - 14 * (row.Length - 1)) / row.Length, x = 18, rowH = 0;
            foreach (var c in row)
            {
                if (c.Parent != card) card.Controls.Add(c);
                c.SetBounds(x, y, cw, c.Height);
                x += cw + 14;
                rowH = Math.Max(rowH, c.Height);
            }
            y += rowH + 8;
        }
        return y + 8;
    }

    /// <summary>Kontrolleri sağdan sola, verilen y'de dizer.</summary>
    protected static void RightAlign(int right, int y, params Control[] items)
    {
        int x = right;
        for (int i = items.Length - 1; i >= 0; i--)
        {
            x -= items[i].Width;
            items[i].Location = new Point(x, y);
            x -= 10;
        }
    }

    protected static Control[] Row(params Control[] c) => c;
}
