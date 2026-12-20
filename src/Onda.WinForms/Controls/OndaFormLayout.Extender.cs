using System.ComponentModel;

namespace Onda;

/// <summary>
/// Tasarımcı desteği: <see cref="OndaFormLayout"/>'a bırakılan (ya da <c>Controls.Add</c> ile eklenen) her kontrol kendiliğinden etiketli
/// bir alan olur. Etiket, yayılma, zorunluluk, ipucu ve sıra; kontrolün Özellikler penceresinde "LayoutLabel on ondaFormLayout1"
/// gibi genişletici özellikler olarak görünür ve tasarımcı koduna <c>SetLayoutLabel(...)</c> çağrıları olarak yazılır.
/// </summary>
[ProvideProperty("LayoutLabel", typeof(Control))]
[ProvideProperty("LayoutSpan", typeof(Control))]
[ProvideProperty("LayoutRequired", typeof(Control))]
[ProvideProperty("LayoutHint", typeof(Control))]
[ProvideProperty("LayoutOrder", typeof(Control))]
public partial class OndaFormLayout : IExtenderProvider
{
    // Kontrol henüz eklenmeden gelen ayarlar (tasarımcı kodunda SetLayoutX, Controls.Add'den önce de gelebilir)
    readonly Dictionary<Control, Pending> _pending = new();
    int _nextOrder = 1;

    sealed class Pending
    {
        public string? Label, Hint;
        public int? Span, Order;
        public bool? Required;
    }

    bool IExtenderProvider.CanExtend(object extendee)
        => extendee is Control c && !ReferenceEquals(c, this) && (ReferenceEquals(c.Parent, this) || _pending.ContainsKey(c)) && FindRow(c) == null;

    OndaFormItem? FindItem(Control c) => _entries.OfType<OndaFormItem>().FirstOrDefault(i => ReferenceEquals(i.Editor, c));

    OndaFormRow? FindRow(Control c) => _entries.OfType<OndaFormRow>().FirstOrDefault(r => r.Controls.Contains(c));

    Pending PendingFor(Control c)
    {
        if (!_pending.TryGetValue(c, out var p)) _pending[c] = p = new Pending();
        return p;
    }

    /// <summary>Alanın etiketi.</summary>
    [Category("Onda yerleşim"), DefaultValue(""), Localizable(true), DisplayName("LayoutLabel"), Description("Alanın solunda/üstünde görünen etiket.")]
    public string GetLayoutLabel(Control control) => FindItem(control)?.Label ?? (_pending.TryGetValue(control, out var p) ? p.Label ?? "" : "");

    /// <summary>Alanın etiketini ayarlar.</summary>
    public void SetLayoutLabel(Control control, string value)
    {
        var it = FindItem(control);
        if (it != null) it.Label = value ?? "";
        else PendingFor(control).Label = value;
    }

    /// <summary>Alanın kaç kolona yayılacağı.</summary>
    [Category("Onda yerleşim"), DefaultValue(1), DisplayName("LayoutSpan"), Description("Alan kaç kolona yayılsın (Columns > 1 iken).")]
    public int GetLayoutSpan(Control control) => FindItem(control)?.Span ?? (_pending.TryGetValue(control, out var p) ? p.Span ?? 1 : 1);

    /// <summary>Alanın kaç kolona yayılacağını ayarlar.</summary>
    public void SetLayoutSpan(Control control, int value)
    {
        var it = FindItem(control);
        if (it != null) it.Span = value;
        else PendingFor(control).Span = value;
    }

    /// <summary>Alan zorunlu mu (etikette "*").</summary>
    [Category("Onda yerleşim"), DefaultValue(false), DisplayName("LayoutRequired"), Description("Zorunlu alan: etikete \"*\" çizilir, doğrulamada boş geçilemez.")]
    public bool GetLayoutRequired(Control control) => FindItem(control)?.Required ?? (_pending.TryGetValue(control, out var p) && (p.Required ?? false));

    /// <summary>Alanın zorunluluğunu ayarlar.</summary>
    public void SetLayoutRequired(Control control, bool value)
    {
        var it = FindItem(control);
        if (it != null) it.Required = value;
        else PendingFor(control).Required = value;
    }

    /// <summary>Alanın altındaki ipucu.</summary>
    [Category("Onda yerleşim"), DefaultValue(""), Localizable(true), DisplayName("LayoutHint"), Description("Alanın altında küçük, soluk açıklama.")]
    public string GetLayoutHint(Control control) => FindItem(control)?.Hint ?? (_pending.TryGetValue(control, out var p) ? p.Hint ?? "" : "");

    /// <summary>Alanın ipucunu ayarlar.</summary>
    public void SetLayoutHint(Control control, string value)
    {
        var it = FindItem(control);
        if (it != null) it.Hint = value ?? "";
        else PendingFor(control).Hint = value;
    }

    /// <summary>Alanın formdaki sırası (küçük önce). Tasarımcı her alana sırayla verir; akıllı etiketteki "yukarı/aşağı taşı" değiştirir.</summary>
    [Category("Onda yerleşim"), DisplayName("LayoutOrder"), Description("Alanın formdaki sırası (küçük önce).")]
    public int GetLayoutOrder(Control control) => FindItem(control)?.Order ?? (_pending.TryGetValue(control, out var p) ? p.Order ?? 0 : 0);

    /// <summary>Alanın sırasını ayarlar ve yerleşimi yeniden dizer.</summary>
    public void SetLayoutOrder(Control control, int value)
    {
        var it = FindItem(control);
        if (it == null) { PendingFor(control).Order = value; return; }
        it.Order = value;
        _nextOrder = Math.Max(_nextOrder, value + 1);
        Resort(it);
    }

    /// <summary>Sıra yalnız tasarımcıdan/genişleticiden eklenen alanlar için koda yazılır.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeLayoutOrder(Control control) => FindItem(control)?.Order != null;

    /// <summary>Alanı form içinde <paramref name="delta"/> kadar (−1 yukarı, +1 aşağı) taşır; sıra numaralarını yeniden verir.</summary>
    public void MoveField(Control control, int delta)
    {
        var items = _entries.OfType<OndaFormItem>().ToList();
        int i = items.FindIndex(x => ReferenceEquals(x.Editor, control));
        int j = i + Math.Sign(delta);
        if (i < 0 || j < 0 || j >= items.Count) return;
        int a = _entries.IndexOf(items[i]), b = _entries.IndexOf(items[j]);
        (_entries[a], _entries[b]) = (_entries[b], _entries[a]);
        int n = 1;
        foreach (var it in _entries.OfType<OndaFormItem>()) it.Order = n++;
        _nextOrder = n;
        Reindex();
        PerformLayout();
        Invalidate();
    }

    void Resort(OndaFormItem item)
    {
        _entries.Remove(item);
        int at = _entries.FindIndex(e => e is OndaFormItem o && o.Order is int ord && ord > item.Order);
        if (at < 0) _entries.Add(item); else _entries.Insert(at, item);
        Reindex();
        PerformLayout();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        var c = e.Control;
        if (c == null || FindItem(c) != null || FindRow(c) != null) return;
        // AddField/AddRow dışından gelen kontrol (tasarımcı ya da Controls.Add): etiketli alan yap
        _pending.TryGetValue(c, out var p);
        _pending.Remove(c);
        string label = p?.Label ?? "";
        if (label.Length == 0 && c is OndaInputBase ib && ib.Label.Length > 0) { label = ib.Label; ib.Label = ""; }
        var item = new OndaFormItem(label, c, p?.Span ?? 1, false, p?.Hint) { Owner = this, Group = null, Order = p?.Order ?? _nextOrder };
        _nextOrder = Math.Max(_nextOrder, item.Order.Value + 1);
        if (string.IsNullOrEmpty(c.AccessibleName) && label.Length > 0) c.AccessibleName = label;
        c.Dock = DockStyle.None;
        c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        if (p?.Required == true) item.Required = true;
        item.SyncEditor();
        _entries.Add(item);
        Resort(item);
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        var c = e.Control;
        if (c == null) return;
        _pending.Remove(c);
        var it = FindItem(c);
        if (it == null) return;
        _entries.Remove(it);
        it.Owner = null;
        Reindex();
        PerformLayout();
        Invalidate();
    }
}
