namespace Onda.Atolye.Samples;

sealed class CodeEditorSample : Sample<OndaCodeEditor>
{
    public override string Title => "Kod düzenleyici";
    public override string Group => "Giriş alanları";
    public override string Summary => "Renklendirme, satır numarası, bul/değiştir ve otomatik tamamlama sunan kod kutusu. SQL, JSON, C# ve XML için; sorgu, betik ve ayar düzenlemede kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Language", "ShowLineNumbers", "TabSize", "ReadOnly", "AutoComplete" };

    protected override OndaCodeEditor Create(OndaPanel stage)
    {
        var editor = new OndaCodeEditor
        {
            Language = OndaCodeLanguage.Sql,
            Text = "SELECT Unvan, Sehir, SUM(Tutar) AS Toplam\nFROM Siparisler\nWHERE Tarih >= '2026-01-01'\nGROUP BY Unvan, Sehir\nORDER BY Toplam DESC;",
            Dock = DockStyle.Fill,
        };
        stage.Controls.Add(editor);
        return editor;
    }

    [Senaryo("Metni oku ve yaz", "Text bütün kodu verir; Lines satırları, LineCount satır sayısını bildirir.")]
    void ReadWrite()
    {
        C.Text = "SELECT * FROM Musteriler;";
        OndaToast.Info($"{C.LineCount} satır, {C.Text.Length} karakter", "Kod");
    }

    [Senaryo("Metin değişince", "TextChanged her düzenlemede, CaretMoved imleç hareketinde tetiklenir.")]
    void TextChangedEvent()
    {
        C.TextChanged += (s, e) => OndaToast.Info($"{C.LineCount} satır", "Değişti");
        OndaToast.Success("Şimdi kodda bir değişiklik yapın.");
    }

    [Senaryo("Dil seç", "Language renklendirmeyi belirler: PlainText, Sql, Json, CSharp, Xml.")]
    void SwitchLanguage()
    {
        C.Language = OndaCodeLanguage.Json;
        C.Text = "{\n  \"musteri\": \"Ege Yapı\",\n  \"aktif\": true,\n  \"bakiye\": 125000.5\n}";
    }

    [Senaryo("Hata işaretleri", "SetMarkers satır ve sütuna dalgalı çizgi ve ileti ekler; doğrulama sonuçlarını göstermek içindir.")]
    void ShowMarkers()
    {
        C.Language = OndaCodeLanguage.Sql;
        C.Text = "SELECT Unvan FORM Musteriler;";
        C.SetMarkers(new[]
        {
            new OndaCodeMarker(0, 14, 4, "FROM yazılmalı", OndaMarkerSeverity.Error),
        });
    }

    [Senaryo("Kendi tamamlama listeniz", "CompletionProvider yazılan kelimeye göre öneri döner; Ctrl+Boşluk ile açılır.")]
    void CustomCompletion()
    {
        C.CompletionProvider = ctx => new[]
        {
            new OndaCompletionItem("Musteriler", OndaCompletionKind.Text, "Tablo"),
            new OndaCompletionItem("Siparisler", OndaCompletionKind.Text, "Tablo"),
        }.Where(i => i.Label.StartsWith(ctx.Word, StringComparison.OrdinalIgnoreCase));
        C.Focus();
        OndaToast.Success("Bir harf yazıp Ctrl+Boşluk'a basın.");
    }

    [Senaryo("Bul ve değiştir", "ShowFind bul/değiştir çubuğunu açar; ReplaceAll kod içinden toplu değiştirir.")]
    void FindReplace()
    {
        int n = C.ReplaceAll("Siparisler", "Satislar");
        OndaToast.Info($"{n} yer değişti", "Değiştir");
        C.ShowFind(replace: true);
    }

    [Senaryo("Görünüm seçenekleri", "ShowLineNumbers, TabSize ve ReadOnly editörün davranışını ayarlar.")]
    void LookOptions()
    {
        C.ShowLineNumbers = false;
        C.TabSize = 2;
        C.ReadOnly = true;
    }
}
