namespace Onda.Atolye.Samples;

sealed class PanelSample : Sample<OndaPanel>
{
    public override string Title => "Panel";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Temayla uyumlu temel kapsayıcı: koyu temada rengini değiştirir, DPI'a göre ölçeklenir, AutoScroll'da temalı kaydırma çubuğu kullanır. Standart Panel yerine kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "UseSurface", "BackColor", "Padding", "AutoScroll", "Dock" };

    protected override OndaPanel Create(OndaPanel stage)
    {
        var panel = new OndaPanel { Location = new Point(24, 24), Size = new Size(420, 250), UseSurface = true, Padding = new Padding(16) };
        panel.Controls.Add(new OndaLabel { Text = "Panelin içeriği", Location = new Point(16, 16), AutoSize = true });
        stage.Controls.Add(panel);
        return panel;
    }

    [Senaryo("Yüzey rengi", "UseSurface panelin zemini kart yüzey rengi (sayfa zemininden hafif farklı) olur.")]
    void Surface() => C.UseSurface = !C.UseSurface;

    [Senaryo("Kaydırılabilir panel", "AutoScroll içerik sığmayınca temalı kaydırma çubuğu gösterir; koyu temada çubuk da koyudur.")]
    void Scroll()
    {
        C.AutoScroll = true;
        for (int i = 1; i <= 12; i++)
            C.Controls.Add(new OndaCheckBox { Text = $"Seçenek {i}", Location = new Point(16, 40 + i * 32), Width = 200 });
    }

    [Senaryo("Kendi rengini ver", "BackColor atanırsa tema yerine o renk kullanılır; ResetBackColor temaya döner.")]
    void Color()
    {
        C.UseSurface = false;
        C.BackColor = System.Drawing.Color.FromArgb(235, 244, 255);
    }

    [Senaryo("Temaya dön", "ResetBackColor panelin rengini yeniden temadan alır; tema değişince renk kendiliğinden güncellenir.")]
    void Reset()
    {
        C.ResetBackColor();
        C.UseSurface = true;
    }

    [Senaryo("İç içe düzen", "Paneller Dock ile iç içe konup ekran bölümlenir: üstte başlık, ortada içerik.")]
    void Nested()
    {
        C.Controls.Clear();
        var ust = new OndaPanel { Dock = DockStyle.Top, Height = 48, UseSurface = false, BackColor = System.Drawing.Color.FromArgb(235, 244, 255) };
        ust.Controls.Add(new OndaLabel { Text = "Üst şerit", Location = new Point(16, 14), AutoSize = true });
        var orta = new OndaPanel { Dock = DockStyle.Fill };
        orta.Controls.Add(new OndaLabel { Text = "Ortadaki içerik", Location = new Point(16, 16), AutoSize = true });
        C.Controls.Add(orta);
        C.Controls.Add(ust);
    }
}
