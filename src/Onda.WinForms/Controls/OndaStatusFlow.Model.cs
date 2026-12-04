using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>Durum akışındaki bir adımın durumu.</summary>
public enum OndaStepState
{
    /// <summary>Sırası gelmedi.</summary>
    Pending,
    /// <summary>Şu an süren adım.</summary>
    Current,
    /// <summary>Tamamlandı.</summary>
    Done,
    /// <summary>Atlandı (çizgi üzerinden geçilir, geri alınırken uğranmaz).</summary>
    Skipped,
    /// <summary>Hata verdi; akış bu adımda durur.</summary>
    Failed,
}

/// <summary>Durum akışının yönü.</summary>
public enum OndaFlowOrientation
{
    /// <summary>Genişlik yetiyorsa yatay, yetmiyorsa dikey.</summary>
    Auto,
    /// <summary>Her zaman yatay.</summary>
    Horizontal,
    /// <summary>Her zaman dikey.</summary>
    Vertical,
}

/// <summary>Durum akışı adımı: ad, alt yazı (tarih ya da kişi), ikon ve durum.</summary>
public sealed class OndaStatusStep
{
    string _text = "", _caption = "", _icon = "";
    OndaStepState _state;

    internal OndaStatusFlow? Owner;

    /// <summary>Boş adım oluşturur.</summary>
    public OndaStatusStep() { }

    /// <summary>Adı, alt yazısı, ikonu ve durumuyla adım oluşturur.</summary>
    public OndaStatusStep(string text, string caption = "", string icon = "", OndaStepState state = OndaStepState.Pending)
    {
        _text = text ?? ""; _caption = caption ?? ""; _icon = icon ?? ""; _state = state;
    }

    /// <summary>Adımın adı ("Onay", "Sevk").</summary>
    [DefaultValue("")]
    public string Text { get => _text; set { _text = value ?? ""; Owner?.StepChanged(this, false); } }

    /// <summary>Adın altındaki küçük yazı (tarih, kişi). Boşsa süren, atlanan ve hatalı adımlarda durum metni görünür.</summary>
    [DefaultValue("")]
    public string Caption { get => _caption; set { _caption = value ?? ""; Owner?.StepChanged(this, false); } }

    /// <summary>İşaretçinin içindeki Segoe Fluent ikon glifi; boşsa adım numarası. Tamamlanan adımda onay işareti görünür.</summary>
    [DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Owner?.StepChanged(this, false); } }

    /// <summary>Adımın durumu. Doğrudan atanırsa o adım değişir; sıralı ilerletmek için <see cref="OndaStatusFlow.Advance"/> kullanın.</summary>
    [DefaultValue(OndaStepState.Pending)]
    public OndaStepState State { get => _state; set { if (_state == value) return; _state = value; Owner?.StepChanged(this, true); } }

    /// <summary>Uygulamanın adıma bağladığı veri.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag { get; set; }

    /// <inheritdoc />
    public override string ToString() => _text.Length > 0 ? _text : nameof(OndaStatusStep);
}

/// <summary>Durum akışı adım koleksiyonu.</summary>
public sealed class OndaStatusStepCollection : Collection<OndaStatusStep>
{
    readonly OndaStatusFlow _owner;

    internal OndaStatusStepCollection(OndaStatusFlow owner) { _owner = owner; }

    /// <summary>Birden çok adımı ekler (yerleşim bir kez yenilenir).</summary>
    public void AddRange(IEnumerable<OndaStatusStep> steps)
    {
        if (steps == null) throw new ArgumentNullException(nameof(steps));
        foreach (var s in steps) base.InsertItem(Count, Attach(s));
        _owner.StepsChanged();
    }

    OndaStatusStep Attach(OndaStatusStep s)
    {
        if (s == null) throw new ArgumentNullException(nameof(s));
        s.Owner = _owner;
        return s;
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, OndaStatusStep item) { base.InsertItem(index, Attach(item)); _owner.StepsChanged(); }

    /// <inheritdoc />
    protected override void SetItem(int index, OndaStatusStep item) { this[index].Owner = null; base.SetItem(index, Attach(item)); _owner.StepsChanged(); }

    /// <inheritdoc />
    protected override void RemoveItem(int index) { this[index].Owner = null; base.RemoveItem(index); _owner.StepsChanged(); }

    /// <inheritdoc />
    protected override void ClearItems() { foreach (var s in this) s.Owner = null; base.ClearItems(); _owner.StepsChanged(); }
}

/// <summary>Durum akışında bir adıma tıklanınca.</summary>
public sealed class OndaStatusStepEventArgs : EventArgs
{
    /// <summary>Olay verisini oluşturur.</summary>
    public OndaStatusStepEventArgs(OndaStatusStep step, int index) { Step = step; Index = index; }

    /// <summary>Tıklanan adım.</summary>
    public OndaStatusStep Step { get; }

    /// <summary>Adımın sırası (0 tabanlı).</summary>
    public int Index { get; }
}

/// <summary>Durum akışının arayüzsüz mantığı: ilerletme/geri alma ve yerleşim hesabı.</summary>
internal static class StatusFlowLogic
{
    /// <summary>Süren (ya da hatalı) adımın sırası; hepsi bittiyse adım sayısı; akış başlamadıysa -1.</summary>
    internal static int CurrentIndex(IReadOnlyList<OndaStepState> s)
    {
        for (int i = 0; i < s.Count; i++)
            if (s[i] is OndaStepState.Current or OndaStepState.Failed) return i;
        if (s.Count == 0) return -1;
        for (int i = 0; i < s.Count; i++)
            if (s[i] == OndaStepState.Pending) return -1;
        return s.Count;
    }

    /// <summary>Geçerli adımı <paramref name="index"/> yapar: öncekiler tamamlanır (atlananlar kalır), sonrakiler beklemeye döner.</summary>
    internal static void SetCurrent(OndaStepState[] s, int index)
    {
        index = MathX.Clamp(index, 0, s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (i < index) s[i] = s[i] == OndaStepState.Skipped ? OndaStepState.Skipped : OndaStepState.Done;
            else if (i == index) s[i] = OndaStepState.Current;
            else s[i] = OndaStepState.Pending;
        }
    }

    /// <summary>Sıradaki adıma geçer; hatalı adımda ya da hepsi bitmişse false.</summary>
    internal static bool Advance(OndaStepState[] s)
    {
        int cur = CurrentIndex(s);
        if (cur >= s.Length || s.Length == 0) return false;
        if (cur >= 0 && s[cur] == OndaStepState.Failed) return false;
        int from = cur;
        if (cur >= 0) s[cur] = OndaStepState.Done;
        for (int j = from + 1; j < s.Length; j++)
        {
            if (s[j] == OndaStepState.Skipped) continue;
            s[j] = OndaStepState.Current;
            return true;
        }
        return true; // hepsi tamam
    }

    /// <summary>Hatalı adımı yeniden süren yapar; yoksa bir önceki (atlanmamış) adıma döner.</summary>
    internal static bool GoBack(OndaStepState[] s)
    {
        int cur = CurrentIndex(s);
        if (cur < 0) return false;
        if (cur < s.Length && s[cur] == OndaStepState.Failed) { s[cur] = OndaStepState.Current; return true; }
        for (int i = Math.Min(cur, s.Length) - 1; i >= 0; i--)
        {
            if (s[i] == OndaStepState.Skipped) continue;
            if (cur < s.Length) s[cur] = OndaStepState.Pending;
            s[i] = OndaStepState.Current;
            return true;
        }
        return false;
    }

    /// <summary>Süren adımı hatalı yapar.</summary>
    internal static bool Fail(OndaStepState[] s)
    {
        int cur = CurrentIndex(s);
        if (cur < 0 || cur >= s.Length || s[cur] != OndaStepState.Current) return false;
        s[cur] = OndaStepState.Failed;
        return true;
    }

    /// <summary>Adım <paramref name="i"/> ile sonraki arasındaki çizgi dolu mu? (adım tamamlandıysa ya da atlandıysa.)</summary>
    internal static bool ConnectorFilled(IReadOnlyList<OndaStepState> s, int i)
        => i >= 0 && i < s.Count && s[i] is OndaStepState.Done or OndaStepState.Skipped;

    /// <summary>Yön seçimi: Auto'da adım başına en az <paramref name="minStepWidth"/> piksel gerekir.</summary>
    internal static bool IsVertical(OndaFlowOrientation o, int width, int count, int minStepWidth)
        => o == OndaFlowOrientation.Vertical || (o == OndaFlowOrientation.Auto && count > 0 && width < count * minStepWidth);

    /// <summary>Yatay yerleşim: işaretçiler eşit genişlikli sütunların ortasında.</summary>
    internal static FlowGeometry[] Horizontal(int width, int count, int marker, int markerTop, int textTop, int textH, int pad, int height)
    {
        var r = new FlowGeometry[count];
        if (count == 0) return r;
        float col = (width - 2f * pad) / count;
        for (int i = 0; i < count; i++)
        {
            int x0 = pad + (int)Math.Round(col * i), x1 = pad + (int)Math.Round(col * (i + 1));
            int cx = (x0 + x1) / 2;
            r[i] = new FlowGeometry(
                new Rectangle(cx - marker / 2, markerTop, marker, marker),
                new Rectangle(x0 + 2, textTop, Math.Max(0, x1 - x0 - 4), textH),
                new Rectangle(x0, 0, x1 - x0, height));
        }
        return r;
    }

    /// <summary>Dikey yerleşim: işaretçiler solda alt alta, yazı sağda.</summary>
    internal static FlowGeometry[] Vertical(int width, int count, int marker, int rowH, int pad, int gap, int textH)
    {
        var r = new FlowGeometry[count];
        for (int i = 0; i < count; i++)
        {
            int top = pad + i * rowH;
            int tx = pad + marker + gap;
            r[i] = new FlowGeometry(
                new Rectangle(pad, top + (rowH - marker) / 2, marker, marker),
                new Rectangle(tx, top + (rowH - textH) / 2, Math.Max(0, width - tx - pad), textH),
                new Rectangle(0, top, width, rowH));
        }
        return r;
    }
}

/// <summary>Bir adımın yerleşimi: işaretçi, yazı alanı ve tıklama alanı.</summary>
internal readonly record struct FlowGeometry(Rectangle Marker, Rectangle Text, Rectangle Bounds);
