using System.Diagnostics.CodeAnalysis;

namespace Onda;

/// <summary>Bir bağlantı açılmak üzere (<see cref="OndaLink.Opening"/>).</summary>
public sealed class OndaLinkOpeningEventArgs : EventArgs
{
    internal OndaLinkOpeningEventArgs(Type recordType, string typeName, object key, string field)
    {
        RecordType = recordType; TypeName = typeName; Key = key; Field = field;
    }

    /// <summary>Kaydın türü.</summary>
    public Type RecordType { get; }

    /// <summary>Türün <see cref="OndaLink.Register{T, TKey}"/> ile verilen adı: "Sipariş".</summary>
    public string TypeName { get; }

    /// <summary>Kaydın anahtarı (tanıtılan türde).</summary>
    public object Key { get; }

    /// <summary>Alanın başlığı; bağlantı yalnız kaydı gösteriyorsa boş. Dışarıdan gelir, yalnız göstermek için kullanın.</summary>
    public string Field { get; }

    /// <summary>true: kayıt açılmaz, kullanıcıya bulunamadığı ya da yetkisi olmadığı söylenir.</summary>
    public bool Cancel { get; set; }
}

/// <summary>
/// Kayıt bağlantısı: Ctrl+Shift+L imlecin bulunduğu kaydın ve alanın bağlantısını panoya koyar. İş arkadaşı metni kopyalayıp kendi
/// programına dönünce altta bir şerit çıkar; "Aç" ya da Ctrl+Shift+O aynı kaydı açar, doğru sekmeye geçer ve alanı parlatır.
/// </summary>
/// <remarks>
/// Bağlantı yalnız gösterir: hiçbir değeri değiştirmez. İçinde kaydın türü, anahtarı ve alanın adı vardır; değer ve kayıt adı yoktur.
/// Pano yalnız program öne gelince ve içeriği değişmişse okunur, bağlantı değilse hemen bırakılır.
/// Her arayüz iş parçacığı ayrı ayarlanır.
/// </remarks>
/// <example>
/// <code>
/// OndaLink.Enable("stoktakip");   // kullanıcı giriş yaptıktan sonra
/// OndaLink.Register("Sipariş", (Siparis s) => s.No, open: no => SiparisForm.Ac(no));
/// </code>
/// </example>
public static class OndaLink
{
    /// <summary>Kısayolları ve pano izlemeyi açar. Oturum açılan programlarda girişten sonra çağırın: bağlantı kayıt açar.</summary>
    /// <param name="scheme">Bağlantının başındaki ad: "stoktakip". Küçük İngilizce harfle başlar; harf, rakam ve <c>+ - .</c> içerir.</param>
    public static void Enable(string scheme) => LinkEngine.Current.Enable(scheme);

    /// <summary>Kısayolları ve pano izlemeyi kapatır (örneğin oturum kapanınca). Kayıt tanımları kalır.</summary>
    public static void Disable() => LinkEngine.Current.Disable();

    /// <summary>Açık mı.</summary>
    public static bool IsEnabled => LinkEngine.Current.Enabled;

    /// <summary>Bağlantıyı kopyalayan kısayol (varsayılan Ctrl+Shift+L).</summary>
    public static Keys Shortcut { get => LinkEngine.Current.Shortcut; set => LinkEngine.Current.Shortcut = value; }

    /// <summary>Panodaki bağlantıyı açan kısayol (varsayılan Ctrl+Shift+O).</summary>
    public static Keys OpenShortcut { get => LinkEngine.Current.OpenShortcut; set => LinkEngine.Current.OpenShortcut = value; }

    /// <summary>
    /// Açık olan firma, şube ya da yıl: "Merkez 2026". Bağlantıya yazılır; karşı tarafta başkası açıksa kayıt açılmaz, nedeni söylenir.
    /// 1042 numaralı sipariş başka firmada başka bir siparişse mutlaka verin.
    /// </summary>
    public static string? Scope { get => LinkEngine.Current.Scope; set => LinkEngine.Current.Scope = value; }

    /// <summary>Program öne gelince panodaki bağlantı şeritte önerilsin mi (varsayılan açık). Kapalıyken pano yalnız <see cref="OpenShortcut"/> ile okunur.</summary>
    public static bool WatchClipboard { get => LinkEngine.Current.WatchClipboard; set => LinkEngine.Current.WatchClipboard = value; }

    /// <summary>
    /// Bir kayıt türünü tanıtır. Tanım <see cref="OndaTrail"/> ile ortaktır: birine yapılan ötekinde de geçerlidir.
    /// </summary>
    /// <param name="name">Türün kullanıcıya görünen adı: "Sipariş".</param>
    /// <param name="key">Kaydın değişmeyen anahtarı. Bağlantıya metin, sayı ve <see cref="Guid"/> konabilir.</param>
    /// <param name="title"><see cref="OndaTrail"/> listesinde görünen ad. Bağlantıya yazılmaz.</param>
    /// <param name="open">
    /// Kaydı ekranda açar; <c>ShowDialog</c> kullanabilir. Anahtar dışarıdan gelir: kullanıcının yetkisini burada ya da
    /// <see cref="Opening"/> ile denetleyin. Verilmezse kayıt yalnız açık bir listede gösterilir.
    /// </param>
    public static void Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string?>? title = null, Action<TKey>? open = null) where T : class =>
        OndaTrail.Register(name, key, title, open);

    /// <summary>
    /// Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır.
    /// <see cref="OndaEditForm{T}"/> bunu kendisi yapar. <see cref="OndaTrail.SetRecord"/> ile aynıdır.
    /// </summary>
    public static void SetRecord(Control root, object? record) => OndaTrail.SetRecord(root, record);

    /// <summary>İmlecin bulunduğu kaydın ve alanın bağlantısını panoya koyar (menü için). Kayıt yoksa false.</summary>
    public static bool Copy() => LinkEngine.Current.Copy();

    /// <summary>Verilen kaydın bağlantısını panoya koyar.</summary>
    /// <param name="record">Türü tanıtılmış kayıt.</param>
    /// <param name="field">Alanın başlığı; verilmezse yalnız kayıt.</param>
    public static bool Copy(object record, string? field = null) => LinkEngine.Current.Copy(record ?? throw new ArgumentNullException(nameof(record)), field);

    /// <summary>Kaydın bağlantı metnini üretir (e-postaya ya da bildirime koymak için). Türü tanıtılmamışsa ya da kayıt anahtar almamışsa null.</summary>
    /// <param name="record">Türü tanıtılmış kayıt.</param>
    /// <param name="field">Alanın başlığı; verilmezse yalnız kayıt.</param>
    public static string? Create(object record, string? field = null) => LinkEngine.Current.Create(record ?? throw new ArgumentNullException(nameof(record)), field);

    /// <summary>Metindeki bağlantıyı açar. Bağlantı yoksa, tanınmadıysa ya da izin verilmediyse kullanıcıya söyler ve false döner.</summary>
    /// <param name="text">Bağlantı ya da içinde bağlantı geçen metin.</param>
    public static bool Open(string text) => LinkEngine.Current.Open(text);

    /// <summary>Panodaki bağlantıyı açar (menü için).</summary>
    public static bool OpenClipboard() => LinkEngine.Current.OpenClipboard();

    /// <summary>Metindeki bağlantıyı açmadan şeritte önerir (program içi mesaj geldiğinde gibi). Bağlantı yoksa false.</summary>
    /// <param name="text">Bağlantı ya da içinde bağlantı geçen metin.</param>
    public static bool Offer(string text) => LinkEngine.Current.Offer(text);

    /// <summary>Bağlantı açılmadan önce: yetkiyi burada denetleyin.</summary>
    [SuppressMessage("Design", "CA1003", Justification = "Statik olay, gönderen yok")]
    public static event EventHandler<OndaLinkOpeningEventArgs>? Opening
    {
        add => LinkEngine.Current.Opening += value;
        remove => LinkEngine.Current.Opening -= value;
    }

    /// <summary>
    /// Alan, sizin gösterip gizlediğiniz bir bölümde: bölümü gösterin. <see cref="OndaTrail.RevealRequested"/> ile aynı olaydır.
    /// Programın gizlediği alanın kendisi için gelmez.
    /// </summary>
    [SuppressMessage("Design", "CA1003", Justification = "Statik olay, gönderen yok")]
    public static event EventHandler<OndaRevealEventArgs>? RevealRequested
    {
        add => OndaTrail.RevealRequested += value;
        remove => OndaTrail.RevealRequested -= value;
    }
}
