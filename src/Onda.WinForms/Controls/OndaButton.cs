using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

public enum OndaButtonKind
{
    /// <summary>Dolu ana renk; sayfanın asıl işlemi.</summary>
    Primary,
    /// <summary>Yüzey renginde, kenarlıklı yardımcı buton.</summary>
    Secondary,
    /// <summary>Saydam zemin, renkli kenarlık ve yazı.</summary>
    Outline,
    /// <summary>Kenarlıksız; yalnız üzerine gelince hafif zemin alır.</summary>
    Ghost,
    /// <summary>Rengin yumuşak, açık tonlu zemini.</summary>
    Soft,
    /// <summary>Dolu kırmızı; silme gibi geri alınamaz işlemler.</summary>
    Danger,
    /// <summary>Dolu yeşil; onay ve başarı işlemleri.</summary>
    Success,
    /// <summary>Dolu turuncu; dikkat gerektiren işlemler.</summary>
    Warning
}
public enum OndaButtonShape
{
    /// <summary>Tema köşe yuvarlaklığında yuvarlatılmış köşeler.</summary>
    Rounded,
    /// <summary>Tam yuvarlak uçlu hap şekli.</summary>
    Pill,
    /// <summary>Neredeyse köşeli, çok hafif yuvarlatılmış.</summary>
    Sharp
}
public enum OndaButtonSize
{
    /// <summary>Küçük buton (30 px yükseklik, mantıksal).</summary>
    Small,
    /// <summary>Orta buton (36 px yükseklik, varsayılan).</summary>
    Medium,
    /// <summary>Büyük buton (44 px yükseklik).</summary>
    Large
}

/// <summary>Hazır işlem tipleri: metni, ikonu ve rengi otomatik ayarlar.</summary>
public enum OndaAction
{
    /// <summary>Hazır işlem yok; metin ve ikon elle verilir.</summary>
    None,
    /// <summary>Kaydet.</summary>
    Save,
    /// <summary>Yeni kayıt.</summary>
    New,
    /// <summary>Düzenle.</summary>
    Edit,
    /// <summary>Sil.</summary>
    Delete,
    /// <summary>İptal.</summary>
    Cancel,
    /// <summary>Kapat.</summary>
    Close,
    /// <summary>Tamam.</summary>
    Ok,
    /// <summary>Ara.</summary>
    Search,
    /// <summary>Yenile.</summary>
    Refresh,
    /// <summary>Yazdır.</summary>
    Print,
    /// <summary>Dışa aktar.</summary>
    Export,
    /// <summary>Excel'e aktar.</summary>
    Excel,
    /// <summary>Filtrele.</summary>
    Filter,
    /// <summary>Geri.</summary>
    Back,
    /// <summary>İleri.</summary>
    Next,
    /// <summary>Gönder.</summary>
    Send,
    /// <summary>Yükle.</summary>
    Upload,
    /// <summary>İndir.</summary>
    Download,
    /// <summary>Ayarlar.</summary>
    Settings,
    /// <summary>Kopyala.</summary>
    Copy,
    /// <summary>Geri al.</summary>
    Undo,
    /// <summary>Yinele.</summary>
    Redo
}

public static class OndaActions
{
    /// <summary>Eylemin metni (<see cref="OndaStrings.Current"/>), ikonu ve stili.</summary>
    public static (string Text, string Icon, OndaButtonKind Kind) Get(OndaAction a) => Get(a, OndaStrings.Current);

    static (string Text, string Icon, OndaButtonKind Kind) Get(OndaAction a, OndaStrings S) => a switch
    {
        OndaAction.Save => (S.Save, "", OndaButtonKind.Primary),
        OndaAction.New => (S.New, "", OndaButtonKind.Primary),
        OndaAction.Edit => (S.Edit, "", OndaButtonKind.Soft),
        OndaAction.Delete => (S.Delete, "", OndaButtonKind.Danger),
        OndaAction.Cancel => (S.Cancel, "", OndaButtonKind.Secondary),
        OndaAction.Close => (S.Close, "", OndaButtonKind.Secondary),
        OndaAction.Ok => (S.Ok, "", OndaButtonKind.Primary),
        OndaAction.Search => (S.Search, "", OndaButtonKind.Soft),
        OndaAction.Refresh => (S.Refresh, "", OndaButtonKind.Secondary),
        OndaAction.Print => (S.Print, "", OndaButtonKind.Secondary),
        OndaAction.Export => (S.Export, "", OndaButtonKind.Secondary),
        OndaAction.Excel => (S.Excel, "", OndaButtonKind.Success),
        OndaAction.Filter => (S.Filter, "", OndaButtonKind.Secondary),
        OndaAction.Back => (S.Back, "", OndaButtonKind.Ghost),
        OndaAction.Next => (S.Next, "", OndaButtonKind.Primary),
        OndaAction.Send => (S.Send, "", OndaButtonKind.Primary),
        OndaAction.Upload => (S.Upload, "", OndaButtonKind.Secondary),
        OndaAction.Download => (S.Download, "", OndaButtonKind.Secondary),
        OndaAction.Settings => (S.Settings, "", OndaButtonKind.Ghost),
        OndaAction.Copy => (S.Copy, "", OndaButtonKind.Secondary),
        OndaAction.Undo => (S.Undo, "", OndaButtonKind.Ghost),
        OndaAction.Redo => (S.Redo, "", OndaButtonKind.Ghost),
        _ => ("", "", OndaButtonKind.Primary),
    };

    /// <summary>Tuş birleşimini okunur metne çevirir (örn. Ctrl+Shift+N, Del, Enter); <see cref="Keys.None"/> için boş döner.</summary>
    public static string KeyText(Keys k)
    {
        if (k == Keys.None) return "";
        var parts = new List<string>();
        if ((k & Keys.Control) != 0) parts.Add("Ctrl");
        if ((k & Keys.Shift) != 0) parts.Add("Shift");
        if ((k & Keys.Alt) != 0) parts.Add("Alt");
        var key = k & Keys.KeyCode;
        parts.Add(key switch
        {
            Keys.Delete => "Del",
            Keys.Insert => "Ins",
            Keys.Return => "Enter",
            Keys.Escape => "Esc",
            >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
            _ => key.ToString(),
        });
        return string.Join("+", parts);
    }
}

/// <summary>
/// Modern buton: 8 görünüm, hazır işlem tipleri (Action), şekil, boyut, degrade,
/// rozet, klavye kısayolu, dalga (ripple) efekti ve yükleniyor (Busy) durumu.
/// </summary>
[DefaultEvent("Click"), ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaButton))]
public class OndaButton : OndaControl, IButtonControl, IOndaAccessible
{
    OndaButtonKind _kind = OndaButtonKind.Primary;
    OndaButtonShape _shape = OndaButtonShape.Rounded;
    OndaButtonSize _size = OndaButtonSize.Medium;
    OndaAction _action;
    string _icon = "", _badge = "";
    bool _busy, _gradient, _showShortcut = true;
    Color _custom = Color.Empty;
    Keys _shortcut;
    float _spin, _rippleT = 1f;
    Point _ripplePt;

    public OndaButton()
    {
        Size = new Size(Dpi(120), Dpi(36));
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Butonun görünüm türü (renk ve doluluk).</summary>
    [Category("Onda"), DefaultValue(OndaButtonKind.Primary)]
    public OndaButtonKind Kind { get => _kind; set { _kind = value; Invalidate(); } }

    /// <summary>Kaydet, Sil, Yeni… seçince metin, ikon ve renk kendiliğinden gelir.</summary>
    [Category("Onda"), DefaultValue(OndaAction.None)]
    public OndaAction Action
    {
        get => _action;
        set
        {
            var old = OndaActions.Get(_action);
            _action = value;
            if (value != OndaAction.None)
            {
                var a = OndaActions.Get(value);
                if (string.IsNullOrEmpty(Text) || Text == old.Text || Text == Name) Text = a.Text;
                _icon = a.Icon;
                _kind = a.Kind;
            }
            Invalidate();
        }
    }

    /// <summary>Köşe şekli: yuvarlatılmış, hap ya da köşeli.</summary>
    [Category("Onda"), DefaultValue(OndaButtonShape.Rounded)]
    public OndaButtonShape Shape { get => _shape; set { _shape = value; Invalidate(); } }

    /// <summary>Buton boyutu; seçilince yükseklik ve yazı tipi de değişir.</summary>
    [Category("Onda"), DefaultValue(OndaButtonSize.Medium)]
    public OndaButtonSize ButtonSize
    {
        get => _size;
        set { _size = value; Height = Dpi(value switch { OndaButtonSize.Small => 30, OndaButtonSize.Large => 44, _ => 36 }); Invalidate(); }
    }

    /// <summary>Segoe Fluent Icons glifi. Örn: "" (kaydet).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Invalidate(); } }

    /// <summary>Temanın yerine kendi rengin. Boşsa türün rengi kullanılır.</summary>
    [Category("Onda")]
    public Color CustomColor { get => _custom; set { _custom = value; Invalidate(); } }
    bool ShouldSerializeCustomColor() => !_custom.IsEmpty;
    void ResetCustomColor() => _custom = Color.Empty;

    /// <summary>Dolu butonlarda çapraz renk geçişi.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Gradient { get => _gradient; set { _gradient = value; Invalidate(); } }

    /// <summary>Sağ üstte küçük rozet. Örn: "3", "Yeni".</summary>
    [Category("Onda"), DefaultValue("")]
    public string Badge { get => _badge; set { _badge = value ?? ""; Invalidate(); } }

    /// <summary>Formun her yerinden bu tuşla tıklanır (OndaForm içinde). Örn: F2, Ctrl+N.</summary>
    [Category("Onda"), DefaultValue(Keys.None)]
    public Keys Shortcut { get => _shortcut; set { _shortcut = value; Invalidate(); } }

    /// <summary>Kısayol tuşu (<see cref="Shortcut"/>) buton üzerinde ipucu olarak gösterilsin mi?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowShortcut { get => _showShortcut; set { _showShortcut = value; Invalidate(); } }

    /// <summary>Yükleniyor durumu: döner halka gösterilir, tıklama yok sayılır ve imleç bekleme imleci olur.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Busy
    {
        get => _busy;
        set { _busy = value; Cursor = value ? Cursors.WaitCursor : Cursors.Hand; if (value) Animate(); Invalidate(); }
    }

    /// <summary>Tıklanınca bulunduğu formun <see cref="Form.DialogResult"/> değeri olarak atanır; <see cref="DialogResult.None"/> ise atanmaz.</summary>
    [Category("Behavior"), DefaultValue(DialogResult.None)]
    public DialogResult DialogResult { get; set; }

    /// <summary><see cref="IButtonControl"/> gereği; bu butonda bir işlem yapmaz.</summary>
    public void NotifyDefault(bool value) { }

    /// <summary>Butona tıklanmış gibi <c>Click</c> olayını tetikler; seçilemiyorsa, devre dışıysa ya da <see cref="Busy"/> ise bir şey yapmaz.</summary>
    public void PerformClick()
    {
        if (CanSelect && !_busy && Enabled) OnClick(EventArgs.Empty);
    }

    // ---------------- Komut (ICommand) ----------------

    System.Windows.Input.ICommand? _command;
    object? _commandParam;

    /// <summary>
    /// Tıklanınca (CanExecute doğruysa) çalıştırılan komut (MVVM). Komutun <c>CanExecuteChanged</c> olayı <see cref="Control.Enabled"/> değerini günceller;
    /// olay başka iş parçacığından gelirse arayüz iş parçacığına aktarılır. Var olan <c>Click</c> olayı aynen çalışır.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public System.Windows.Input.ICommand? Command
    {
        get => _command;
        set
        {
            if (ReferenceEquals(_command, value)) return;
            if (_command != null) _command.CanExecuteChanged -= OnCommandCanExecuteChanged;
            _command = value;
            if (_command != null) _command.CanExecuteChanged += OnCommandCanExecuteChanged;
            SyncCommandEnabled();
        }
    }

    /// <summary><see cref="Command"/>'a CanExecute/Execute'ta verilen parametre.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? CommandParameter
    {
        get => _commandParam;
        set { _commandParam = value; SyncCommandEnabled(); }
    }

    void OnCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired)
        {
            try { BeginInvoke(new Action(SyncCommandEnabled)); } catch (InvalidOperationException) { }
        }
        else SyncCommandEnabled();
    }

    void SyncCommandEnabled()
    {
        if (_command == null || IsDisposed) return;
        bool can;
        try { can = _command.CanExecute(_commandParam); } catch { can = false; }
        if (Enabled != can) Enabled = can;
    }

    void RunCommand()
    {
        var cmd = _command;
        if (cmd != null && cmd.CanExecute(_commandParam)) cmd.Execute(_commandParam);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _command != null) { _command.CanExecuteChanged -= OnCommandCanExecuteChanged; _command = null; }
        base.Dispose(disposing);
    }


    // ---------------- Davranış ----------------

    protected override void OnClick(EventArgs e)
    {
        if (_busy) return;
        if (DialogResult != DialogResult.None && FindForm() is { } f) f.DialogResult = DialogResult;
        base.OnClick(e);
        RunCommand();
    }

    readonly Tween _press = new();

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_busy) { _ripplePt = e.Location; _rippleT = 0f; Animate(); }
        base.OnMouseDown(e);
        Animate();
    }

    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Animate(); }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { _ripplePt = new Point(Width / 2, Height / 2); _rippleT = 0f; Animate(); PerformClick(); }
        base.OnKeyUp(e);
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        float pt = IsPressed && Enabled ? 1f : 0f;
        if (_press.Target != pt) _press.To(pt, pt > 0 ? 80 : 160, OndaMotion.EaseOut);
        if (_press.Advance()) more = true;
        if (_rippleT < 1f) { _rippleT = Math.Min(1f, _rippleT + 0.045f); more = true; }
        if (_busy) { _spin = (_spin + 9) % 360; more = true; }
        return more;
    }

    // ---------------- Çizim ----------------

    /// <summary>İçeriğin ortalanacağı alandan sağda ayrılan genişlik (bölünmüş düğmenin ok alanı).</summary>
    private protected virtual int ContentReserve => 0;

    private protected override bool SupportsRtl => true;

    // sağdan sola: ikon, metin ve kısayol bloğu ile rozet yansır (ayırıcı alan bırakan türevler SupportsRtl'yi kapatır)
    Rectangle RtlBox(Rectangle r) => IsRtl && SupportsRtl ? Mirror(r) : r;
    RectangleF RtlBox(RectangleF r) => IsRtl && SupportsRtl ? RtlRect(r) : r;

    private protected float Radius => _shape switch
    {
        OndaButtonShape.Pill => Height / 2f,
        OndaButtonShape.Sharp => Dpi(2f),
        _ => Dpi((float)OndaTheme.Radius),
    };

    Color BaseColor => !_custom.IsEmpty ? _custom : _kind switch
    {
        OndaButtonKind.Danger => C.Danger,
        OndaButtonKind.Success => C.Success,
        OndaButtonKind.Warning => C.Warning,
        _ => C.Primary,
    };

    private protected bool IsFilled => _kind is OndaButtonKind.Primary or OndaButtonKind.Danger or OndaButtonKind.Success or OndaButtonKind.Warning;

    private protected (Color bg, Color fg, Color border) Colors()
    {
        var c = C;
        var b = BaseColor;
        float h = HoverT;
        Color bg, fg, bd = Color.Transparent;
        switch (_kind)
        {
            case OndaButtonKind.Secondary:
                bg = ColorX.Blend(c.SurfaceAlt, ColorX.Blend(c.SurfaceAlt, c.Text, 0.09f), h);
                fg = c.Text; bd = c.Border; break;
            case OndaButtonKind.Outline:
                bg = ColorX.Alpha(b, (int)(24 * h)); fg = ColorX.Readable(b); bd = ColorX.Readable(b); break;
            case OndaButtonKind.Ghost:
                bg = ColorX.Alpha(c.Text, (int)(20 * h)); fg = _custom.IsEmpty ? c.Text : ColorX.Readable(b); break;
            case OndaButtonKind.Soft:
                bg = ColorX.Alpha(b, 30 + (int)(22 * h)); fg = ColorX.Readable(b); break;
            default:
                bg = ColorX.Blend(b, ColorX.Shade(b, -0.12f), h); fg = Color.White; break;
        }
        if (IsPressed) bg = bg.A < 255 ? ColorX.Alpha(bg, bg.A + 30) : ColorX.Shade(bg, -0.1f);
        if (!Enabled)
        {
            bg = ColorX.Alpha(bg, bg.A / 2);
            fg = ColorX.Blend(fg, c.Background, 0.5f);
            bd = ColorX.Alpha(bd, bd.A / 2);
        }
        return (bg, fg, bd);
    }

    Font TextFont => _size switch
    {
        OndaButtonSize.Small => OndaTheme.FontSemiboldSmall,
        OndaButtonSize.Large => OndaTheme.FontSemiboldLarge,
        _ => OndaTheme.FontSemibold,
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var (bg, fg, border) = Colors();
        var rect = new RectangleF(0, 0, Width, Height);
        // basılıyken zemin hafifçe içeri çekilir (içe basma hissi)
        if (_press.Value > 0.01f) rect = RectangleF.Inflate(rect, -Dpi(1.25f) * _press.Value, -Dpi(1.25f) * _press.Value);
        float rad = Radius;
        using var path = Gfx.Round(rect, rad);

        // zemin
        if (_gradient && IsFilled && Enabled)
        {
            var b = BaseColor;
            var c1 = ColorX.Blend(ColorX.Shade(b, 0.08f), ColorX.Shade(b, -0.04f), HoverT);
            var c2 = ColorX.Blend(ColorX.HueShift(b, 38), ColorX.Shade(ColorX.HueShift(b, 38), -0.12f), HoverT);
            using var lg = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.ForwardDiagonal);
            g.FillPath(lg, path);
        }
        else if (bg.A > 0)
        {
            using var br = new SolidBrush(bg);
            g.FillPath(br, path);
        }
        Gfx.DrawRound(g, border, rect, rad);

        // dalga efekti
        if (_rippleT < 1f)
        {
            float maxR = (float)Math.Sqrt(Width * Width + Height * Height);
            float r = maxR * Animator.EaseOut(_rippleT);
            var rc = IsFilled ? Color.White : fg;
            var state = g.Save();
            g.SetClip(path);
            using (var rb = new SolidBrush(ColorX.Alpha(rc, (int)(70 * (1 - _rippleT))))) g.FillEllipse(rb, _ripplePt.X - r, _ripplePt.Y - r, r * 2, r * 2);
            g.Restore(state);
        }

        if (ShowFocusRing)
            Gfx.DrawRound(g, ColorX.Alpha(IsFilled ? Color.White : C.Primary, 170), RectangleF.Inflate(rect, -Dpi(3), -Dpi(3)), Math.Max(1, rad - Dpi(3)), Dpi(1.5f));

        // içerik: [ikon] metin [kısayol]
        var font = TextFont;
        string text = Text;
        string hint = _showShortcut && _shortcut != Keys.None && text.Length > 0 ? OndaActions.KeyText(_shortcut) : "";
        bool hasIcon = _busy || _icon.Length > 0;
        int iconW = hasIcon ? Dpi(16) : 0;
        int textW = text.Length > 0 ? Gfx.Measure(text, font).Width : 0;
        int hintW = hint.Length > 0 ? Gfx.Measure(hint, OndaTheme.FontSmall).Width + Dpi(10) : 0;
        int gap = hasIcon && textW > 0 ? Dpi(8) : 0;
        int x = (Width - ContentReserve - (iconW + gap + textW + hintW)) / 2;

        if (_busy)
        {
            using var pen = new Pen(fg, Dpi(2f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            int sp = Dpi(14);
            {
                var sr = RtlBox(new RectangleF(x + Dpi(1), (Height - sp) / 2f, sp, sp));
                g.DrawArc(pen, sr.X, sr.Y, sr.Width, sr.Height, _spin, 270);
            }
        }
        else if (hasIcon)
            Gfx.Text(g, _icon, _size == OndaButtonSize.Large ? OndaTheme.IconFontLarge : OndaTheme.IconFont, RtlBox(new Rectangle(x - Dpi(4), 0, iconW + Dpi(8), Height)), fg, Gfx.Center);

        if (textW > 0)
            Gfx.Text(g, text, font, RtlBox(new Rectangle(x + iconW + gap, 0, textW + Dpi(4), Height)), fg, Gfx.Left);

        if (hintW > 0)
            Gfx.Text(g, hint, OndaTheme.FontSmall, RtlBox(new Rectangle(x + iconW + gap + textW + Dpi(10), 1, hintW, Height)), ColorX.Blend(fg, bg.A > 200 ? bg : C.Background, 0.4f), Gfx.Left);

        // rozet
        if (_badge.Length > 0)
        {
            var bs = Gfx.Measure(_badge, OndaTheme.FontSemiboldSmall);
            int bw = Math.Max(Dpi(18), bs.Width + Dpi(10));
            var br = RtlBox(new RectangleF(Width - bw - Dpi(3), Dpi(3), bw, Dpi(18)));
            Gfx.FillRound(g, C.Danger, br, Dpi(9f));
            Gfx.Text(g, _badge, OndaTheme.FontSemiboldSmall, Rectangle.Round(br), Color.White, Gfx.Center);
        }
        PaintFindMark(g);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => default;
    void IOndaAccessible.A11yChildAction(int i) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PushButton;
    string IOndaAccessible.A11yName => Text.Length > 0 ? Text : _action != OndaAction.None ? OndaActions.Get(_action).Text : "";
    string? IOndaAccessible.A11yValue => _badge.Length > 0 ? _badge : null;
    AccessibleStates IOndaAccessible.A11yState => _busy ? AccessibleStates.Busy : AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => OndaStrings.Current.ActionClick;
    void IOndaAccessible.A11yDoDefaultAction() => PerformClick();
}
