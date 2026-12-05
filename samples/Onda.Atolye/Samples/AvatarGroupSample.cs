namespace Onda.Atolye.Samples;

sealed class AvatarGroupSample : Sample<OndaAvatarGroup>
{
    public override string Title => "Avatar grubu";
    public override string Group => "Yapı taşları";
    public override string Summary => "Birkaç kişiyi üst üste binen avatarlarla gösterir, sığmayanları \"+3\" olarak özetler. Proje üyeleri, toplantı katılımcıları ve paylaşım listeleri için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Names", "Items", "MaxVisible", "ExtraCount", "AvatarSize", "Overlap", "Shape" };

    protected override OndaAvatarGroup Create(OndaPanel stage)
    {
        var group = new OndaAvatarGroup
        {
            Names = new[] { "Ayşe Demir", "Mehmet Kaya", "Zeynep Arslan", "Can Yıldız", "Elif Şahin", "Burak Aydın" },
            MaxVisible = 4,
            Location = new Point(24, 24),
        };
        stage.Controls.Add(group);
        return group;
    }

    [Senaryo("Görünen sayısı", "MaxVisible kadar avatar çizilir, kalanı \"+N\" simgesine toplanır.")]
    void ChangeMaxVisible() => C.MaxVisible = 2;

    [Senaryo("Üye ekle", "Names yeniden atanınca grup güncellenir.")]
    void AddMember() => C.Names = C.Names.Append("Deniz Koç").ToArray();

    [Senaryo("Durum noktalarıyla", "OndaAvatarItem kişiye çevrim içi durumu da taşır.")]
    void WithPresence()
    {
        C.Items = new[]
        {
            new OndaAvatarItem("Ayşe Demir", null, OndaPresence.Online),
            new OndaAvatarItem("Mehmet Kaya", null, OndaPresence.Busy),
            new OndaAvatarItem("Zeynep Arslan", null, OndaPresence.Away),
        };
    }

    [Senaryo("Üst üste binme ve boyut", "Overlap avatarların yakınlığını, AvatarSize boyutunu ayarlar.")]
    void SizeAndOverlap()
    {
        C.AvatarSize = 56;
        C.Overlap = 0.5f;
    }

    [Senaryo("Başka kişiler de var", "ExtraCount listede olmayan ek kişi sayısını \"+N\" olarak ekler.")]
    void ExtraPeople() => C.ExtraCount = 12;

    [Senaryo("Köşeli görünüm", "Shape = Rounded avatarları yuvarlatılmış kareye çevirir.")]
    void RoundedShape() => C.Shape = OndaAvatarShape.Rounded;
}
