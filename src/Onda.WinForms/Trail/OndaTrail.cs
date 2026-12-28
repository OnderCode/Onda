using System.Diagnostics.CodeAnalysis;

namespace Onda;

/// <summary>Kullanıcının değiştirdiği bir yer: hangi kaydın hangi alanı.</summary>
public sealed class OndaTrailPlace
{
    internal OndaTrailPlace() { }

    /// <summary>Kaydın adı ("Ürün Koli 40x30"); kayıt bilinmiyorsa sayfanın ya da pencerenin başlığı.</summary>
    public string Record { get; internal set; } = "";

    /// <summary>Alanın başlığı.</summary>
    public string Field { get; internal set; } = "";

    /// <summary>Değişiklikten önceki değerin ekrandaki yazılışı; bilinmiyorsa null.</summary>
    public string? OldText { get; internal set; }

    /// <summary>Son değerin ekrandaki yazılışı; bilinmiyorsa null (örneğin değişiklikten vazgeçildi).</summary>
    public string? NewText { get; internal set; }

    /// <summary>Son değişikliğin zamanı.</summary>
    public DateTime Time { get; internal set; }

    internal WeakReference<Control> Target = null!;
    /// <summary>Alan kapanıp yeniden açılan pencerede de tanınsın diye: tür, ad ve başlık.</summary>
    internal string TargetId = "";
    /// <summary>Tablo hücresiyse kolonun alanı.</summary>
    internal string? Column;
    /// <summary>Tablo hücresiyse satır.</summary>
    internal TrailRecord? Row;
    /// <summary>Alanın içinde bulunduğu formun gösterdiği kayıt.</summary>
    internal TrailRecord? Owner;
    internal string? PageKey;
    internal object? PageParameter;

    /// <inheritdoc />
    public override string ToString() => Record.Length > 0 ? Record + " · " + Field : Field;
}

/// <summary><see cref="OndaTrail.RevealRequested"/> olayının bilgisi.</summary>
public sealed class OndaTrailRevealEventArgs : EventArgs
{
    internal OndaTrailRevealEventArgs(Control control) => Control = control;

    /// <summary>Görünür olması gereken kontrol. İçinde bulunduğu sayfayı ya da bölümü gösterin.</summary>
    public Control Control { get; }
}

/// <summary>
/// Son değiştirilen alanlara tek tuşla döner: doğru pencere, doğru kayıt, doğru alan. Ctrl+Shift+Backspace son yere gider;
/// Ctrl+Shift basılı tutulursa son yerler liste olarak açılır, her Backspace bir alta iner, bırakınca gider.
/// Kullanıcının Onda alanlarında ve tablo hücrelerinde elle yaptığı değişiklikler izlenir; koddan yüklenen değerler ve parola alanları izlenmez.
/// </summary>
/// <remarks>Her arayüz iş parçacığının kendi geçmişi vardır. Geçmiş yalnız bellekte durur.</remarks>
/// <example>
/// <code>
/// OndaTrail.Enable();
/// OndaTrail.Register("Ürün", (Urun u) => u.Kod, title: u => u.Ad, open: kod => UrunForm.Ac(kod));
/// </code>
/// </example>
public static class OndaTrail
{
    /// <summary>İzlemeyi ve kısayolu bu arayüz iş parçacığındaki bütün pencerelerde açar. Program açılırken bir kez çağırın.</summary>
    public static void Enable() => TrailEngine.Current.SetEnabled(true);

    /// <summary>İzlemeyi ve kısayolu kapatır; geçmişi siler. Kayıt tanımları kalır.</summary>
    public static void Disable() => TrailEngine.Current.SetEnabled(false);

    /// <summary>İzleme açık mı.</summary>
    public static bool IsEnabled => TrailEngine.Current.Enabled;

    /// <summary>
    /// Geri dönme kısayolu (varsayılan Ctrl+Shift+Backspace). Ctrl, Alt ya da Shift içermeyen bir tuşta liste açılmaz, her basış bir adım geri gider.
    /// </summary>
    public static Keys Shortcut { get => TrailEngine.Current.Shortcut; set => TrailEngine.Current.Shortcut = value; }

    /// <summary>Hatırlanan en çok yer sayısı (varsayılan 20).</summary>
    public static int Capacity { get => TrailEngine.Current.History.Capacity; set => TrailEngine.Current.History.Capacity = value; }

    /// <summary>Listede eski ve yeni değer yazılsın mı (varsayılan açık). Ekranı başkalarının gördüğü yerlerde kapatın.</summary>
    public static bool ShowValues { get => TrailEngine.Current.ShowValues; set => TrailEngine.Current.ShowValues = value; }

    /// <summary>Dönülebilecek yerler, en yeniden eskiye.</summary>
    public static IReadOnlyList<OndaTrailPlace> Places => TrailEngine.Current.Reachable();

    /// <summary>
    /// Bir kayıt türünü tanıtır. Kayıt anahtarıyla saklanır: liste yenilense de aynı kayıt bulunur, penceresi kapandıysa
    /// <paramref name="open"/> ile yeniden açılır.
    /// </summary>
    /// <param name="name">Türün kullanıcıya görünen adı: "Ürün", "Cari".</param>
    /// <param name="key">Kaydın değişmeyen anahtarı.</param>
    /// <param name="title">Listede görünen ad; verilmezse anahtar yazılır.</param>
    /// <param name="open">Kaydı ekranda açar. <c>ShowDialog</c> kullanabilir. Verilmezse kapanmış pencereye dönülemez.</param>
    public static void Register<T, TKey>(string name, Func<T, TKey> key, Func<T, string?>? title = null, Action<TKey>? open = null) where T : class
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        TrailEngine.Current.Register(new TrailType(typeof(T), name ?? "", o => key((T)o),
            title == null ? null : o => title((T)o), open == null ? null : k => open((TKey)k!)));
    }

    /// <summary>
    /// Kendi formunuzun ya da panelinizin hangi kaydı gösterdiğini söyler; kayıt değişince yeniden çağırın, null kaldırır.
    /// <see cref="OndaEditForm{T}"/> bunu kendisi yapar. Kaydı olmayan bir bölüme ad vermek için düz yazı da verilebilir ("Ayarlar").
    /// </summary>
    public static void SetRecord(Control root, object? record) => TrailEngine.Current.SetRecord(root ?? throw new ArgumentNullException(nameof(root)), record);

    /// <summary>Bu kontroldeki ve içindekilerdeki değişiklikler hatırlanmaz.</summary>
    public static void Ignore(Control control) => TrailEngine.Current.Ignore(control ?? throw new ArgumentNullException(nameof(control)));

    /// <summary>Son değiştirilen yere döner; imleç zaten oradaysa bir öncekine. Dönülecek yer yoksa false.</summary>
    public static bool GoBack() => TrailEngine.Current.GoBack();

    /// <summary>Son yerlerin listesini açar (menü ya da düğme için). Enter gider, Esc kapatır.</summary>
    public static void ShowList() => TrailEngine.Current.OpenList(held: false);

    /// <summary>Hatırlanan yerleri siler (örneğin kullanıcı değişince).</summary>
    public static void Clear() => TrailEngine.Current.Clear();

    /// <summary>
    /// Dönülecek alan kapalı bir sayfada kaldı: sayfayı gösterin. <see cref="OndaShell"/>, <see cref="OndaTabs"/> ve
    /// <see cref="OndaAccordion"/> kendiliğinden açılır; yalnız kendi sayfa geçişiniz varsa gerekir.
    /// </summary>
    [SuppressMessage("Design", "CA1003", Justification = "Statik olay, gönderen yok")]
    public static event EventHandler<OndaTrailRevealEventArgs>? RevealRequested
    {
        add => TrailEngine.Current.RevealRequested += value;
        remove => TrailEngine.Current.RevealRequested -= value;
    }
}
