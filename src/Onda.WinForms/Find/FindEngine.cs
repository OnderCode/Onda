using System.Runtime.CompilerServices;

namespace Onda;

/// <summary><see cref="OndaFind"/>'ın işi: kısayolu dinler, açık aramayı tutar. Her arayüz iş parçacığının kendi örneği vardır.</summary>
internal sealed class FindEngine : IMessageFilter
{
    [ThreadStatic] static FindEngine? _current;
    public static FindEngine Current => _current ??= new FindEngine();

    /// <summary>Test: bu iş parçacığını temiz başlatır.</summary>
    internal static FindEngine Reset()
    {
        _current?.SetEnabled(false);
        return _current = new FindEngine();
    }

    sealed class Choice { public bool Search; }

    readonly ConditionalWeakTable<Control, Choice> _choices = new();
    string _lastQuery = "";

    public bool Enabled { get; private set; }
    public Keys Shortcut { get; set; } = Keys.Control | Keys.F;
    public FindSession? Session { get; private set; }
    public event EventHandler<OndaRevealEventArgs>? RevealRequested;

    /// <summary>Test: basılı değiştirici tuşlar ve odaktaki kontrol.</summary>
    internal Func<Keys> Modifiers = () => Control.ModifierKeys;
    internal Func<Control?> Focused = FieldAccess.Focused;

    public void SetEnabled(bool on)
    {
        if (!on) Close(true);
        if (Enabled == on) return;
        Enabled = on;
        if (on) Application.AddMessageFilter(this);
        else { Application.RemoveMessageFilter(this); _lastQuery = ""; }
    }

    public void Mark(Control c, bool search)
    {
        _choices.Remove(c);
        _choices.Add(c, new Choice { Search = search });
    }

    public bool IsIgnored(Control c) => _choices.TryGetValue(c, out var m) && !m.Search;
    public bool IsIncluded(Control c) => _choices.TryGetValue(c, out var m) && m.Search;

    public void Show(Control control, string? query)
    {
        if (control.FindForm() is not { Visible: true, IsDisposed: false } form) return;
        if (Session?.Form != form)
        {
            Close(false);
            Session = new FindSession(this, form, Focused());
        }
        Session!.Focus(query ?? SelectedText() ?? _lastQuery);
    }

    // Tarayıcıdaki gibi: kutuda seçili metin varsa o aranır. Tamamı seçiliyse kullanıcı seçmemiştir, alana Tab ile gelmiştir.
    string? SelectedText()
    {
        if (Focused() is not TextBoxBase t || t.FindForm() != Session!.Form || Session.Owns(t)) return Session!.IsNew ? null : Session.Query;
        return t is not TextBox { UseSystemPasswordChar: false, PasswordChar: '\0' } || t.SelectionLength is 0 or > 100 || t.SelectionLength == t.TextLength
            || t.SelectedText.IndexOf('\n') >= 0 || string.IsNullOrWhiteSpace(t.SelectedText) ? null : t.SelectedText.Trim();
    }

    public void Close(bool focusResult)
    {
        if (Session is not { } s) return;
        Session = null;
        _lastQuery = s.Query;
        s.Close(focusResult);
    }

    /// <summary>Oturumun penceresi kapandı.</summary>
    public void Closed(FindSession s) { if (Session == s) Session = null; }

    public void Reveal(Control c) => RevealRequested?.Invoke(null, new OndaRevealEventArgs(c));

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (m.Msg is not (0x100 or 0x104) || (Keys)(int)(long)m.WParam != (Shortcut & Keys.KeyCode)) return false;
        return Modifiers() == (Shortcut & Keys.Modifiers) && KeyPressed(Control.FromChildHandle(m.HWnd));
    }

    /// <summary>Kısayol bu kontrolde basıldı; arama açıldıysa true.</summary>
    internal bool KeyPressed(Control? target)
    {
        if (target?.FindForm() is not { } form || form is OndaPopup or OndaLayeredWindow) return false;
        // mesaj kutusu ve komut paleti gibi kendi küçük pencerelerimizde aranacak bir şey yok
        if (form is not OndaForm && form.GetType().Assembly == typeof(FindEngine).Assembly) return false;
        for (Control? c = target; c != null; c = c.Parent)
            if (c is OndaCodeEditor || (c is OndaGrid { FindKeyIsMine: true } && Shortcut == (Keys.Control | Keys.F))) return false;
        Show(form, null);
        return true;
    }
}
