using System.Globalization;

namespace Onda;

/// <summary>Kartın bir satırı: hazır metin ya da sonradan gelecek değer.</summary>
internal sealed class PeekLine
{
    public string Label = "", Text = "";
    /// <summary>Doluysa değer sonradan gelir; gelene kadar iskelet çizilir.</summary>
    public Func<CancellationToken, Task<string>>? Load;
    public bool Loading, Failed;
}

/// <summary>Tek kaydın kartta görünecek hâli.</summary>
internal sealed class PeekContent
{
    public string Title = "", Subtitle = "", Badge = "", Note = "", More = "";
    public OndaFormatTone BadgeTone = OndaFormatTone.Info;
    public Color? BadgeColor;
    public List<PeekLine> Lines = new();
    /// <summary>Kayıt henüz tabloya gelmedi (sunucu kipi).</summary>
    public bool Pending;

    /// <summary>Ekran okuyucuya okunacak metin.</summary>
    public string Describe()
    {
        var s = OndaStrings.Current;
        var parts = new List<string>();
        foreach (var t in new[] { Title, Subtitle, Badge }) if (t.Length > 0) parts.Add(t);
        if (Pending) parts.Add(s.PeekLoading);
        foreach (var l in Lines) parts.Add(l.Label + ": " + (l.Loading ? s.PeekLoading : l.Text));
        if (Note.Length > 0) parts.Add(Note);
        return string.Join(". ", parts);
    }

    /// <summary>İki içerik ekranda aynı mı görünür.</summary>
    public bool LooksLike(PeekContent o)
    {
        if (Title != o.Title || Subtitle != o.Subtitle || Badge != o.Badge || BadgeTone != o.BadgeTone || BadgeColor != o.BadgeColor
            || Note != o.Note || More != o.More || Pending != o.Pending || Lines.Count != o.Lines.Count) return false;
        for (int i = 0; i < Lines.Count; i++)
            if (Lines[i].Label != o.Lines[i].Label || Lines[i].Text != o.Lines[i].Text || Lines[i].Loading != o.Lines[i].Loading || Lines[i].Failed != o.Lines[i].Failed) return false;
        return true;
    }
}

/// <summary>Kayıt kartının tanımı. <see cref="OndaPeek.Card{T}"/> ile oluşturulur.</summary>
public abstract class OndaPeekCard
{
    private protected OndaPeekCard() { }

    internal abstract bool Accepts(object item);
    internal abstract PeekContent Build(object item);

    /// <summary>Değerin karttaki yazılışı: tarih, tutar ve evet/hayır geçerli kültüre göre; boş değer çizgi olur.</summary>
    internal static string Format(object? v, string? format)
    {
        var cul = CultureInfo.CurrentCulture;
        string t = v switch
        {
            null or DBNull => "",
            IFormattable f when format != null => f.ToString(format, cul),
            bool b => b ? OndaStrings.Current.Yes : OndaStrings.Current.No,
            decimal m => m.ToString("N2", cul),
            double or float => ((IFormattable)v).ToString("#,0.##", cul),
            DateTime d => d.ToString(d.TimeOfDay == TimeSpan.Zero ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm", cul),
            IFormattable f => f.ToString(null, cul),
            _ => v.ToString() ?? "",
        };
        return t.Trim().Length == 0 ? OndaStrings.Current.PeekBlank : t;
    }
}

/// <summary>
/// <typeparamref name="T"/> türündeki kayıtların kartı: başlık, alt başlık, durum etiketi ve satırlar. Yöntemler art arda yazılabilir.
/// </summary>
/// <typeparam name="T">Tablodaki satır nesnesinin türü.</typeparam>
public sealed class OndaPeekCard<T> : OndaPeekCard
{
    readonly Func<T, string?> _title;
    readonly List<Func<T, PeekLine>> _lines = new();
    Func<T, string?>? _subtitle, _badge;
    Func<T, OndaFormatTone> _tone = _ => OndaFormatTone.Info;
    readonly Action _changed;

    internal OndaPeekCard(Func<T, string?> title, Action changed) { _title = title; _changed = changed; }

    /// <summary>Başlığın altındaki küçük yazı (kayıt numarası gibi). Boş dönerse yer kaplamaz.</summary>
    public OndaPeekCard<T> Subtitle(Func<T, string?> text)
    {
        _subtitle = text ?? throw new ArgumentNullException(nameof(text));
        _changed();
        return this;
    }

    /// <summary>Başlığın yanındaki renkli durum etiketi. Metin boş dönerse etiket çizilmez.</summary>
    public OndaPeekCard<T> Badge(Func<T, string?> text, OndaFormatTone tone) => Badge(text, _ => tone);

    /// <summary>Rengi de kayda göre değişen durum etiketi.</summary>
    public OndaPeekCard<T> Badge(Func<T, string?> text, Func<T, OndaFormatTone> tone)
    {
        _badge = text ?? throw new ArgumentNullException(nameof(text));
        _tone = tone ?? throw new ArgumentNullException(nameof(tone));
        _changed();
        return this;
    }

    /// <summary>Bir satır ekler.</summary>
    /// <param name="label">Satırın adı.</param>
    /// <param name="value">Kayıttan okunan değer.</param>
    /// <param name="format">.NET biçim dizesi ("N0", "dd.MM.yyyy"); boşsa türüne göre yazılır.</param>
    public OndaPeekCard<T> Line(string label, Func<T, object?> value, string? format = null)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        _lines.Add(x => new PeekLine { Label = label ?? "", Text = Format(value(x), format) });
        _changed();
        return this;
    }

    /// <summary>
    /// Değeri sonradan gelen satır (veritabanı ya da servis). Gelene kadar yerinde iskelet durur. Kart başka kayda geçince ya da
    /// kapanınca istek iptal edilir; geç gelen sonuç başka kaydın kartına yazılmaz.
    /// </summary>
    /// <param name="label">Satırın adı.</param>
    /// <param name="value">Değeri getiren iş. Arayüz iş parçacığında başlatılır.</param>
    /// <param name="format">.NET biçim dizesi; boşsa türüne göre yazılır.</param>
    public OndaPeekCard<T> LineAsync<TValue>(string label, Func<T, CancellationToken, Task<TValue>> value, string? format = null)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        _lines.Add(x => new PeekLine { Label = label ?? "", Loading = true, Load = async ct => Format(await value(x, ct), format) });
        _changed();
        return this;
    }

    internal override bool Accepts(object item) => item is T;

    internal override PeekContent Build(object item)
    {
        var x = (T)item;
        return new PeekContent
        {
            Title = _title(x) ?? "", Subtitle = _subtitle?.Invoke(x) ?? "", Badge = _badge?.Invoke(x) ?? "", BadgeTone = _tone(x),
            Lines = _lines.Select(f => f(x)).ToList(),
        };
    }
}
