using System.Collections.ObjectModel;

namespace Onda;

/// <summary>Tek bir bildirim: başlık, metin, tür, zaman, okundu durumu, gönderen ve isteğe bağlı eylem düğmesi.</summary>
public sealed class OndaNotification
{
    string _id = "", _title = "", _text = "", _icon = "", _sender = "", _actionText = "";
    DateTime _time = DateTime.Now;
    OndaMessageKind _kind;
    bool _read;

    internal OndaNotificationCenter? Owner;
    // Ölçüm önbelleği: metnin genişliğe göre satır sayısı (panel genişliği ya da metin değişince geçersiz)
    internal int MeasuredW = -1, MeasuredLines;

    /// <summary>Boş bildirim oluşturur; <see cref="Id"/> otomatik üretilir, zaman şu an olur.</summary>
    public OndaNotification() { _id = Guid.NewGuid().ToString("N"); }

    /// <summary>Bildirim oluşturur.</summary>
    /// <param name="title">Başlık.</param>
    /// <param name="text">Ayrıntı metni.</param>
    /// <param name="kind">Tür (ikon rengi).</param>
    /// <param name="time">Zaman; boşsa şu an.</param>
    public OndaNotification(string title, string text = "", OndaMessageKind kind = OndaMessageKind.Info, DateTime? time = null) : this()
    {
        _title = title ?? "";
        _text = text ?? "";
        _kind = kind;
        if (time.HasValue) _time = time.Value;
    }

    /// <summary>Bildirimin kimliği (varsayılan: yeni Guid). Boş değer verilirse yeni kimlik üretilir.</summary>
    public string Id { get => _id; set => _id = string.IsNullOrEmpty(value) ? Guid.NewGuid().ToString("N") : value; }

    /// <summary>Kalın başlık satırı.</summary>
    public string Title { get => _title; set { _title = value ?? ""; Changed(); } }

    /// <summary>Ayrıntı metni; panelde en fazla 2 satır gösterilir.</summary>
    public string Text { get => _text; set { _text = value ?? ""; MeasuredW = -1; Changed(); } }

    /// <summary>Bildirimin zamanı (gruplama ve göreli zaman bundan türetilir).</summary>
    public DateTime Time { get => _time; set { _time = value; Changed(); } }

    /// <summary>Tür: ikon rengini ve varsayılan ikonu belirler.</summary>
    public OndaMessageKind Kind { get => _kind; set { _kind = value; Changed(); } }

    /// <summary>Segoe Fluent/MDL2 ikon glifi. Boşsa türe göre varsayılan ikon kullanılır.</summary>
    public string Icon { get => _icon; set { _icon = value ?? ""; Changed(); } }

    /// <summary>Okundu mu? Okunmamış bildirim kalın başlık, nokta ve zil rozetiyle öne çıkar.</summary>
    public bool IsRead { get => _read; set { if (_read == value) return; _read = value; Changed(); } }

    /// <summary>Gönderenin adı; doluysa satırda küçük avatar (baş harfler) ve ad görünür.</summary>
    public string Sender { get => _sender; set { _sender = value ?? ""; MeasuredW = -1; Changed(); } }

    /// <summary>Uygulamanın bildirimle ilişkilendirdiği serbest nesne.</summary>
    public object? Tag { get; set; }

    /// <summary>Doluysa satırın altında bu metinle küçük bir eylem düğmesi çıkar (ör. "Onayla").</summary>
    public string ActionText { get => _actionText; set { _actionText = value ?? ""; MeasuredW = -1; Changed(); } }

    void Changed() => Owner?.ItemChanged();

    /// <inheritdoc />
    public override string ToString() => _title;
}

/// <summary>Bildirim olaylarının verisi.</summary>
public sealed class OndaNotificationEventArgs : EventArgs
{
    /// <summary>Olay verisini oluşturur.</summary>
    public OndaNotificationEventArgs(OndaNotification notification) { Notification = notification; }

    /// <summary>İlgili bildirim.</summary>
    public OndaNotification Notification { get; }
}

/// <summary>Bildirim koleksiyonu; ekleme/çıkarma merkezi günceller (üst sınır aşılırsa en eskiler atılır).</summary>
public sealed class OndaNotificationCollection : Collection<OndaNotification>
{
    readonly OndaNotificationCenter _owner;
    internal OndaNotificationCollection(OndaNotificationCenter owner) { _owner = owner; }

    /// <inheritdoc />
    protected override void InsertItem(int index, OndaNotification item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        base.InsertItem(index, item);
        _owner.Inserted(item);
    }

    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        var it = this[index];
        base.RemoveItem(index);
        _owner.Removed(it);
    }

    /// <inheritdoc />
    protected override void ClearItems()
    {
        var old = Items.ToArray();
        base.ClearItems();
        _owner.Cleared(old);
    }

    /// <inheritdoc />
    protected override void SetItem(int index, OndaNotification item)
    {
        RemoveAt(index);
        Insert(index, item);
    }
}

/// <summary>
/// Bildirim merkezi: bildirim verisi ve olayları. Arayüzü <see cref="OndaNotificationBell"/> sağlar; bir ya da birden çok zil aynı merkeze bağlanabilir.
/// <code>
/// var center = new OndaNotificationCenter { ShowToastOnAdd = true };
/// bell.Center = center;
/// center.Add(new OndaNotification("Yeni sipariş", "SS-2026-001187 onay bekliyor", OndaMessageKind.Info));
/// </code>
/// </summary>
public sealed class OndaNotificationCenter
{
    readonly OndaNotificationCollection _items;
    int _max = 100, _suspend;
    bool _dirty, _toast;
    DateTime? _now;

    /// <summary>Merkezi oluşturur.</summary>
    public OndaNotificationCenter() { _items = new OndaNotificationCollection(this); }

    /// <summary>Bildirimler (eklenme sırasıyla; panel zamana göre sıralar).</summary>
    public OndaNotificationCollection Items => _items;

    /// <summary>Listede tutulacak en çok bildirim sayısı (1..10.000). Aşılınca zamanı en eski olanlar atılır.</summary>
    public int MaxItems
    {
        get => _max;
        set { _max = MathX.Clamp(value, 1, 10000); Trim(null); }
    }

    /// <summary>true ise yeni eklenen bildirim ayrıca ekranın köşesinde <see cref="OndaToast"/> olarak da gösterilir.</summary>
    public bool ShowToastOnAdd { get => _toast; set => _toast = value; }

    /// <summary>"Şimdi" kabul edilen an (gruplama ve göreli zaman için). Boşsa sistem saati; demo/test için sabitlenebilir.</summary>
    public DateTime Now { get => _now ?? DateTime.Now; set { _now = value; RaiseChanged(); } }

    /// <summary>Okunmamış bildirim sayısı.</summary>
    public int UnreadCount => _items.Count(i => !i.IsRead);

    /// <summary>Liste ya da bir bildirimin içeriği/okundu durumu değişince.</summary>
    public event EventHandler? Changed;

    /// <summary>Yeni bildirim eklenince (zil bu olayla sallanır).</summary>
    public event EventHandler<OndaNotificationEventArgs>? Added;

    /// <summary>Kullanıcı bir bildirime tıklayınca ya da Enter'a basınca (bildirim okundu olarak işaretlenmiştir).</summary>
    public event EventHandler<OndaNotificationEventArgs>? ItemClick;

    /// <summary>Kullanıcı bildirimin eylem düğmesine basınca (bildirim okundu olarak işaretlenmiştir).</summary>
    public event EventHandler<OndaNotificationEventArgs>? ActionClick;

    /// <summary>Bildirim ekler.</summary>
    public void Add(OndaNotification notification) => _items.Add(notification);

    /// <summary>Bildirimi listeden kaldırır; bulunamazsa false.</summary>
    public bool Remove(OndaNotification notification) => _items.Remove(notification);

    /// <summary>Bildirimi okundu (ya da okunmadı) yapar.</summary>
    public void MarkRead(OndaNotification notification, bool read = true)
    {
        if (notification is null) throw new ArgumentNullException(nameof(notification));
        notification.IsRead = read;
    }

    /// <summary>Hepsini okundu yapar (tek bir <see cref="Changed"/> olayı).</summary>
    public void MarkAllRead()
    {
        _suspend++;
        try { foreach (var n in _items) n.IsRead = true; }
        finally { _suspend--; }
        FlushChanged();
    }

    /// <summary>Bütün bildirimleri siler.</summary>
    public void Clear() => _items.Clear();

    // ---------------- İç akış ----------------

    internal void ItemChanged() => RaiseChanged();

    internal void Inserted(OndaNotification n)
    {
        n.Owner = this;
        n.MeasuredW = -1;
        _suspend++;
        bool kept;
        try { kept = Trim(n); }
        finally { _suspend--; }
        if (kept)
        {
            Added?.Invoke(this, new OndaNotificationEventArgs(n));
            if (_toast) Toast(n);
        }
        _dirty = true;
        FlushChanged();
    }

    internal void Removed(OndaNotification n)
    {
        n.Owner = null;
        RaiseChanged();
    }

    internal void Cleared(OndaNotification[] old)
    {
        foreach (var n in old) n.Owner = null;
        RaiseChanged();
    }

    /// <summary>Sınırı aşan en eski bildirimleri atar; <paramref name="keep"/> hâlâ listede mi döner.</summary>
    bool Trim(OndaNotification? keep)
    {
        _suspend++;
        try
        {
            while (_items.Count > _max)
            {
                var victim = OndaNotificationLogic.Oldest(_items);
                if (victim == null) break;
                _items.Remove(victim);
            }
        }
        finally { _suspend--; }
        FlushChanged();
        return keep == null || _items.Contains(keep);
    }

    void RaiseChanged()
    {
        _dirty = true;
        if (_suspend == 0) FlushChanged();
    }

    void FlushChanged()
    {
        if (_suspend > 0 || !_dirty) return;
        _dirty = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void RaiseItemClick(OndaNotification n)
    {
        if (!n.IsRead) n.IsRead = true;
        ItemClick?.Invoke(this, new OndaNotificationEventArgs(n));
    }

    internal void RaiseActionClick(OndaNotification n)
    {
        if (!n.IsRead) n.IsRead = true;
        ActionClick?.Invoke(this, new OndaNotificationEventArgs(n));
    }

    void Toast(OndaNotification n)
    {
        string message = n.Text.Length > 0 ? n.Text : n.Title;
        string? title = n.Text.Length > 0 && n.Title.Length > 0 ? n.Title : null;
        if (n.ActionText.Length > 0) OndaToast.Show(message, n.Kind, title, (n.ActionText, () => RaiseActionClick(n)));
        else OndaToast.Show(message, n.Kind, title);
    }
}
