using System.Drawing.Imaging;
using System.Reflection;
using System.Text;

namespace Onda.Atolye;

/// <summary>
/// Onda Atölye: solda bütün bileşenler, ortada canlı bileşen ve altında senaryolar / kod / olaylar, sağda özellikler.
/// Uygulamanın kendisi de yalnız Onda kontrolleriyle yazıldı.
/// </summary>
sealed class MainForm : OndaForm
{
    readonly List<Sample> _samples = Sample.All();
    readonly OndaSideMenu _menu = new() { Title = "Onda Atölye", Subtitle = "Bileşen rehberi", ShowThemeToggle = true };
    readonly Inspector _inspector = new() { Dock = DockStyle.Right, Width = 360 };
    readonly OndaPanel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 20, 18) };
    readonly OndaLabel _title = new() { Style = OndaLabelStyle.Header, AutoSize = false, Height = 46, Dock = DockStyle.Top };
    readonly OndaLabel _summary = new() { Style = OndaLabelStyle.Muted, AutoSize = false, Height = 44, Dock = DockStyle.Top };
    readonly OndaLabel _meta = new() { Style = OndaLabelStyle.Code, AutoSize = false, Height = 26, Dock = DockStyle.Top };
    readonly OndaSplitContainer _split = new() { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
    readonly OndaCard _stageCard = new() { Dock = DockStyle.Fill, Title = "Canlı", Icon = "" };
    readonly OndaPanel _stage = new() { UseSurface = true };
    readonly OndaButton _reset = new() { Text = "Sıfırla", Icon = "", Kind = OndaButtonKind.Ghost, Width = 100 };
    readonly OndaTabs _tabs = new() { Dock = DockStyle.Fill };
    readonly OndaTreeView _scenarios = new() { Dock = DockStyle.Left, Width = 300 };
    readonly OndaLabel _scenarioInfo = new() { Style = OndaLabelStyle.Muted, AutoSize = false, Dock = DockStyle.Fill };
    readonly OndaButton _apply = new() { Text = "Uygula", Icon = "", Width = 120, Dock = DockStyle.Right };
    readonly OndaCodeEditor _scenarioCode = new() { Dock = DockStyle.Fill, Language = OndaCodeLanguage.CSharp, ReadOnly = true };
    readonly OndaCodeEditor _code = new() { Dock = DockStyle.Fill, Language = OndaCodeLanguage.CSharp, ReadOnly = true };
    readonly OndaGrid _events = new() { Dock = DockStyle.Fill, EmptyText = "Bileşenle etkileşin: tetiklenen olaylar burada görünür." };
    readonly List<EventRow> _eventRows = new();
    readonly OndaTabPage _eventsPage = new("Olaylar") { Icon = "" };
    readonly OndaCommandPalette _palette = new() { Placeholder = "Bileşen ara…" };
    Sample? _current;
    EventWatcher? _watcher;

    sealed record EventRow(string Saat, string Olay, string Ayrinti);

    public MainForm()
    {
        Text = "Onda Atölye — bileşen rehberi";
        TitleIcon = "";
        Size = new Size(1500, 940);
        MinimumSize = new Size(1240, 780);
        StartPosition = FormStartPosition.CenterScreen;

        string? group = null;
        for (int i = 0; i < _samples.Count; i++)
        {
            var s = _samples[i];
            int idx = i;
            if (s.Group != group) { _menu.Items.Add(OndaMenuItem.Header(s.Group)); group = s.Group; }
            _menu.Items.Add(new OndaMenuItem(s.Title, s.Icon, i) { Badge = s.IsPro ? "Pro" : "" });
            _palette.Commands.Add(new OndaCommand(s.Title, () => Select(idx), s.Group, s.Icon));
        }
        _menu.SelectedChanged += (_, _) => { if (_menu.SelectedItem?.Tag is int i) Select(i); };

        // Canlı sahne
        _stageCard.Controls.Add(_stage);
        _stageCard.Controls.Add(_reset);
        _stageCard.Resize += (_, _) => LayoutStage();
        _reset.Click += (_, _) => { if (_current != null) Select(_samples.IndexOf(_current)); };
        _split.Panel1.Padding = new Padding(0, 0, 0, 8);
        _split.Panel1.Controls.Add(_stageCard);

        // Senaryolar
        var scenarioPage = new OndaTabPage("Senaryolar") { Icon = "" };
        var right = new OndaPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 8, 0, 0) };
        var bar = new OndaPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 0, 0, 10) };
        bar.Controls.Add(_scenarioInfo);
        bar.Controls.Add(_apply);
        right.Controls.Add(_scenarioCode);
        right.Controls.Add(bar);
        scenarioPage.Controls.Add(right);
        scenarioPage.Controls.Add(_scenarios);
        _scenarios.SelectedNodeChanged += (_, _) => ShowScenario();
        _scenarios.NodeActivated += (_, _) => RunScenario();
        _apply.Click += (_, _) => RunScenario();

        // Kod
        var codePage = new OndaTabPage("Kod") { Icon = "" };
        var codeBar = new OndaPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 6, 0, 8) };
        var copy = new OndaButton { Text = "Kopyala", Icon = "", Kind = OndaButtonKind.Secondary, Width = 120, Dock = DockStyle.Right };
        copy.Click += (_, _) => { Clipboard.SetText(_code.Text); OndaToast.Success("Kod panoya kopyalandı."); };
        codeBar.Controls.Add(new OndaLabel { Text = "Kurulum kodu ve sağdaki panelde değiştirdiğiniz özellikler", Style = OndaLabelStyle.Muted, AutoSize = false, Dock = DockStyle.Fill });
        codeBar.Controls.Add(copy);
        codePage.Controls.Add(_code);
        codePage.Controls.Add(codeBar);
        _inspector.Changed += (_, _) => UpdateCode();

        // Olaylar
        _events.Columns.Add(new OndaGridColumn("Saat", "Saat", 90));
        _events.Columns.Add(new OndaGridColumn("Olay", "Olay", 200));
        _events.Columns.Add(new OndaGridColumn("Ayrinti", "Ayrıntı", 600) { Fill = true });
        _events.DataSource = _eventRows;
        var evBar = new OndaPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 6, 0, 8) };
        var clear = new OndaButton { Text = "Temizle", Icon = "", Kind = OndaButtonKind.Secondary, Width = 120, Dock = DockStyle.Right };
        clear.Click += (_, _) => { _eventRows.Clear(); _events.RefreshData(); _eventsPage.Badge = ""; };
        evBar.Controls.Add(new OndaLabel { Text = "Bileşenin tetiklediği olaylar (en yenisi üstte)", Style = OndaLabelStyle.Muted, AutoSize = false, Dock = DockStyle.Fill });
        evBar.Controls.Add(clear);
        _eventsPage.Controls.Add(_events);
        _eventsPage.Controls.Add(evBar);

        _tabs.TabPages.Add(scenarioPage);
        _tabs.TabPages.Add(codePage);
        _tabs.TabPages.Add(_eventsPage);
        _split.Panel2.Controls.Add(_tabs);

        _content.Controls.Add(_split);
        _content.Controls.Add(new OndaPanel { Dock = DockStyle.Top, Height = 12 });
        _content.Controls.Add(_meta);
        _content.Controls.Add(_summary);
        _content.Controls.Add(_title);
        Controls.Add(_content);
        Controls.Add(_inspector);
        Controls.Add(_menu);
        _palette.Attach(this);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _split.SplitterDistance = Math.Max(260, _split.Height * 52 / 100);   // canlı bileşen üstte, senaryolar altta yarı yarıya
        if (_samples.Count > 0) _menu.SelectedItem = _menu.Items.First(m => m.Tag is 0);
        if (Program.ShotsDir != null) RunShots(Program.ShotsDir);
        else if (Program.CheckFile != null) RunCheck(Program.CheckFile);
    }

    void LayoutStage()
    {
        int top = _stageCard.ContentTop;
        _reset.Location = new Point(_stageCard.Width - _reset.Width - 14, 10);
        _stage.SetBounds(1, top, Math.Max(10, _stageCard.Width - 2), Math.Max(10, _stageCard.Height - top - 1));
    }

    void Select(int index)
    {
        if (index < 0 || index >= _samples.Count) return;
        _watcher?.Dispose();
        _watcher = null;
        try { _current?.Unload(); } catch (Exception) { }
        foreach (Control c in _stage.Controls.Cast<Control>().ToList()) { _stage.Controls.Remove(c); c.Dispose(); }

        // her açılışta yeni örnek: önceki denemelerden kalan durum taşınmasın
        var sample = (Sample)(_samples[index] is GenericSample ? _samples[index] : Activator.CreateInstance(_samples[index].GetType())!);
        if (sample is not GenericSample) _samples[index] = sample;
        _current = sample;
        _title.Text = sample.Title;
        _summary.Text = sample.Summary;
        _meta.Text = sample.TypeName + (sample.IsPro ? "   ·   Onda Pro" : "");
        try { sample.Build(_stage); }
        catch (Exception ex) { OndaToast.Error(ex.Message, "Bileşen oluşturulamadı"); }
        _stageCard.Title = "Canlı: " + sample.TypeName;

        _inspector.Show(sample);
        _eventRows.Clear();
        _events.RefreshData();
        _eventsPage.Badge = "";
        if (sample.Target != null) _watcher = new EventWatcher(sample.Target, LogEvent);

        _scenarios.BeginUpdate();
        _scenarios.Nodes.Clear();
        foreach (var (m, info) in sample.Scenarios())
            _scenarios.Nodes.Add(new OndaTreeNode(info.Title, "", (m, info)));
        _scenarios.EndUpdate();
        _scenarios.EmptyText = "Bu bileşen için senaryo yok; özellikleri sağdan değiştirip olayları izleyin.";
        _scenarios.SelectedNode = _scenarios.Nodes.FirstOrDefault();
        ShowScenario();
        UpdateCode();
    }

    void ShowScenario()
    {
        if (_current == null || _scenarios.SelectedNode?.Tag is not (MethodInfo m, SenaryoAttribute info))
        {
            _scenarioInfo.Text = "";
            _scenarioCode.Text = "";
            _apply.Enabled = false;
            return;
        }
        _apply.Enabled = true;
        _scenarioInfo.Text = info.Description.Length > 0 ? info.Description : info.Title;
        _scenarioCode.Text = SourceIndex.Method(_current.GetType(), m.Name);
    }

    void RunScenario()
    {
        if (_current == null || _scenarios.SelectedNode?.Tag is not (MethodInfo m, SenaryoAttribute info)) return;
        try { m.Invoke(_current, null); }
        catch (TargetInvocationException ex) { OndaToast.Error(ex.InnerException?.Message ?? ex.Message, info.Title); }
        (_current.Target as Control)?.Invalidate();
    }

    void UpdateCode()
    {
        if (_current == null) return;
        var sb = new StringBuilder();
        sb.Append("// Kurulum\r\n").Append(SourceIndex.Method(_current.GetType(), _current.SetupMethod)).Append("\r\n");
        if (_inspector.Changes.Count > 0)
        {
            string n = _current.TypeName.Split('<')[0];
            string v = char.ToLowerInvariant(n[4]) + n.Substring(5);
            sb.Append("\r\n// Sağdaki panelde değiştirdikleriniz\r\n");
            foreach (var (k, val) in _inspector.Changes) sb.Append(v).Append('.').Append(k).Append(" = ").Append(Inspector.Literal(val)).Append(";\r\n");
        }
        _code.Text = sb.ToString();
    }

    void LogEvent(string name, string detail)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(() => LogEvent(name, detail)); return; }
        _eventRows.Insert(0, new EventRow(DateTime.Now.ToString("HH:mm:ss"), name, detail));
        if (_eventRows.Count > 300) _eventRows.RemoveAt(_eventRows.Count - 1);
        _events.RefreshData();
        _eventsPage.Badge = _eventRows.Count.ToString();
    }

    /// <summary>Kontrol için: her senaryoyu çalıştırır; açılan pencereleri kapatır, hataları dosyaya yazar.</summary>
    async void RunCheck(string file)
    {
        var log = new StringBuilder();
        var closer = new System.Windows.Forms.Timer { Interval = 400 };
        closer.Tick += (_, _) =>
        {
            foreach (var f in Application.OpenForms.Cast<Form>().Where(f => f != this && f.Visible).ToList())
                try { f.DialogResult = DialogResult.Cancel; f.Close(); } catch (Exception) { }
        };
        closer.Start();
        int ok = 0, fail = 0;
        for (int i = 0; i < _samples.Count; i++)
        {
            _menu.SelectedItem = _menu.Items.First(m => m.Tag is int t && t == i);
            await Task.Delay(150);
            var s = _current!;
            foreach (var (m, info) in s.Scenarios())
            {
                File.AppendAllText(file + ".trace", $"{s.GetType().Name}.{m.Name}{Environment.NewLine}");
                try { m.Invoke(s, null); ok++; }
                catch (TargetInvocationException ex) { fail++; log.AppendLine($"{s.GetType().Name}.{m.Name} ({info.Title}): {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}"); }
                await Task.Delay(120);
            }
        }
        closer.Stop();
        OndaToast.DismissAll();
        log.Insert(0, $"{ok} senaryo çalıştı, {fail} hata" + Environment.NewLine);
        File.WriteAllText(file, log.ToString());
        Close();
    }

    /// <summary>Kontrol için: her bileşen sayfasının ekran görüntüsü (--shots klasör).</summary>
    async void RunShots(string dir)
    {
        Directory.CreateDirectory(dir);
        WindowState = FormWindowState.Normal;
        Bounds = new Rectangle(10, 10, 1500, 940);
        string only = Environment.GetEnvironmentVariable("ATOLYE_ONLY") ?? "";
        for (int i = 0; i < _samples.Count; i++)
        {
            var name = _samples[i].GetType().Name == nameof(GenericSample) ? "Diger-" + _samples[i].ComponentType.Name : _samples[i].GetType().Name;
            if (only.Length > 0 && !only.Split(',').Contains(name)) continue;
            _menu.SelectedItem = _menu.Items.First(m => m.Tag is int t && t == i);
            await Task.Delay(500);
            Activate();
            Application.DoEvents();
            using var bmp = new Bitmap(Width, Height);
            DrawToBitmap(bmp, new Rectangle(Point.Empty, Size));   // ekrandan değil: üstte başka pencere olabilir
            bmp.Save(Path.Combine(dir, $"{i + 1:00}-{name}.png"), ImageFormat.Png);
        }
        Close();
    }
}
