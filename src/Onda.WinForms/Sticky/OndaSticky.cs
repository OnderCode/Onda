namespace Onda;

/// <summary>
/// Yapışkan not: Shift+F2 bulunulan alana not bırakır ("öğleden önce arama"). Notlu alanın köşesi kıvrılır; kaydı açan herkes notu
/// o alanın yanında okur. Tabloda da aynı hücrenin köşesi kıvrıktır.
/// </summary>
/// <remarks>
/// Kaydı tanıtmak yeter: o kaydı gösteren bütün formlar ve tablolar notları kendiliğinden gösterir. Tanım <see cref="OndaTrail"/> ve
/// <see cref="OndaLink"/> ile ortaktır. Notların nerede duracağına <see cref="IOndaStickyStore"/> karar verir.
/// Her arayüz iş parçacığı ayrı ayarlanır.
/// </remarks>
/// <example>
/// <code>
/// OndaSticky.Enable(new OndaStickyFolder(@"\\sunucu\ortak\notlar"), () => oturum.AdSoyad);
/// OndaSticky.Register("Cari", (Cari c) => c.Id);
/// </code>
/// </example>
public static class OndaSticky
{
    /// <summary>Notları açar ve okur. Oturum açılan programlarda girişten sonra çağırın; firma değişince o firmanın yeriyle yeniden çağırın.</summary>
    /// <param name="store">Notların durduğu yer: hazır <see cref="OndaStickyFolder"/> ya da kendi yazdığınız.</param>
    /// <param name="user">Notu yazan olarak görünecek ad. Yazan kendi notunu düzenleyebilir.</param>
    public static void Enable(IOndaStickyStore store, Func<string?> user) =>
        StickyEngine.Current.Enable(store ?? throw new ArgumentNullException(nameof(store)), user ?? throw new ArgumentNullException(nameof(user)));

    /// <summary>Notları kapatır (örneğin oturum kapanınca). Saklanan notlara dokunmaz.</summary>
    public static void Disable() => StickyEngine.Current.Disable();

    /// <summary>Açık mı.</summary>
    public static bool IsEnabled => StickyEngine.Current.Enabled;

    /// <summary>Bulunulan alanın notunu açan, yoksa yeni not yazdıran kısayol (varsayılan Shift+F2).</summary>
    public static Keys Shortcut { get => StickyEngine.Current.Shortcut; set => StickyEngine.Current.Shortcut = value; }

    /// <summary>Penceredeki sonraki nota götüren kısayol (varsayılan Ctrl+Shift+F2).</summary>
    public static Keys NextShortcut { get => StickyEngine.Current.NextShortcut; set => StickyEngine.Current.NextShortcut = value; }

    /// <summary>Notlu alana girince not kendiliğinden açılsın mı (varsayılan açık). Yazmaya başlayınca kapanır.</summary>
    public static bool ShowOnFocus { get => StickyEngine.Current.ShowOnFocus; set => StickyEngine.Current.ShowOnFocus = value; }

    /// <summary>Kullanıcı bu notu kaldırabilir mi. Verilmezse herkes her notu kaldırabilir; false dönen notta "Tamam" düğmesi çıkmaz.</summary>
    public static Func<OndaStickyNote, bool>? CanRemove { get => StickyEngine.Current.CanRemove; set => StickyEngine.Current.CanRemove = value; }

    /// <summary>Not bırakılabilecek bir kayıt türünü tanıtır. <see cref="OndaTrail"/> ya da <see cref="OndaLink"/> ile tanıttıysanız gerekmez.</summary>
    /// <param name="name">Türün kullanıcıya görünen adı: "Cari".</param>
    /// <param name="key">Kaydın değişmeyen anahtarı: metin, sayı ya da <see cref="Guid"/>.</param>
    public static void Register<T, TKey>(string name, Func<T, TKey> key) where T : class => OndaTrail.Register(name, key);

    /// <summary>
    /// Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır.
    /// <see cref="OndaEditForm{T}"/> bunu kendisi yapar. <see cref="OndaTrail.SetRecord"/> ile aynıdır.
    /// </summary>
    public static void SetRecord(Control root, object? record) => OndaTrail.SetRecord(root, record);

    /// <summary>
    /// Alanın notlardaki adını verir: tablodaki kolonun <c>Field</c>'ı ile aynı yazın ("Telefon"), not ikisinde de aynı yerde görünür.
    /// Verilmezse veri bağının ya da kontrolün adı kullanılır, o da tutmazsa başlığı aynı olan alan bulunur.
    /// </summary>
    public static void SetField(Control control, string name) =>
        StickyEngine.Current.SetField(control ?? throw new ArgumentNullException(nameof(control)), name?.Trim() ?? "");

    /// <summary>İmlecin bulunduğu alanın notunu açar, not yoksa yenisini yazdırır (menü ve düğme için). Kaydın alanında değilse false.</summary>
    public static bool Edit() => StickyEngine.Current.Edit();

    /// <summary>Verilen alanın ya da tablonun seçili hücresinin notunu açar, not yoksa yenisini yazdırır.</summary>
    public static bool Edit(Control control) => StickyEngine.Current.Edit(control ?? throw new ArgumentNullException(nameof(control)));

    /// <summary>Penceredeki sonraki nota gider, kapalı sekmedeyse sekmeyi açar. Not yoksa false.</summary>
    public static bool Next() => StickyEngine.Current.Next();

    /// <summary>Koddan not bırakır. Saklanamazsa kullanıcıya söylenir ve null döner.</summary>
    /// <param name="record">Türü tanıtılmış kayıt.</param>
    /// <param name="field">Alanın koddaki adı ya da başlığı.</param>
    /// <param name="text">Not; uzunsa <see cref="OndaStickyNote.MaxTextLength"/> harfte kesilir.</param>
    /// <param name="until">Görüneceği son gün; verilmezse kaldırılana kadar durur.</param>
    public static OndaStickyNote? Add(object record, string field, string text, DateTime? until = null) =>
        StickyEngine.Current.Add(record ?? throw new ArgumentNullException(nameof(record)), field ?? "", text ?? "", until);

    /// <summary>Kaydın bugün görünen notları, yenisi önde.</summary>
    public static IReadOnlyList<OndaStickyNote> Notes(object record) =>
        StickyEngine.Current.Notes(record ?? throw new ArgumentNullException(nameof(record)));

    /// <summary>Notları yeniden okur. Pencere değişince kendiliğinden okunur; başkasının yazdığını hemen görmek için çağırın.</summary>
    public static void Refresh() => StickyEngine.Current.Refresh();
}
