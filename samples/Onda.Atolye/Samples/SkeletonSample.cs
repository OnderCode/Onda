namespace Onda.Atolye.Samples;

sealed class SkeletonSample : Sample<OndaSkeleton>
{
    public override string Title => "İskelet yükleyici";
    public override string Group => "Yapı taşları";
    public override string Summary => "Veri gelene kadar içeriğin yerini tutan parıldayan yer tutucu. Boş ekran ya da dönen çark yerine sayfanın düzenini önceden gösterir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Shape", "Lines", "Shimmer", "LoadingText" };

    protected override OndaSkeleton Create(OndaPanel stage)
    {
        var skeleton = new OndaSkeleton { Lines = 3, Location = new Point(24, 24), Size = new Size(400, 90) };
        stage.Controls.Add(skeleton);
        return skeleton;
    }

    [Senaryo("Satır sayısı", "Shape = Text iken Lines kadar metin satırı çizilir.")]
    void MoreLines()
    {
        C.Lines = 5;
        C.Height = 140;
    }

    [Senaryo("Yuvarlak yer tutucu", "Circle şekli avatar ya da profil resminin yerini tutar.")]
    void CircleShape()
    {
        C.Shape = OndaSkeletonShape.Circle;
        C.Size = new Size(80, 80);
    }

    [Senaryo("Kutu yer tutucu", "Rect şekli görsel ya da kart gibi blokların yerini tutar.")]
    void RectShape()
    {
        C.Shape = OndaSkeletonShape.Rect;
        C.Size = new Size(300, 160);
    }

    [Senaryo("Parıltıyı kapat", "Shimmer = false sabit gri blok bırakır; hareket istemeyen kullanıcılar için.")]
    void NoShimmer() => C.Shimmer = false;

    [Senaryo("Yükleniyor, sonra içerik", "İki saniye sonra iskelet gizlenir, gerçek içerik görünür; tipik veri yükleme kalıbı.")]
    async void ReplaceWithContent()
    {
        C.Visible = true;
        await Task.Delay(2000);
        C.Visible = false;
        C.Parent!.Controls.Add(new OndaLabel { Text = "Veri yüklendi: 128 kayıt", Style = OndaLabelStyle.Title, AutoSize = true, Location = new Point(24, 24) });
    }
}
