using Xunit;

namespace Onda.Tests;

/// <summary>Ayraç hesapları, kalıcılık ve dosya bırakma alanının doğrulama mantığı. Çizim test edilmez.</summary>
public class SplitFileTests
{
    // ---------- Splitter: saf hesaplar ----------

    [Theory]
    [InlineData(10, 600, 6, 120, 120, 120)]    // en azın altı → Panel1 en küçük boyutu
    [InlineData(300, 600, 6, 120, 120, 300)]   // aralıkta
    [InlineData(590, 600, 6, 120, 120, 474)]   // sağ taraf en küçük boyutu korunur
    [InlineData(300, 200, 6, 120, 120, 97)]    // sığmıyor → en küçüklere orantılı
    public void ClampDistance_respects_min_sizes(int d, int total, int bar, int m1, int m2, int expected)
        => Assert.Equal(expected, OndaSplitContainer.ClampDistance(d, total, bar, m1, m2));

    [Fact]
    public void ResizeDistance_fixed_panel1_keeps_distance()
        => Assert.Equal(200, OndaSplitContainer.ResizeDistance(200, 600, 900, 6, OndaFixedPanel.Panel1));

    [Fact]
    public void ResizeDistance_fixed_panel2_keeps_right_size()
    {
        // 600 genişlik, ayraç 6, sol 200 → sağ 394; 900'e büyüyünce sağ 394 kalır, sol 500 olur
        Assert.Equal(500, OndaSplitContainer.ResizeDistance(200, 600, 900, 6, OndaFixedPanel.Panel2));
    }

    [Fact]
    public void ResizeDistance_none_scales_proportionally()
    {
        // kullanılabilir alan 594 → 894; 297 (yarı) → 447
        Assert.Equal(447, OndaSplitContainer.ResizeDistance(297, 600, 900, 6, OndaFixedPanel.None));
    }

    [Fact]
    public void ResizeDistance_same_total_unchanged()
        => Assert.Equal(123, OndaSplitContainer.ResizeDistance(123, 500, 500, 6, OndaFixedPanel.None));

    // ---------- Splitter: kontrol ----------

    static int D(Control c, int px) => OndaDpi.ScaleFor(px, c.DeviceDpi);

    [Fact]
    public void SplitterDistance_is_clamped_by_min_sizes()
    {
        using var s = new OndaSplitContainer { Width = 800, Height = 400 };
        s.SplitterDistance = 5;
        Assert.Equal(s.Panel1MinSize, s.SplitterDistance);
        s.SplitterDistance = 5000;
        Assert.Equal(OndaDpi.Unscale(800 - D(s, 6) - D(s, s.Panel2MinSize), s.DeviceDpi), s.SplitterDistance);
    }

    [Fact]
    public void SplitterDistance_raises_event_only_on_change()
    {
        using var s = new OndaSplitContainer { Width = 800, Height = 400 };
        int n = 0;
        s.SplitterMoved += (_, _) => n++;
        s.SplitterDistance = 300;
        s.SplitterDistance = 300;
        s.SplitterDistance = 350;
        Assert.Equal(2, n);
    }

    [Fact]
    public void Panels_fill_the_container_without_overlap()
    {
        using var s = new OndaSplitContainer { Width = 800, Height = 400 };
        s.SplitterDistance = 250;
        Assert.Equal(0, s.Panel1.Left);
        Assert.Equal(D(s, 250), s.Panel1.Width);
        Assert.True(s.Panel2.Left >= s.Panel1.Right);
        Assert.Equal(800, s.Panel2.Right);
    }

    [Fact]
    public void Horizontal_orientation_stacks_panels()
    {
        using var s = new OndaSplitContainer { Orientation = Orientation.Horizontal, Width = 400, Height = 700 };
        s.SplitterDistance = 300;
        Assert.Equal(D(s, 300), s.Panel1.Height);
        Assert.Equal(400, s.Panel1.Width);
        Assert.Equal(700, s.Panel2.Bottom);
    }

    [Fact]
    public void Collapse_hides_panel_and_restores()
    {
        using var s = new OndaSplitContainer { Width = 800, Height = 400 };
        s.SplitterDistance = 300;
        s.Panel1Collapsed = true;
        Assert.Equal(0, s.Panel1.Width);
        Assert.True(s.Panel2.Width > 800 - D(s, 10));
        s.Panel1Collapsed = false;
        Assert.Equal(D(s, 300), s.Panel1.Width);
        s.Panel2Collapsed = true;
        Assert.Equal(0, s.Panel2.Width);
        Assert.False(s.Panel1Collapsed);
    }

    [Fact]
    public void FixedPanel2_keeps_right_panel_when_resized()
    {
        using var s = new OndaSplitContainer { Width = 800, Height = 400, FixedPanel = OndaFixedPanel.Panel2 };
        s.SplitterDistance = 500;
        int right = s.Panel2.Width;
        s.Width = 1000;
        Assert.Equal(right, s.Panel2.Width);
    }

    [Fact]
    public void ResetSplitter_uses_default_or_middle()
    {
        using var s = new OndaSplitContainer { Width = 806, Height = 400, DefaultSplitterDistance = 220 };
        s.SplitterDistance = 500;
        s.ResetSplitter();
        Assert.Equal(220, s.SplitterDistance);
        s.DefaultSplitterDistance = null;
        s.ResetSplitter();
        Assert.Equal(OndaDpi.Unscale((806 - D(s, 6)) / 2, s.DeviceDpi), s.SplitterDistance);
    }

    // ---------- Kalıcılık ----------

    static string TempFile() => Path.Combine(Path.GetTempPath(), "onda-layout-" + Guid.NewGuid().ToString("N") + ".txt");

    [Fact]
    public void LayoutStore_roundtrips_values_and_keeps_other_keys()
    {
        var path = TempFile();
        try
        {
            var a = new OndaLayoutStore(path);
            a.Set("x", "10|0");
            a.Set("y=z", "20|1");
            var b = new OndaLayoutStore(path);
            Assert.Equal("10|0", b.Get("x"));
            Assert.Equal("20|1", b.Get("y=z"));
            Assert.Null(b.Get("yok"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LayoutStore_ignores_missing_or_corrupt_file()
    {
        var path = TempFile();
        var st = new OndaLayoutStore(path);
        Assert.Null(st.Get("a"));
        File.WriteAllText(path, "çöp satır\n=boş\nk=v\n");
        try { Assert.Equal("v", st.Get("k")); }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("240|0", true, 240, 0)]
    [InlineData("0|2", true, 0, 2)]
    [InlineData("abc|0", false, 0, 0)]
    [InlineData("10|5", false, 0, 0)]
    [InlineData("10", false, 0, 0)]
    [InlineData("", false, 0, 0)]
    public void TryDecodeState_parses(string s, bool ok, int dist, int col)
    {
        Assert.Equal(ok, OndaSplitContainer.TryDecodeState(s, out int d, out int c));
        if (ok) { Assert.Equal(dist, d); Assert.Equal(col, c); }
    }

    [Fact]
    public void AutoSaveKey_restores_distance_and_collapse()
    {
        var path = TempFile();
        try
        {
            var store = new OndaLayoutStore(path);
            using (var s = new OndaSplitContainer { Width = 800, Height = 400, StoreOverride = store, AutoSaveKey = "t.split" })
            {
                s.SplitterDistance = 333;
                s.SaveState();
                s.Panel1Collapsed = true;
                s.SaveState();
            }
            using var r = new OndaSplitContainer { Width = 800, Height = 400, StoreOverride = store, AutoSaveKey = "t.split" };
            r.RestoreState();
            Assert.True(r.Panel1Collapsed);
            r.Panel1Collapsed = false;
            Assert.Equal(333, r.SplitterDistance);
        }
        finally { File.Delete(path); }
    }

    // ---------- FileDrop: saf doğrulama ----------

    [Theory]
    [InlineData("a.PDF", 100, true)]
    [InlineData("a.pdf", 100, true)]
    [InlineData("foto.JpG", 100, true)]
    [InlineData("a.exe", 100, false)]
    [InlineData("uzantisiz", 100, false)]
    public void Validate_extension_is_case_insensitive(string name, long size, bool ok)
    {
        var why = OndaFileDrop.Validate(name, size, new[] { "pdf", ".jpg", "*.PNG" }, 0);
        Assert.Equal(ok, why == null);
        if (!ok) Assert.Equal(OndaFileRejectReason.Type, why);
    }

    [Fact]
    public void Validate_empty_allowed_list_accepts_everything()
        => Assert.Null(OndaFileDrop.Validate("x.bin", 5, Array.Empty<string>(), 0));

    [Fact]
    public void Validate_size_limit()
    {
        Assert.Equal(OndaFileRejectReason.Size, OndaFileDrop.Validate("a.pdf", 1001, Array.Empty<string>(), 1000));
        Assert.Null(OndaFileDrop.Validate("a.pdf", 1000, Array.Empty<string>(), 1000));
        Assert.Null(OndaFileDrop.Validate("a.pdf", long.MaxValue, Array.Empty<string>(), 0));
    }

    [Theory]
    [InlineData(512L, "512 B")]
    [InlineData(2048L, "2 KB")]
    [InlineData(5L * 1024 * 1024, "5 MB")]
    public void FormatSize_units(long bytes, string expected)
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
        try { Assert.Equal(expected, OndaFileDrop.FormatSize(bytes)); }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    // ---------- FileDrop: kontrol ----------

    static OndaFileDrop Drop(params string[] allowed) => new() { AllowedExtensions = allowed, MaxFileSize = 1000 };

    [Fact]
    public void AddEntry_adds_valid_and_rejects_invalid_with_events()
    {
        using var d = Drop("pdf");
        var rejected = new List<OndaFileRejectedEventArgs>();
        int changed = 0;
        d.FileRejected += (_, e) => rejected.Add(e);
        d.FilesChanged += (_, _) => changed++;

        Assert.True(d.AddEntry(@"C:\x\a.pdf", 10));
        Assert.False(d.AddEntry(@"C:\x\b.exe", 10));
        Assert.False(d.AddEntry(@"C:\x\c.pdf", 5000));

        Assert.Single(d.Files);
        Assert.Equal(1, changed);
        Assert.Equal(2, rejected.Count);
        Assert.Equal(OndaFileRejectReason.Type, rejected[0].Reason);
        Assert.Equal("b.exe", rejected[0].Name);
        Assert.Equal("Bu dosya türü desteklenmiyor", rejected[0].Message);
        Assert.Equal(OndaFileRejectReason.Size, rejected[1].Reason);
    }

    [Fact]
    public void MaxFiles_limits_count()
    {
        using var d = new OndaFileDrop { MaxFiles = 2, MaxFileSize = 0 };
        Assert.True(d.AddEntry(@"C:\a.txt", 1));
        Assert.True(d.AddEntry(@"C:\b.txt", 1));
        OndaFileRejectReason? why = null;
        d.FileRejected += (_, e) => why = e.Reason;
        Assert.False(d.AddEntry(@"C:\c.txt", 1));
        Assert.Equal(OndaFileRejectReason.Count, why);
        Assert.Equal(2, d.Files.Count);
    }

    [Fact]
    public void Single_mode_replaces_previous_file()
    {
        using var d = new OndaFileDrop { Multiple = false, MaxFileSize = 0 };
        d.AddEntry(@"C:\a.txt", 1);
        d.AddEntry(@"C:\b.txt", 1);
        Assert.Equal(new[] { @"C:\b.txt" }, d.Files);
    }

    [Fact]
    public void Single_mode_keeps_old_file_when_new_one_is_rejected()
    {
        using var d = new OndaFileDrop { Multiple = false, MaxFileSize = 10 };
        d.AddEntry(@"C:\a.txt", 1);
        Assert.False(d.AddEntry(@"C:\b.txt", 99));
        Assert.Equal(new[] { @"C:\a.txt" }, d.Files);
    }

    [Fact]
    public void Duplicate_path_is_ignored_and_remove_clear_work()
    {
        using var d = new OndaFileDrop { MaxFileSize = 0 };
        int changed = 0;
        d.FilesChanged += (_, _) => changed++;
        d.AddEntry(@"C:\a.txt", 1);
        Assert.False(d.AddEntry(@"c:\A.TXT", 1));
        d.AddEntry(@"C:\b.txt", 1);
        Assert.True(d.RemoveFile(@"C:\a.txt"));
        Assert.False(d.RemoveFile(@"C:\yok.txt"));
        Assert.Single(d.Files);
        d.Clear();
        d.Clear();
        Assert.Empty(d.Files);
        Assert.Equal(4, changed);   // iki ekleme, bir kaldırma, bir temizleme
    }

    [Fact]
    public void AddFiles_reads_real_files_and_rejects_folders_and_missing()
    {
        var dir = Path.Combine(Path.GetTempPath(), "onda-drop-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var sub = Path.Combine(dir, "klasor");
        Directory.CreateDirectory(sub);
        var ok = Path.Combine(dir, "belge.pdf");
        var big = Path.Combine(dir, "buyuk.pdf");
        File.WriteAllBytes(ok, new byte[100]);
        File.WriteAllBytes(big, new byte[5000]);
        try
        {
            using var d = new OndaFileDrop { AllowedExtensions = new[] { ".pdf" }, MaxFileSize = 1000 };
            var reasons = new List<OndaFileRejectReason>();
            int changed = 0;
            d.FileRejected += (_, e) => reasons.Add(e.Reason);
            d.FilesChanged += (_, _) => changed++;
            d.AddFiles(new[] { ok, big, sub, Path.Combine(dir, "yok.pdf") });
            Assert.Equal(new[] { ok }, d.Files);
            Assert.Equal(1, changed);
            Assert.Equal(new[] { OndaFileRejectReason.Size, OndaFileRejectReason.Folder, OndaFileRejectReason.NotFound }, reasons);
        }
        finally { Directory.Delete(dir, true); }
    }
}
