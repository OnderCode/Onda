using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Komut paletindeki tek bir komut (sayfa, kayıt, eylem…).</summary>
public sealed class OndaCommand
{
    public OndaCommand() { }
    public OndaCommand(string text, Action? execute = null, string group = "", string icon = "")
    {
        Text = text; Execute = execute; Group = group; Icon = icon;
    }

    /// <summary>Satırda görünen ad.</summary>
    public string Text { get; set; } = "";
    /// <summary>Grup başlığı (ör. "Sayfalar", "Kayıtlar", "Eylemler").</summary>
    public string Group { get; set; } = "";
    /// <summary>Segoe Fluent/MDL2 ikon glifi.</summary>
    public string Icon { get; set; } = "";
    /// <summary>Sağda soluk görünen açıklama.</summary>
    public string Hint { get; set; } = "";
    /// <summary>Sağda gösterilen kısayol (yalnız görüntü; tuşu bağlamaz).</summary>
    public Keys Shortcut { get; set; } = Keys.None;
    /// <summary>Çalıştırılacak iş.</summary>
    public Action? Execute { get; set; }
    /// <summary>Aramada eşleşen ek sözcükler (boşlukla ayrılmış).</summary>
    public string Keywords { get; set; } = "";
    /// <summary>Serbest veri (ör. kayıt nesnesi).</summary>
    public object? Tag { get; set; }
    public override string ToString() => Text;
}

/// <summary>Arama sonucu satırı: komut ve ekranda görünecek grup başlığı.</summary>
/// <param name="Command">Satırdaki komut.</param>
/// <param name="Group">Satırın altında göründüğü grup başlığı.</param>
public sealed record OndaPaletteItem(OndaCommand Command, string Group);

/// <summary><see cref="OndaCommandPalette.Executed"/> olayının verisi.</summary>
public sealed class OndaCommandEventArgs(OndaCommand command) : EventArgs
{
    public OndaCommand Command { get; } = command;
}

/// <summary>
/// Ctrl+K komut paleti: sahibin üstünde açılan, yazdıkça süzen, klavyeyle kullanılan arama penceresi.
/// <c>palette.Attach(form);</c> ile kısayol bağlanır, <c>Show(owner)</c> ile elle açılır.
/// </summary>
public sealed class OndaCommandPalette : IMessageFilter
{
    readonly List<OndaCommand> _recent = new();
    Form? _attached;
    Keys _hotkey;
    PaletteForm? _open;

    /// <summary>Statik komutlar.</summary>
    public List<OndaCommand> Commands { get; } = new();
    /// <summary>Arama kutusu boşken görünen ipucu.</summary>
    public string Placeholder { get => _placeholder ?? OndaStrings.Current.PalettePlaceholder; set => _placeholder = value; }
    string? _placeholder, _emptyText, _recentText, _footerText;
    /// <summary>Sonuç çıkmazsa gösterilen metin.</summary>
    public string EmptyText { get => _emptyText ?? OndaStrings.Current.NoResults; set => _emptyText = value; }
    /// <summary>Son kullanılanların grup başlığı.</summary>
    public string RecentGroupText { get => _recentText ?? OndaStrings.Current.RecentGroup; set => _recentText = value; }
    /// <summary>Alt çubuktaki ipucu.</summary>
    public string FooterText { get => _footerText ?? OndaStrings.Current.PaletteFooter; set => _footerText = value; }
    /// <summary>En fazla gösterilecek sonuç sayısı.</summary>
    public int MaxResults { get; set; } = 50;
    /// <summary>Yazdıkça kayıt aramak için: yazılan metne göre ek komutlar döner.</summary>
    public Func<string, IEnumerable<OndaCommand>>? Provider { get; set; }
    /// <summary>Son kullanılan komutlar (en yenisi başta, en çok 5).</summary>
    public IReadOnlyList<OndaCommand> Recent => _recent;
    /// <summary>Palet açık mı.</summary>
    public bool IsOpen => _open is { IsDisposed: false };
    /// <summary>Bir komut seçilip çalıştırılınca.</summary>
    public event EventHandler<OndaCommandEventArgs>? Executed;

    // ---------------- Arama (arayüzden bağımsız) ----------------

    /// <summary>
    /// Komutları süzer ve sıralar. Arama boşsa önce son kullanılanlar (en çok 5), sonra bütün komutlar gelir;
    /// doluysa tüm sözcükler Text/Group/Keywords içinde geçmeli, Text başında eşleşenler grubunun başına çıkar.
    /// Grup sırası komut listesindeki ilk görünüşe göredir.
    /// </summary>
    public static IReadOnlyList<OndaPaletteItem> Search(IEnumerable<OndaCommand> commands, string? text,
        IEnumerable<OndaCommand>? recent = null, int maxResults = 50, string? recentGroup = null)
    {
        var all = commands.Distinct().ToList();
        var groupOrder = new Dictionary<string, int>();
        foreach (var c in all) groupOrder.TryAdd(c.Group ?? "", groupOrder.Count);
        var words = OndaText.Words(text);
        var result = new List<OndaPaletteItem>();

        if (words.Length == 0)
        {
            var rec = (recent ?? Enumerable.Empty<OndaCommand>()).Distinct().Take(5).ToList();
            result.AddRange(rec.Select(c => new OndaPaletteItem(c, recentGroup ?? OndaStrings.Current.RecentGroup)));
            var rest = all.Where(c => !rec.Contains(c))
                .Select((c, i) => (c, i)).OrderBy(x => groupOrder[x.c.Group ?? ""]).ThenBy(x => x.i);
            result.AddRange(rest.Select(x => new OndaPaletteItem(x.c, x.c.Group ?? "")));
        }
        else
        {
            var matched = all.Select((c, i) => (c, i))
                .Where(x => OndaText.MatchesAll(words, new[] { x.c.Text, x.c.Group, x.c.Keywords }))
                .Select(x =>
                {
                    var f = OndaText.Fold(x.c.Text);
                    int rank = f.StartsWith(words[0], StringComparison.Ordinal) ? 0 : f.IndexOf(words[0], StringComparison.Ordinal) >= 0 ? 1 : 2;
                    return (x.c, x.i, rank);
                })
                .OrderBy(x => groupOrder[x.c.Group ?? ""]).ThenBy(x => x.rank).ThenBy(x => x.i);
            result.AddRange(matched.Select(x => new OndaPaletteItem(x.c, x.c.Group ?? "")));
        }
        return result.Take(Math.Max(0, maxResults)).ToList();
    }

    // ---------------- Açma / kısayol ----------------

    /// <summary>Paleti sahibin üstünde açar; zaten açıksa dokunmaz.</summary>
    public void Show(IWin32Window owner)
    {
        if (IsOpen) return;
        var f = new PaletteForm(this);
        _open = f;
        f.FormClosed += (_, _) => { if (ReferenceEquals(_open, f)) _open = null; f.Dispose(); };
        f.ShowCentered(owner);
    }

    /// <summary>Paleti kapatır.</summary>
    public void Close() { if (IsOpen) _open!.Close(); }

    /// <summary>Kısayolu forma bağlar (form etkinken yakalanır). Form tutamacı oluştuktan sonra çağırın.</summary>
    public void Attach(Form form, Keys hotkey = Keys.Control | Keys.K)
    {
        Detach();
        _attached = form;
        _hotkey = hotkey;
        Application.AddMessageFilter(this);
        form.FormClosed += OnAttachedClosed;
    }

    /// <summary>Kısayol bağlantısını kaldırır.</summary>
    public void Detach()
    {
        if (_attached == null) return;
        Application.RemoveMessageFilter(this);
        _attached.FormClosed -= OnAttachedClosed;
        _attached = null;
    }

    void OnAttachedClosed(object? s, FormClosedEventArgs e) => Detach();

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (m.Msg is not (0x100 or 0x104) || _attached == null || _attached.IsDisposed || IsOpen) return false;
        var key = (Keys)(int)(long)m.WParam & Keys.KeyCode;
        if ((key | Control.ModifierKeys) != _hotkey) return false;
        if (Form.ActiveForm != _attached) return false;
        _attached.BeginInvoke(() => Show(_attached));
        return true;
    }

    internal IReadOnlyList<OndaPaletteItem> Query(string text)
    {
        IEnumerable<OndaCommand> src = Commands;
        if (Provider != null && !string.IsNullOrWhiteSpace(text))
        {
            try { src = Commands.Concat(Provider(text)); } catch { /* sağlayıcı hatası aramayı bozmasın */ }
        }
        return Search(src, text, _recent, MaxResults, RecentGroupText);
    }

    internal void Run(OndaCommand cmd)
    {
        _recent.Remove(cmd);
        _recent.Insert(0, cmd);
        if (_recent.Count > 5) _recent.RemoveRange(5, _recent.Count - 5);
        Close();
        Executed?.Invoke(this, new OndaCommandEventArgs(cmd));
        cmd.Execute?.Invoke();
    }

    // ================= Pencere =================

    sealed class PaletteForm : Form
    {
        readonly OndaCommandPalette _owner;
        readonly PaletteView _view;
        bool _closing;

        public PaletteForm(OndaCommandPalette owner)
        {
            _owner = owner;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Padding = new Padding(1);
            BackColor = OndaTheme.Colors.Border;
            _view = new PaletteView(owner) { Dock = DockStyle.Fill };
            _view.Chosen += c => owner.Run(c);
            _view.HeightWanted += h => { if (IsHandleCreated) Height = h + 2; };
            Controls.Add(_view);
            ClientSize = new Size(_view.WidthPx + 2, _view.WantedHeight + 2);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80;        // TOOLWINDOW
                cp.ClassStyle |= 0x20000;  // gölge
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 2); }

        public void ShowCentered(IWin32Window owner)
        {
            Rectangle r;
            if (owner is Control c && c.FindForm() is { } f) r = f.Bounds;
            else r = Screen.PrimaryScreen!.WorkingArea;
            var wa = Screen.FromRectangle(r).WorkingArea;
            int x = r.Left + (r.Width - Width) / 2;
            int y = r.Top + (int)(r.Height * 0.18);
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - Width));
            y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - Height));
            Location = new Point(x, y);
            Show(owner);
            Activate();
            _view.FocusInput();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_closing || !IsHandleCreated) return;
            _closing = true;
            BeginInvoke(Close);
        }

        protected override void OnFormClosing(FormClosingEventArgs e) { _closing = true; base.OnFormClosing(e); }
    }

    // ================= Çizen kontrol =================

    sealed class PaletteView : OndaControl, IOndaAccessible
    {
        public int WidthPx => Dpi(620);
        int HeaderH => Dpi(56);
        int ItemH => Dpi(40);
        int GroupH => Dpi(28);
        int FooterH => Dpi(30);
        int MaxListH => Dpi(400);
        int EmptyH => Dpi(84);

        readonly OndaCommandPalette _palette;
        readonly TextBox _box = new() { BorderStyle = BorderStyle.None };
        static readonly Font BoxFont = new("Segoe UI", 12f);

        readonly record struct Row(string? Header, OndaPaletteItem? Item, int Y, int H);

        List<Row> _rows = new();
        List<int> _itemRows = new();   // _rows içindeki öğe satırlarının dizini
        string[] _words = Array.Empty<string>();
        int _sel, _scroll, _contentH, _hover = -1, _lastHeight;
        bool _anyIcon;

        public event Action<OndaCommand>? Chosen;
        public event Action<int>? HeightWanted;

        public PaletteView(OndaCommandPalette palette)
        {
            _palette = palette;
            _box.Font = BoxFont;
            _box.AccessibleName = palette.Placeholder;
            _box.AccessibleRole = AccessibleRole.Text;
            _box.TextChanged += (_, _) => Refill(true);
            _box.KeyDown += BoxKeyDown;
            _box.HandleCreated += (_, _) => SendMessage(_box.Handle, 0x1501, (IntPtr)1, _palette.Placeholder);
            Controls.Add(_box);
            ApplyTheme();
            Refill(true);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public int WantedHeight => HeaderH + 1 + ListH + FooterH;
        int ListH => _itemRows.Count == 0 ? EmptyH : Math.Min(_contentH + Dpi(8), MaxListH);
        Rectangle ListRect => new(0, HeaderH + 1, Width, ListH);

        public void FocusInput() => _box.Focus();

        void ApplyTheme()
        {
            _box.BackColor = C.Surface;
            _box.ForeColor = C.Text;
        }

        protected override void OnThemeChanged() => ApplyTheme();

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int bh = _box.Height;
            _box.SetBounds(Dpi(54), (HeaderH - bh) / 2, Math.Max(Dpi(10), Width - Dpi(54) - Dpi(20)), bh);
        }

        // ---- veri ----

        void Refill(bool resetSelection)
        {
            var items = _palette.Query(_box.Text);
            _words = OndaText.Words(_box.Text);
            _rows = new List<Row>();
            _itemRows = new List<int>();
            int y = Dpi(4);
            string? last = null;
            _anyIcon = false;
            foreach (var it in items)
            {
                if (it.Command.Icon.Length > 0) _anyIcon = true;
                if (it.Group.Length > 0 && it.Group != last)
                {
                    _rows.Add(new Row(it.Group, null, y, GroupH));
                    y += GroupH;
                }
                last = it.Group;
                _itemRows.Add(_rows.Count);
                _rows.Add(new Row(null, it, y, ItemH));
                y += ItemH;
            }
            _contentH = y - Dpi(4);
            if (resetSelection) { _sel = 0; _scroll = 0; }
            _sel = MathX.Clamp(_sel, 0, Math.Max(0, _itemRows.Count - 1));
            _hover = -1;
            ClampScroll();
            EnsureVisible();
            NotifyA11y();
            int h = WantedHeight;
            if (h != _lastHeight) { _lastHeight = h; HeightWanted?.Invoke(h); }
            Invalidate();
        }

        void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, Math.Max(0, _contentH + Dpi(8) - ListH));

        void EnsureVisible()
        {
            if (_itemRows.Count == 0) return;
            var r = _rows[_itemRows[_sel]];
            int top = r.Y, bottom = r.Y + r.H;
            // seçili ilk öğeyse üstündeki grup başlığı da görünsün
            if (_itemRows[_sel] > 0 && _rows[_itemRows[_sel] - 1].Header != null) top = _rows[_itemRows[_sel] - 1].Y;
            if (top - _scroll < 0) _scroll = top - Dpi(4);
            else if (bottom - _scroll > ListH - Dpi(4)) _scroll = bottom - ListH + Dpi(4);
            ClampScroll();
        }

        void MoveSelection(int delta)
        {
            if (_itemRows.Count == 0) return;
            _sel = (_sel + delta % _itemRows.Count + _itemRows.Count) % _itemRows.Count;
            EnsureVisible();
            Invalidate();
            NotifyA11y();
        }

        void Choose()
        {
            if (_itemRows.Count == 0) return;
            Chosen?.Invoke(_rows[_itemRows[_sel]].Item!.Command);
        }

        void BoxKeyDown(object? s, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: MoveSelection(1); break;
                case Keys.Up: MoveSelection(-1); break;
                case Keys.PageDown: MoveSelection(Math.Min(6, _itemRows.Count - 1 - _sel)); break;
                case Keys.PageUp: MoveSelection(-Math.Min(6, _sel)); break;
                case Keys.Enter: Choose(); break;
                case Keys.Escape: _palette.Close(); break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        // ---- fare ----

        int RowAt(Point p)
        {
            if (!ListRect.Contains(p)) return -1;
            int y = p.Y - ListRect.Top + _scroll;
            for (int i = 0; i < _itemRows.Count; i++)
            {
                var r = _rows[_itemRows[i]];
                if (y >= r.Y && y < r.Y + r.H) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = RowAt(e.Location);
            if (i != _hover)
            {
                _hover = i;
                if (i >= 0) { _sel = i; NotifyA11y(); }
                Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _box.Focus();
            if (e.Button != MouseButtons.Left) return;
            int i = RowAt(e.Location);
            if (i >= 0) { _sel = i; Choose(); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 120 * ItemH;
            ClampScroll();
            Invalidate();
        }

        // ---- çizim ----

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(C.Surface);
            g.Smooth();

            // arama simgesi
            Gfx.Text(g, "", OndaTheme.IconFont, new Rectangle(Dpi(18), 0, Dpi(24), HeaderH), C.TextMuted, Gfx.Center);

            using (var pen = new Pen(C.Border)) g.DrawLine(pen, 0, HeaderH, Width, HeaderH);

            // liste
            var lr = ListRect;
            var saved = g.Save();
            g.SetClip(lr);
            if (_itemRows.Count == 0)
                Gfx.Text(g, _palette.EmptyText, OndaTheme.Font, lr, C.TextMuted, Gfx.Center);
            else
                for (int k = 0; k < _rows.Count; k++)
                {
                    var r = _rows[k];
                    int y = lr.Top + r.Y - _scroll;
                    if (y + r.H < lr.Top || y > lr.Bottom) continue;
                    if (r.Header != null)
                        Gfx.Text(g, r.Header.ToUpper(OndaFormat.Tr), OndaTheme.FontSemiboldSmall, new Rectangle(Dpi(20), y, Width - Dpi(40), r.H), C.TextMuted);
                    else
                        PaintItem(g, r.Item!, new Rectangle(Dpi(8), y, Width - Dpi(16) - (_contentH + Dpi(8) > ListH ? Dpi(6) : 0), r.H), k == _itemRows[_sel]);
                }
            // kaydırma çubuğu
            if (_itemRows.Count > 0 && _contentH + Dpi(8) > ListH)
            {
                float total = _contentH + Dpi(8), th = Math.Max(Dpi(24f), ListH * ListH / total);
                float ty = lr.Top + (ListH - th) * _scroll / (total - ListH);
                Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, 90), new RectangleF(Width - Dpi(7), ty, Dpi(3), th), Dpi(1.5f));
            }
            g.Restore(saved);

            // alt çubuk
            int fy = lr.Bottom;
            using (var pen = new Pen(C.Border)) g.DrawLine(pen, 0, fy, Width, fy);
            using (var b = new SolidBrush(C.SurfaceAlt)) g.FillRectangle(b, 0, fy + 1, Width, Height - fy - 1);
            Gfx.Text(g, _palette.FooterText, OndaTheme.FontSmall, new Rectangle(Dpi(20), fy + 1, Width - Dpi(40), FooterH - 1), C.TextMuted);
        }

        void PaintItem(Graphics g, OndaPaletteItem it, Rectangle r, bool selected)
        {
            var cmd = it.Command;
            if (selected) Gfx.FillRound(g, ColorX.Blend(C.Surface, C.Primary, 0.13f), r, Dpi((float)Math.Max(4, OndaTheme.Radius - 2)));

            int x = r.Left + Dpi(12), right = r.Right - Dpi(12);
            if (_anyIcon)
            {
                if (cmd.Icon.Length > 0)
                    Gfx.Text(g, cmd.Icon, OndaTheme.IconFont, new Rectangle(x, r.Top, Dpi(22), r.Height), selected ? C.Primary : C.TextMuted, Gfx.Center);
                x += Dpi(34);
            }

            // sağ taraf: kısayol çipi ve ipucu
            if (cmd.Shortcut != Keys.None)
            {
                var kt = OndaActions.KeyText(cmd.Shortcut);
                var sz = Gfx.Measure(kt, OndaTheme.FontSmall);
                var chip = new Rectangle(right - sz.Width - Dpi(14), r.Top + (r.Height - Dpi(22)) / 2, sz.Width + Dpi(14), Dpi(22));
                Gfx.FillRound(g, selected ? ColorX.Blend(C.Surface, C.Primary, 0.12f) : C.SurfaceAlt, chip, Dpi(5f));
                Gfx.DrawRound(g, C.Border, chip, Dpi(5f));
                Gfx.Text(g, kt, OndaTheme.FontSmall, chip, C.TextMuted, Gfx.Center);
                right = chip.Left - Dpi(10);
            }
            if (cmd.Hint.Length > 0)
            {
                int w = Math.Min(Gfx.Measure(cmd.Hint, OndaTheme.FontSmall).Width + 2, (right - x) / 2);
                Gfx.Text(g, cmd.Hint, OndaTheme.FontSmall, new Rectangle(right - w, r.Top, w, r.Height), C.TextMuted, Gfx.Left | TextFormatFlags.Right);
                right -= w + Dpi(12);
            }

            PaintHighlighted(g, cmd.Text, new Rectangle(x, r.Top, Math.Max(0, right - x), r.Height), selected);
        }

        protected override void OnDpiScaleChanged() => Refill(false);

        // ---- erişilebilirlik ----

        protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

        void NotifyA11y()
        {
            if (_itemRows.Count == 0) return;
            A11yNotify(AccessibleEvents.SelectionAdd, _sel);
            A11yNotify(AccessibleEvents.Focus, _sel);
        }

#if NETFRAMEWORK
        string? IOndaAccessible.A11yDescription => null;
        AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
        string? IOndaAccessible.A11yDefaultAction => null;
        void IOndaAccessible.A11yDoDefaultAction() { }
#endif
        AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
        string IOndaAccessible.A11yName => _palette.Placeholder;
        string? IOndaAccessible.A11yValue => _itemRows.Count > 0 ? _rows[_itemRows[_sel]].Item!.Command.Text : null;
        int IOndaAccessible.A11yChildCount => _itemRows.Count;

        OndaA11yChild IOndaAccessible.A11yChild(int i)
        {
            var r = _rows[_itemRows[i]];
            var cmd = r.Item!.Command;
            string name = cmd.Hint.Length > 0 ? cmd.Text + ", " + cmd.Hint : cmd.Text;
            var bounds = new Rectangle(Dpi(8), ListRect.Top + r.Y - _scroll, Width - Dpi(16), r.H);
            return new(name, AccessibleRole.ListItem,
                AccessibleStates.Selectable | AccessibleStates.Focusable | (i == _sel ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None),
                bounds, null, OndaStrings.Current.ActionRun);
        }

        void IOndaAccessible.A11yChildAction(int i) { if (i >= 0 && i < _itemRows.Count) { _sel = i; Choose(); } }

        /// <summary>Metni parça parça çizer; eşleşen harfler Primary renkte ve kalın.</summary>
        void PaintHighlighted(Graphics g, string text, Rectangle r, bool selected)
        {
            var marks = OndaText.Highlights(text, _words);
            if (marks.Count == 0) { Gfx.Text(g, text, OndaTheme.Font, r, C.Text); return; }

            var saved = g.Save();
            g.SetClip(r, System.Drawing.Drawing2D.CombineMode.Intersect);
            int x = r.Left, pos = 0;
            void Run(int start, int len, bool hit)
            {
                if (len <= 0 || x >= r.Right) return;
                var s = text.Substring(start, len);
                var font = hit ? OndaTheme.FontSemibold : OndaTheme.Font;
                int w = Gfx.Measure(s, font).Width;
                Gfx.Text(g, s, font, new Rectangle(x, r.Top, w + 4, r.Height), hit ? C.Primary : C.Text, Gfx.Left & ~TextFormatFlags.EndEllipsis);
                x += w;
            }
            foreach (var (st, len) in marks)
            {
                Run(pos, st - pos, false);
                Run(st, len, true);
                pos = st + len;
            }
            Run(pos, text.Length - pos, false);
            g.Restore(saved);
        }
    }
}
