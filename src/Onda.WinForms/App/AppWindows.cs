using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Açılış ekranı: uygulama adı, durum yazısı ve belirsiz ilerleme çubuğu.</summary>
internal sealed class SplashForm : Form
{
    readonly OndaProgress _bar = new() { Indeterminate = true, Thickness = 4, TabStop = false };
    string _status;

    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);

    public SplashForm(string title, string status)
    {
        Text = title;
        _status = status;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = OndaTheme.Colors.Surface;
        ClientSize = new Size(Dpi(420), Dpi(160));
        AccessibleDescription = status;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon; }
        catch (Exception ex) when (ex is ArgumentException or IOException) { }
        Controls.Add(_bar);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Status { get => _status; set { _status = value; AccessibleDescription = value; Invalidate(); } }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.RoundCorners(Handle, 2);
        Native.BorderColor(Handle, OndaTheme.Colors.Border);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        _bar.SetBounds(Dpi(28), ClientSize.Height - Dpi(34), ClientSize.Width - Dpi(56), Dpi(6));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = OndaTheme.Colors;
        int w = ClientSize.Width - Dpi(56);
        Gfx.Text(e.Graphics, Text, OndaTheme.FontHeader, new Rectangle(Dpi(26), Dpi(28), w, Dpi(40)), c.Text);
        Gfx.Text(e.Graphics, _status, OndaTheme.Font, new Rectangle(Dpi(28), Dpi(74), w, Dpi(24)), c.TextMuted);
        using var p = new Pen(c.Border);
        e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }
}

/// <summary>Beklenmeyen hata penceresi: kısa açıklama, hatanın iletisi, günlüğün yeri; kopyala, kapat, devam et.</summary>
internal sealed class ErrorForm : OndaForm
{
    readonly OndaLabel _text = new() { AutoSize = false };
    readonly OndaTextBox _detail = new() { Multiline = true, ReadOnly = true };
    readonly OndaLabel _log = new() { Style = OndaLabelStyle.Caption, AutoSize = false, AutoEllipsis = true };
    readonly OndaButton _copy = new() { Kind = OndaButtonKind.Outline, Icon = "\uE8C8" };
    readonly OndaButton _close = new() { DialogResult = DialogResult.Abort };
    readonly OndaButton? _continue;

    public ErrorForm(string appName, Exception ex, string logFile, bool canContinue)
    {
        var s = OndaStrings.Current;
        Text = appName + " · " + s.AppErrorTitle;
        TitleIcon = "\uE783";
        ShowMinimizeButton = ShowMaximizeButton = false;
        Resizable = false;
        ShowInTaskbar = !canContinue;
        CloseOnEscape = true;
        ClientSize = new Size(OndaDpi.ScaleFor(560, DeviceDpi), OndaDpi.ScaleFor(330, DeviceDpi));

        _text.Text = canContinue ? s.AppErrorMessage : s.AppStartErrorMessage;
        _detail.Text = ex.Message;
        _log.Text = string.Format(s.AppLogFormat, logFile);
        _copy.Text = s.AppErrorCopy;
        _copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(OndaApp.Describe(ex)); _copy.Text = s.AppErrorCopied; }
            catch (ExternalException) { }       // pano başka bir programda açık
        };
        _close.Text = canContinue ? s.AppErrorClose : s.Close;
        _close.Kind = canContinue ? OndaButtonKind.Secondary : OndaButtonKind.Primary;
        Controls.AddRange(new Control[] { _text, _detail, _log, _copy, _close });
        AcceptButton = _close;
        if (canContinue)
        {
            _continue = new OndaButton { Text = s.AppErrorContinue, DialogResult = DialogResult.OK };
            Controls.Add(_continue);
            AcceptButton = _continue;
        }
        ActiveControl = _continue ?? _close;
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_log == null) return;
        int D(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
        bool rtl = RightToLeft == RightToLeft.Yes;
        void Place(Control c, int x, int y, int w, int h) => c.Bounds = rtl ? Gfx.Mirror(new Rectangle(x, y, w, h), ClientSize.Width) : new Rectangle(x, y, w, h);
        int pad = D(28), w = ClientSize.Width - pad * 2, top = D(CaptionHeight) + D(20), by = ClientSize.Height - D(22) - _close.Height;
        Place(_text, pad, top, w, D(44));
        Place(_detail, pad, top + D(52), w, by - D(44) - (top + D(52)));
        Place(_log, pad, by - D(36), w, D(20));
        Place(_copy, pad, by, D(180), _copy.Height);
        int x = ClientSize.Width - pad;
        if (_continue != null) { x -= D(120); Place(_continue, x, by, D(120), _continue.Height); x -= D(10); }
        Place(_close, x - D(150), by, D(150), _close.Height);
    }
}
