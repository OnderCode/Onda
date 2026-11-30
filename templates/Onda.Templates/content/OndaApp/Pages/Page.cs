using Onda;

namespace OndaApp.Pages;

/// <summary>Sayfa iskeleti: başlık, alt başlık ve içerik alanı. Her sayfa yalnız <see cref="LayoutPage"/> içinde kontrollerini yerleştirir.</summary>
abstract class Page : OndaPanel
{
    /// <summary>Kenar boşluğu, kutular arası boşluk ve başlık yüksekliği.</summary>
    protected const int Pad = 28, Gap = 20, HeaderHeight = 100;
    readonly OndaLabel _title = new() { Style = OndaLabelStyle.Header };
    readonly OndaLabel _subtitle = new() { Style = OndaLabelStyle.Muted };

    protected Page(string title, string subtitle)
    {
        Dock = DockStyle.Fill;
        _title.Text = title;
        _subtitle.Text = subtitle;
        _title.Location = new Point(Pad - 3, 22);
        _subtitle.Location = new Point(Pad - 1, 62);
        Controls.Add(_title);
        Controls.Add(_subtitle);
        Resize += (_, _) => Relayout();
    }

    protected void Relayout()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        LayoutPage(new Rectangle(Pad, HeaderHeight, ClientSize.Width - Pad * 2, ClientSize.Height - HeaderHeight - Pad));
    }

    /// <summary>İçerik alanına kontrolleri yerleştirir (her boyut değişiminde çağrılır).</summary>
    protected abstract void LayoutPage(Rectangle content);

    /// <summary>Sayfa her gösterildiğinde çağrılır.</summary>
    public virtual void OnShown() => Relayout();
}
