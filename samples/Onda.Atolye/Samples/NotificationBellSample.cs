namespace Onda.Atolye.Samples;

sealed class NotificationBellSample : Sample<OndaNotificationBell>
{
    OndaNotificationCenter _center = null!;

    public override string Title => "Bildirim zili";
    public override string Group => "Geri bildirim";
    public override string Summary => "Üst çubuğa konan zil simgesi: okunmamış sayısını rozetle gösterir, tıklanınca bildirim merkezini açılır panel olarak listeler.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Center", "PanelSize", "CloseOnItemClick", "BadgeText" };

    protected override OndaNotificationBell Create(OndaPanel stage)
    {
        _center = new OndaNotificationCenter();
        _center.Add(new OndaNotification("Fatura onaylandı", "FT-2026-0412 numaralı fatura onaylandı.", OndaMessageKind.Success));
        _center.Add(new OndaNotification("Stok azaldı", "Çimento 42,5 kg için stok 20 altına düştü.", OndaMessageKind.Warning));
        _center.Add(new OndaNotification("Yeni mesaj", "Ayşe Demir size bir not bıraktı.", OndaMessageKind.Info));
        var bell = new OndaNotificationBell { Center = _center, Location = new Point(24, 24) };
        stage.Controls.Add(bell);
        return bell;
    }

    [Senaryo("Bildirim ekle", "Merkeze eklenen bildirim rozetteki sayıyı artırır.")]
    void Add()
    {
        _center.Add(new OndaNotification("Sipariş geldi", "Yeni sipariş: 12 kalem.", OndaMessageKind.Info));
        OndaToast.Info("Okunmamış: " + _center.UnreadCount);
    }

    [Senaryo("Paneli kodla aç", "ShowPanel / HidePanel / TogglePanel; IsOpen durumu verir.")]
    void Open() => C.ShowPanel();

    [Senaryo("Panel boyutu", "PanelSize açılır panelin genişlik ve yüksekliğini belirler.")]
    void Size()
    {
        C.PanelSize = new Size(460, 380);
        C.ShowPanel();
    }

    [Senaryo("Tıklayınca kapanmasın", "CloseOnItemClick = false: bildirime tıklanınca panel açık kalır.")]
    void KeepOpen()
    {
        C.CloseOnItemClick = false;
        OndaToast.Success("Bir bildirime tıklayın, panel açık kalacak.");
    }

    [Senaryo("Aç/kapa olayları", "PanelOpened ve PanelClosed olayları.")]
    void Events()
    {
        C.PanelOpened += (_, _) => OndaToast.Info("Panel açıldı");
        C.PanelClosed += (_, _) => OndaToast.Info("Panel kapandı");
        OndaToast.Success("Şimdi zile tıklayıp deneyin.");
    }
}
