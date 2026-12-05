namespace Onda.Atolye.Samples;

sealed class FormSample : ActionSample
{
    OndaPanel? _stage;

    public override string Title => "Pencere (OndaForm)";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Kendi başlık çubuğunu çizen, temaya uyan form. Ayrıntı ve düzenleme pencereleri için Form yerine bu sınıftan türetilir ya da doğrudan örneklenir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaForm);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("Modal pencere", "Text, TitleIcon ve ClientSize ile pencere kurulur; ShowDialog(owner) ile açılır.")]
    void Modal()
    {
        using var f = new OndaForm { Text = "Müşteri bilgisi", TitleIcon = "", ClientSize = new Size(420, 220), StartPosition = FormStartPosition.CenterParent };
        f.Controls.Add(new OndaTextBox { Label = "Ünvan", Text = "Ege Yapı Malzemeleri", Location = new Point(28, f.CaptionHeight + 24), Width = 364 });
        f.ShowDialog(_stage!.FindForm());
    }

    [Senaryo("Sonuç düğmeleri", "DialogResult atanmış düğmeler pencereyi kapatır; dönen değer okunur.")]
    void Result()
    {
        using var f = new OndaForm { Text = "Onay", ClientSize = new Size(420, 170), StartPosition = FormStartPosition.CenterParent };
        var ok = new OndaButton { Text = "Tamam", Kind = OndaButtonKind.Primary, DialogResult = DialogResult.OK, Width = 110, Location = new Point(282, 120) };
        var cancel = new OndaButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Width = 110, Location = new Point(162, 120) };
        f.Controls.AddRange(new Control[]
        {
            new OndaLabel { Text = "Ayarlar kaydedilsin mi?", Location = new Point(28, f.CaptionHeight + 24), AutoSize = true },
            ok, cancel,
        });
        f.AcceptButton = ok;
        f.CancelButton = cancel;
        OndaToast.Info("Sonuç: " + f.ShowDialog(_stage!.FindForm()));
    }

    [Senaryo("Sahibi karart", "DimOwner = true: pencere açıkken arka form kararır.")]
    void Dim()
    {
        using var f = new OndaForm { Text = "Odaklanmış pencere", DimOwner = true, ClientSize = new Size(380, 150), StartPosition = FormStartPosition.CenterParent };
        f.Controls.Add(new OndaLabel { Text = "Arka plan karardı.", Location = new Point(28, f.CaptionHeight + 24), AutoSize = true });
        f.ShowDialog(_stage!.FindForm());
    }

    [Senaryo("Sabit boyutlu pencere", "Resizable ve ShowMaximizeButton / ShowMinimizeButton ile başlık düğmeleri ayarlanır.")]
    void Fixed()
    {
        using var f = new OndaForm
        {
            Text = "Sabit pencere",
            Resizable = false,
            ShowMaximizeButton = false,
            ShowMinimizeButton = false,
            ClientSize = new Size(360, 140),
            StartPosition = FormStartPosition.CenterParent,
        };
        f.Controls.Add(new OndaLabel { Text = "Boyutu değişmez.", Location = new Point(28, f.CaptionHeight + 24), AutoSize = true });
        f.ShowDialog(_stage!.FindForm());
    }

    [Senaryo("Modsuz pencere, Esc ile kapanır", "Show(owner) ana formu kilitlemez; CloseOnEscape = true Esc'e basınca kapatır.")]
    void Modeless()
    {
        var f = new OndaForm { Text = "Notlar", CloseOnEscape = true, ClientSize = new Size(360, 180), StartPosition = FormStartPosition.CenterParent };
        f.Controls.Add(new OndaLabel { Text = "Esc ile kapatın.", Location = new Point(28, f.CaptionHeight + 24), AutoSize = true });
        f.Show(_stage!.FindForm());
    }
}
