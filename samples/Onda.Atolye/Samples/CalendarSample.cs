namespace Onda.Atolye.Samples;

sealed class CalendarSample : Sample<OndaCalendar>
{
    public override string Title => "Takvim";
    public override string Group => "Yapı taşları";
    public override string Summary => "Ay görünümlü tarih seçici panel. Tarih kutusunun açılır penceresinde kullanılan bileşen, sayfaya doğrudan da yerleştirilebilir (randevu, izin günü seçimi).";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Width", "Height" };

    protected override OndaCalendar Create(OndaPanel stage)
    {
        var cal = new OndaCalendar { Location = new Point(24, 8) };
        stage.Controls.Add(cal);
        return cal;
    }

    [Senaryo("Tarihe git", "SetDate takvimi o aya götürür ve günü seçili yapar.")]
    void GoToDate() => C.SetDate(new DateTime(2027, 1, 1));

    [Senaryo("Bugüne dön", "SetDate(DateTime.Today) bugünün ayını açar.")]
    void GoToday() => C.SetDate(DateTime.Today);

    [Senaryo("Seçimi dinle", "DateSelected kullanıcı bir güne tıklayınca seçilen tarihi verir.")]
    void HandleSelect()
    {
        C.DateSelected += (s, d) => OndaToast.Info(d.ToString("dd MMMM yyyy, dddd"), "Seçilen gün");
        OndaToast.Success("Şimdi bir güne tıklayın.");
    }

    [Senaryo("Klavyeyle gezin", "HandleKey ok tuşlarıyla gün, PageUp/PageDown ile ay değiştirir; true dönerse tuş işlenmiştir.")]
    void KeyNavigation()
    {
        C.HandleKey(Keys.PageDown);
        C.HandleKey(Keys.Right);
    }

    [Senaryo("Büyük takvim", "Boyut büyütülünce hücreler orantılı genişler.")]
    void Resize() => C.Size = new Size(420, 310);
}
