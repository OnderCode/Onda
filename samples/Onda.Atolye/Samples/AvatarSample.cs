namespace Onda.Atolye.Samples;

sealed class AvatarSample : Sample<OndaAvatar>
{
    public override string Title => "Avatar";
    public override string Group => "Yapı taşları";
    public override string Summary => "Kişiyi baş harfleri ya da fotoğrafıyla gösteren yuvarlak simge; çevrim içi durumu ve halka rengi eklenebilir. Kullanıcı listelerinde, yorumlarda ve profil başlıklarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "FullName", "AvatarSize", "Shape", "Presence", "RingColor", "Image" };

    protected override OndaAvatar Create(OndaPanel stage)
    {
        var avatar = new OndaAvatar { FullName = "Ayşe Demir", Location = new Point(24, 24) };
        stage.Controls.Add(avatar);
        return avatar;
    }

    [Senaryo("Ad değiştir", "FullName'den baş harfler ve arka plan rengi otomatik üretilir.")]
    void ChangeName() => C.FullName = "Mehmet Kaya";

    [Senaryo("Boyut", "AvatarSize piksel cinsinden çapı belirler.")]
    void ChangeSize() => C.AvatarSize = 96;

    [Senaryo("Yuvarlak ya da köşeli", "Shape ile daire yerine yuvarlatılmış kare seçilir.")]
    void ChangeShape() => C.Shape = C.Shape == OndaAvatarShape.Circle ? OndaAvatarShape.Rounded : OndaAvatarShape.Circle;

    [Senaryo("Çevrim içi durumu", "Presence köşede renkli durum noktası gösterir: çevrimiçi, meşgul, uzakta.")]
    void ShowPresence() => C.Presence = OndaPresence.Online;

    [Senaryo("Halka rengi", "RingColor avatarın etrafına renkli halka çizer; seçili ya da öne çıkan kişiyi belirtmek için.")]
    void ShowRing() => C.RingColor = Color.FromArgb(37, 99, 235);

    [Senaryo("Fotoğraf göster", "Image atanınca baş harfler yerine resim daire içine kırpılarak çizilir.")]
    void ShowImage()
    {
        var bmp = new Bitmap(120, 120);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(251, 191, 36));
            using var brush = new SolidBrush(Color.FromArgb(120, 53, 15));
            g.FillEllipse(brush, 40, 22, 40, 40);
            g.FillEllipse(brush, 20, 70, 80, 80);
        }
        C.Image = bmp;
    }
}
