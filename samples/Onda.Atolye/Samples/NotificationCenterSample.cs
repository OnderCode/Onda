namespace Onda.Atolye.Samples;

sealed class NotificationCenterSample : ActionSample
{
    OndaNotificationCenter _center = null!;
    OndaNotificationBell _bell = null!;

    public override string Title => "Bildirim merkezi";
    public override string Group => "Geri bildirim";
    public override string Summary => "Bildirimlerin tutulduğu model: ekleme, okundu işaretleme, silme ve olaylar. Zil (OndaNotificationBell) bu merkeze bağlanır; merkez bir kontrol değildir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaNotificationCenter);

    public override void Build(OndaPanel stage)
    {
        _center = new OndaNotificationCenter { MaxItems = 20 };
        _bell = new OndaNotificationBell { Center = _center, Location = new Point(24, 24) };
        stage.Controls.Add(_bell);
        stage.Controls.Add(new OndaLabel
        {
            Text = "Zile tıklayın; senaryolar merkezin içeriğini değiştirir.",
            Style = OndaLabelStyle.Muted,
            Location = new Point(76, 32),
            AutoSize = true,
        });
        _center.Add(new OndaNotification("Hoş geldiniz", "Bildirimler burada listelenir.", OndaMessageKind.Info));
    }

    [Senaryo("Bildirim ekle", "OndaNotification: başlık, metin, tür (Info/Success/Warning/Error) ve gönderen.")]
    void Add() => _center.Add(new OndaNotification("Ödeme alındı", "Ege Yapı'dan 18.400 ₺ tahsil edildi.", OndaMessageKind.Success)
    {
        Sender = "Muhasebe",
    });

    [Senaryo("Eylem düğmeli bildirim", "ActionText verilince bildirimde düğme çıkar; ActionClick olayı gelir.")]
    void WithAction()
    {
        _center.ActionClick += (_, e) => OndaToast.Info(e.Notification.Title + " için eylem seçildi.");
        _center.Add(new OndaNotification("Fatura vadesi yaklaştı", "3 gün içinde ödenmeli.", OndaMessageKind.Warning)
        {
            ActionText = "Öde",
        });
    }

    [Senaryo("Eklenince toast göster", "ShowToastOnAdd = true: yeni bildirim ayrıca ekranda kısa süre belirir.")]
    void ToastOnAdd()
    {
        _center.ShowToastOnAdd = true;
        _center.Add(new OndaNotification("Yedekleme bitti", "Tüm veriler yedeklendi.", OndaMessageKind.Success));
    }

    [Senaryo("Hepsini okundu yap", "MarkAllRead ve UnreadCount: rozet sayısı sıfırlanır.")]
    void MarkAll()
    {
        _center.MarkAllRead();
        OndaToast.Info("Okunmamış: " + _center.UnreadCount);
    }

    [Senaryo("Olayları dinle", "Added, ItemClick ve Changed olayları.")]
    void Events()
    {
        _center.Added += (_, e) => OndaToast.Info("Eklendi: " + e.Notification.Title);
        _center.ItemClick += (_, e) => OndaToast.Success("Tıklandı: " + e.Notification.Title);
        OndaToast.Success("Bildirim ekleyin ya da panelden birine tıklayın.");
    }

    [Senaryo("Temizle", "Clear tüm bildirimleri siler; Remove tek bildirim siler.")]
    void Clear() => _center.Clear();
}
