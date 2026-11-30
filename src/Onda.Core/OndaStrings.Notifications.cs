namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Bildirim panelinin başlığı.</summary>
    public string NotifTitle { get; set; } = "Bildirimler";

    /// <summary>"Tümünü okundu say" bağlantısı.</summary>
    public string NotifMarkAllRead { get; set; } = "Tümünü okundu say";

    /// <summary>"Tümü" sekmesi.</summary>
    public string NotifTabAll { get; set; } = "Tümü";

    /// <summary>"Okunmamış" sekmesi; {0} yerine okunmamış sayısı gelir.</summary>
    public string NotifTabUnreadFormat { get; set; } = "Okunmamış ({0})";

    /// <summary>Bugünün grup başlığı.</summary>
    public string NotifGroupToday { get; set; } = "Bugün";

    /// <summary>Dünün grup başlığı.</summary>
    public string NotifGroupYesterday { get; set; } = "Dün";

    /// <summary>Son bir haftanın grup başlığı.</summary>
    public string NotifGroupThisWeek { get; set; } = "Bu hafta";

    /// <summary>Daha eski bildirimlerin grup başlığı.</summary>
    public string NotifGroupEarlier { get; set; } = "Daha önce";

    /// <summary>Hiç bildirim yokken başlık.</summary>
    public string NotifEmptyTitle { get; set; } = "Yeni bildirim yok";

    /// <summary>Hiç bildirim yokken açıklama.</summary>
    public string NotifEmptyText { get; set; } = "Yeni bir gelişme olduğunda burada görünecek.";

    /// <summary>Okunmamış sekmesi boşken başlık.</summary>
    public string NotifEmptyUnreadTitle { get; set; } = "Okunmamış bildirim yok";

    /// <summary>Okunmamış sekmesi boşken açıklama.</summary>
    public string NotifEmptyUnreadText { get; set; } = "Hepsini okudunuz.";

    /// <summary>Satırdaki "okundu işaretle" düğmesinin ipucu.</summary>
    public string NotifMarkRead { get; set; } = "Okundu işaretle";

    /// <summary>Satırdaki "okunmadı işaretle" düğmesinin ipucu.</summary>
    public string NotifMarkUnread { get; set; } = "Okunmadı işaretle";

    /// <summary>Satırdaki "kaldır" düğmesinin ipucu.</summary>
    public string NotifRemove { get; set; } = "Kaldır";

    /// <summary>Zil düğmesinin ekran okuyucu adı (okunmamış yokken).</summary>
    public string NotifBellName { get; set; } = "Bildirimler";

    /// <summary>Zil düğmesinin ekran okuyucu adı; {0} yerine okunmamış sayısı gelir.</summary>
    public string NotifBellNameFormat { get; set; } = "Bildirimler, {0} okunmamış";

    /// <summary>Bildirim listesinin ekran okuyucu adı.</summary>
    public string NotifListName { get; set; } = "Bildirim listesi";

    /// <summary>Okunmamış satırın ekran okuyucu eki.</summary>
    public string NotifUnreadState { get; set; } = "okunmamış";

    partial void EnglishNotifications()
    {
        NotifTitle = "Notifications";
        NotifMarkAllRead = "Mark all as read";
        NotifTabAll = "All";
        NotifTabUnreadFormat = "Unread ({0})";
        NotifGroupToday = "Today";
        NotifGroupYesterday = "Yesterday";
        NotifGroupThisWeek = "This week";
        NotifGroupEarlier = "Earlier";
        NotifEmptyTitle = "No new notifications";
        NotifEmptyText = "You'll see updates here when something happens.";
        NotifEmptyUnreadTitle = "No unread notifications";
        NotifEmptyUnreadText = "You're all caught up.";
        NotifMarkRead = "Mark as read";
        NotifMarkUnread = "Mark as unread";
        NotifRemove = "Remove";
        NotifBellName = "Notifications";
        NotifBellNameFormat = "Notifications, {0} unread";
        NotifListName = "Notification list";
        NotifUnreadState = "unread";
    }
}
