using System.ComponentModel;

namespace Onda;

/// <summary>Etiketin alanın soluna mı üstüne mi konacağı.</summary>
public enum OndaLabelPosition
{
    /// <summary>Etiket alanın solunda; aynı kolondaki etiketler eşit genişlikte.</summary>
    Left,
    /// <summary>Etiket alanın üstünde.</summary>
    Top,
}

/// <summary><see cref="OndaFormLayout"/> içindeki bir satır öğesinin ortak tabanı (alan, grup, satır, ayırıcı).</summary>
public abstract class OndaFormEntry
{
    bool _visible = true;

    internal OndaFormEntry() { }

    internal OndaFormLayout? Owner;
    internal OndaFormGroup? Group;

    /// <summary>false: öğe gizlenir, yer kaplamaz ve düzen yeniden akar.</summary>
    public bool Visible
    {
        get => _visible;
        set { if (_visible == value) return; _visible = value; Owner?.EntryChanged(); }
    }

    /// <summary>Uygulamanın öğeyle ilişkilendirdiği serbest nesne.</summary>
    public object? Tag { get; set; }

    /// <summary>Öğe, grubu açıkken ve kendisi görünürken görünür sayılır.</summary>
    internal bool EffectiveVisible => _visible && (Group == null || (Group.Visible && !Group.Collapsed) || ReferenceEquals(this, Group));
}

/// <summary>Etiket + editör çifti. <see cref="OndaFormLayout.AddField"/> ile oluşturulur.</summary>
public sealed class OndaFormItem : OndaFormEntry
{
    string _label, _hint = "", _error = "";
    int _span;
    bool _required;

    /// <summary>Tasarımcı/genişletici ile eklenen alanın sırası (AddField ile eklenenlerde yok).</summary>
    internal int? Order;

    internal OndaFormItem(string label, Control editor, int span, bool required, string? hint)
    {
        _label = label ?? "";
        Editor = editor;
        _span = Math.Max(1, span);
        _required = required;
        _hint = hint ?? "";
    }

    /// <summary>Etiket metni.</summary>
    public string Label { get => _label; set { _label = value ?? ""; Owner?.EntryChanged(); } }

    /// <summary>Etiketin işaret ettiği editör.</summary>
    public Control Editor { get; }

    /// <summary>Alanın kaç kolona yayılacağı (en az 1; kolon sayısından büyükse kolon sayısı kadar).</summary>
    public int Span { get => _span; set { _span = Math.Max(1, value); Owner?.EntryChanged(); } }

    /// <summary>Zorunlu alan: etikete hata renginde "*" çizilir. Editör bir <see cref="OndaInputBase"/> ise onun doğrulaması da zorunlu olur.</summary>
    public bool Required
    {
        get => _required;
        set
        {
            _required = value;
            if (Editor is OndaInputBase ib) ib.Required = value;
            else if (Editor is OndaMentionBox mb) mb.Required = value;
            Owner?.EntryChanged();
        }
    }

    /// <summary>Alanın altında küçük, soluk yazı (hata varsa onun yerine <see cref="Error"/> görünür).</summary>
    public string Hint
    {
        get => _hint;
        set { _hint = value ?? ""; SyncEditor(); Owner?.EntryChanged(); }
    }

    /// <summary>
    /// Alanın altında hata renginde yazılan hata iletisi (boş: hata yok). Editör bir <see cref="OndaInputBase"/> ise ileti
    /// onun kendi hata satırında gösterilir ve kullanıcı yazınca kendiliğinden temizlenir.
    /// </summary>
    public string Error
    {
        get => Delegates ? ((OndaInputBase)Editor).ErrorText : _error;
        set
        {
            value ??= "";
            if (Delegates) ((OndaInputBase)Editor).SetError(value.Length == 0 ? null : value);
            else { if (_error == value) return; _error = value; Owner?.EntryChanged(); }
        }
    }

    /// <summary>İpucu/hata, giriş kontrolünün kendi alt satırında mı gösteriliyor (yoksa yerleşim kendisi çizer)?</summary>
    internal bool Delegates => Editor is OndaInputBase { Compact: false };

    internal void SyncEditor()
    {
        if (Editor is OndaInputBase { Compact: false } ib) ib.HelperText = _hint;
    }

    /// <summary>Yerleşimin altına çizdiği satırın metni (giriş kontrolü kendi çiziyorsa boş).</summary>
    internal string ExtraText => Delegates ? "" : (_error.Length > 0 ? _error : _hint);

    internal void SetErrorSilently(string value) => _error = value;
}

/// <summary>Başlıklı grup: ince çizgi + başlık. Sonraki alanlar bu gruba girer; <see cref="Collapsible"/> ise başlığa tıklayınca daralır.</summary>
public sealed class OndaFormGroup : OndaFormEntry
{
    string _title;
    bool _collapsible, _collapsed;

    internal OndaFormGroup(string title) { _title = title ?? ""; }

    /// <summary>Grup başlığı.</summary>
    public string Title { get => _title; set { _title = value ?? ""; Owner?.EntryChanged(); } }

    /// <summary>true: başlığa tıklayınca grubun alanları daralır/açılır.</summary>
    public bool Collapsible { get => _collapsible; set { _collapsible = value; Owner?.EntryChanged(); } }

    /// <summary>Grup daralmış mı? Atamak düzeni yeniden akıtır (alanlar gizlenir).</summary>
    public bool Collapsed
    {
        get => _collapsed;
        set
        {
            if (_collapsed == value) return;
            _collapsed = value;
            Owner?.EntryChanged();
            CollapsedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary><see cref="Collapsed"/> değişince.</summary>
    public event EventHandler? CollapsedChanged;
}

/// <summary>Tam genişlikli kontrol satırı (<see cref="OndaFormLayout.AddRow"/>, <see cref="OndaFormLayout.AddButtons"/>).</summary>
public sealed class OndaFormRow : OndaFormEntry
{
    internal OndaFormRow(Control[] controls, bool rightAlign) { Controls = controls; RightAlign = rightAlign; }

    /// <summary>Satırdaki kontroller (soldan sağa).</summary>
    public IReadOnlyList<Control> Controls { get; }

    /// <summary>true: kontroller kendi genişliğinde sağa yaslanır; false: satır genişliğine eşit bölüşülür.</summary>
    public bool RightAlign { get; }
}

/// <summary>Ayırıcı çizgi ya da boşluk (<see cref="OndaFormLayout.AddSeparator"/>, <see cref="OndaFormLayout.AddSpacer"/>).</summary>
public sealed class OndaFormDivider : OndaFormEntry
{
    internal OndaFormDivider(bool line) { IsLine = line; }

    /// <summary>true: ince çizgi; false: boş aralık.</summary>
    public bool IsLine { get; }
}
