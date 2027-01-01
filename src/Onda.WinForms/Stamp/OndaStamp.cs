namespace Onda;

/// <summary>
/// Kaşe: Ctrl+Shift+D ile kayda "ONAYLANDI" gibi bir kaşe basılır. Basanın adı ve tarihi üstünde kalır, kaydı açan herkes görür;
/// tabloda seçilen kolonda küçüğü durur.
/// </summary>
/// <remarks>
/// Kaydı tanıtmak yeter: o kaydı gösteren bütün formlar kaşeyi kendiliğinden gösterir. Tanım <see cref="OndaTrail"/>, <see cref="OndaLink"/>
/// ve <see cref="OndaSticky"/> ile ortaktır. Kaşe imza yerine geçmez. Her arayüz iş parçacığı ayrı ayarlanır.
/// </remarks>
/// <example>
/// <code>
/// OndaStamp.Enable(new OndaStampFolder(@"\\sunucu\ortak\kaseler"), () => oturum.AdSoyad);
/// OndaStamp.Register("Talep", (Talep t) => t.No);
/// OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success, canUse: r => yetki.Onaylar);
/// </code>
/// </example>
public static class OndaStamp
{
    /// <summary>Kaşeleri açar ve okur. Oturum açılan programlarda girişten sonra çağırın; firma değişince o firmanın yeriyle yeniden çağırın.</summary>
    /// <param name="store">Kaşelerin durduğu yer: hazır <see cref="OndaStampFolder"/> ya da kendi yazdığınız.</param>
    /// <param name="user">Kaşenin üstünde basan olarak görünecek ad. Basan kendi kaşesini kaldırabilir.</param>
    public static void Enable(IOndaStampStore store, Func<string?> user) =>
        StampEngine.Current.Enable(store ?? throw new ArgumentNullException(nameof(store)), user ?? throw new ArgumentNullException(nameof(user)));

    /// <summary>Kaşeleri kapatır (örneğin oturum kapanınca). Saklananlara ve tanımlara dokunmaz.</summary>
    public static void Disable() => StampEngine.Current.Disable();

    /// <summary>Açık mı.</summary>
    public static bool IsEnabled => StampEngine.Current.Enabled;

    /// <summary>Kaşe menüsünü açan kısayol (varsayılan Ctrl+Shift+D).</summary>
    public static Keys Shortcut { get => StampEngine.Current.Shortcut; set => StampEngine.Current.Shortcut = value; }

    /// <summary>Basılabilecek bir kaşe tanımlar; menüde tanımlandığı sırayla çıkar. Aynı ad yeniden tanımlanırsa yerine geçer.</summary>
    /// <param name="name">Kaşenin üstünde yazan, en çok <see cref="OndaStampMark.MaxNameLength"/> harf: "ONAYLANDI".</param>
    /// <param name="kind">Mürekkebin rengi; temadan gelir.</param>
    /// <param name="canUse">Kullanıcı bu kaşeyi bu kayda basabilir mi. Verilmezse herkes basabilir; false dönerse menüde görünmez.</param>
    public static void Define(string name, OndaMessageKind kind = OndaMessageKind.Info, Func<object, bool>? canUse = null) =>
        StampEngine.Current.Define(name, kind, canUse);

    /// <summary>Kullanıcı bu kaşeyi kaldırabilir mi. Verilmezse yalnız basan kaldırabilir.</summary>
    public static Func<OndaStampMark, bool>? CanRemove { get => StampEngine.Current.CanRemove; set => StampEngine.Current.CanRemove = value; }

    /// <summary>Kullanıcı kaşe basıyor, daha saklanmadı. Engellemek için <see cref="OndaStampingEventArgs.Cancel"/> çağırın.</summary>
    public static event EventHandler<OndaStampingEventArgs>? Stamping
    {
        add => StampEngine.Current.Stamping += value;
        remove => StampEngine.Current.Stamping -= value;
    }

    /// <summary>Kullanıcı kaşe bastı ya da kaldırdığını geri aldı; kaşe saklandı. Kaydın durumunu burada değiştirin.</summary>
    public static event EventHandler<OndaStampEventArgs>? Stamped
    {
        add => StampEngine.Current.Stamped += value;
        remove => StampEngine.Current.Stamped -= value;
    }

    /// <summary>Kullanıcı kaşeyi kaldırdı ya da bastığını geri aldı.</summary>
    public static event EventHandler<OndaStampEventArgs>? Removed
    {
        add => StampEngine.Current.Removed += value;
        remove => StampEngine.Current.Removed -= value;
    }

    /// <summary>Kaşelenebilecek bir kayıt türünü tanıtır. <see cref="OndaTrail"/>, <see cref="OndaLink"/> ya da <see cref="OndaSticky"/> ile tanıttıysanız gerekmez.</summary>
    /// <param name="name">Türün kullanıcıya görünen adı: "Talep".</param>
    /// <param name="key">Kaydın değişmeyen anahtarı: metin, sayı ya da <see cref="Guid"/>.</param>
    /// <param name="title">Kaydı anlatan metin; verilmezse anahtar yazılır.</param>
    public static void Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string?>? title = null) where T : class => OndaTrail.Register(name, key, title);

    /// <summary>
    /// Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır.
    /// <see cref="OndaEditForm{T}"/> bunu kendisi yapar. <see cref="OndaTrail.SetRecord"/> ile aynıdır.
    /// </summary>
    public static void SetRecord(Control root, object? record) => OndaTrail.SetRecord(root, record);

    /// <summary>Tabloda kaşelerin görüneceği kolon; yeni kaşe öndedir. Kaşe yazının üstüne gelmesin diye boş bir kolon ayırın. Boş ad kaldırır.</summary>
    /// <param name="grid">Satırları tanıtılmış türden olan tablo.</param>
    /// <param name="field">Kolonun <c>Field</c>'ı; kayıtta karşılığı olması gerekmez.</param>
    public static void ShowIn(OndaGrid grid, string field) =>
        StampEngine.Current.ShowIn(grid ?? throw new ArgumentNullException(nameof(grid)), field?.Trim() ?? "");

    /// <summary>Bulunulan kaydın kaşe menüsünü açar (düğme ve menü için). Kayıt yoksa false.</summary>
    public static bool Show() => StampEngine.Current.Show(null);

    /// <summary>Verilen kontrolün içinde durduğu kaydın ya da tablodaki seçili satırın kaşe menüsünü kontrolün altında açar.</summary>
    public static bool Show(Control control) => StampEngine.Current.Show(control ?? throw new ArgumentNullException(nameof(control)));

    /// <summary>Koddan kaşe basar; izin sorulmaz, olaylar çalışmaz. Aynı kişinin aynı kaşesi varsa o döner. Saklanamazsa kullanıcıya söylenir ve null döner.</summary>
    /// <param name="record">Türü tanıtılmış kayıt.</param>
    /// <param name="name">Kaşenin adı.</param>
    public static OndaStampMark? Add(object record, string name) =>
        StampEngine.Current.Add(record ?? throw new ArgumentNullException(nameof(record)), name ?? "");

    /// <summary>Koddan kaşe kaldırır; izin sorulmaz, olaylar çalışmaz. Saklanan yerden kaldırılamazsa false.</summary>
    public static bool Remove(OndaStampMark stamp) => StampEngine.Current.Delete(stamp ?? throw new ArgumentNullException(nameof(stamp)));

    /// <summary>Kaydın kaşeleri, yenisi önde.</summary>
    public static IReadOnlyList<OndaStampMark> Marks(object record) =>
        StampEngine.Current.Marks(record ?? throw new ArgumentNullException(nameof(record)));

    /// <summary>Kaşeleri yeniden okur. Pencere değişince kendiliğinden okunur; başkasının bastığını hemen görmek için çağırın.</summary>
    public static void Refresh() => StampEngine.Current.Refresh();
}
