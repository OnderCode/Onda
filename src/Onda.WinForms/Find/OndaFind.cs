using System.Diagnostics.CodeAnalysis;

namespace Onda;

/// <summary>
/// Pencerede arama: Ctrl+F sağ üstte küçük bir çubuk açar; alan adlarında, değerlerde, düğme ve onay kutusu yazılarında, tablo
/// başlıklarında ve hücrelerinde arar. Kapalı <see cref="OndaTabs"/> sekmeleri ve <see cref="OndaAccordion"/> bölümleri de aranır,
/// başlıklarında kaç sonuç olduğu görünür. Enter sonrakine gider ve gerekirse sekmeyi açar; Esc kapatır, imleç bulunan yerde kalır.
/// </summary>
/// <remarks>
/// Parola değerleri, programın gizlediği alanlar, filtreye takılan satırlar ve <see cref="OndaShell"/>'in açık olmayan sayfaları aranmaz.
/// Sunucu kipindeki tabloda yalnız başlıklar aranır.
/// </remarks>
/// <example>
/// <code>
/// OndaFind.Enable();             // program açılırken bir kez
/// OndaFind.Show(this, "vade");   // düğmeden açmak için
/// </code>
/// </example>
public static class OndaFind
{
    /// <summary>
    /// Kısayolu bu arayüz iş parçacığındaki bütün pencerelerde açar. Program açılırken bir kez çağırın.
    /// Odak filtre satırı olan bir tablodaysa ilk Ctrl+F filtreye, ikincisi aramaya gider; <see cref="OndaCodeEditor"/> kendi aramasını kullanır.
    /// </summary>
    public static void Enable() => FindEngine.Current.SetEnabled(true);

    /// <summary>Kısayolu kapatır; açık aramayı da kapatır. <see cref="Show"/> çalışmayı sürdürür.</summary>
    public static void Disable() => FindEngine.Current.SetEnabled(false);

    /// <summary>Kısayol açık mı.</summary>
    public static bool IsEnabled => FindEngine.Current.Enabled;

    /// <summary>Aramayı açan kısayol (varsayılan Ctrl+F).</summary>
    public static Keys Shortcut { get => FindEngine.Current.Shortcut; set => FindEngine.Current.Shortcut = value; }

    /// <summary>Kontrolün penceresinde aramayı açar (düğme ya da menü için). Açıksa kutuya geçer.</summary>
    /// <param name="control">Form ya da içindeki herhangi bir kontrol.</param>
    /// <param name="query">Aranacak metin; null ise seçili metin ya da son aranan.</param>
    public static void Show(Control control, string? query = null) =>
        FindEngine.Current.Show(control ?? throw new ArgumentNullException(nameof(control)), query);

    /// <summary>Açık aramayı kapatır; imleç bulunan yere, yoksa aramadan önceki yerine gider.</summary>
    public static void Close() => FindEngine.Current.Close(true);

    /// <summary>Bu kontrol ve içindekiler aranmaz.</summary>
    public static void Ignore(Control control) => FindEngine.Current.Mark(control ?? throw new ArgumentNullException(nameof(control)), search: false);

    /// <summary>
    /// Gizliyken de aranacak bölüm: kendi sayfa geçişinizle gösterip gizlediğiniz panel gibi. Sonuca gidilirken
    /// <see cref="RevealRequested"/> gelir. Yetkisi olmadığı için gizlenen alanlarda kullanmayın.
    /// </summary>
    public static void Include(Control control) => FindEngine.Current.Mark(control ?? throw new ArgumentNullException(nameof(control)), search: true);

    /// <summary>Sonuç, <see cref="Include"/> ile tanıtılan gizli bir bölümde: bölümü gösterin.</summary>
    [SuppressMessage("Design", "CA1003", Justification = "Statik olay, gönderen yok")]
    public static event EventHandler<OndaRevealEventArgs>? RevealRequested
    {
        add => FindEngine.Current.RevealRequested += value;
        remove => FindEngine.Current.RevealRequested -= value;
    }
}
