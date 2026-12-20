namespace Onda;

public enum OndaMessageKind
{
    /// <summary>Bilgi mesajı.</summary>
    Info,
    /// <summary>Başarı mesajı.</summary>
    Success,
    /// <summary>Uyarı mesajı.</summary>
    Warning,
    /// <summary>Hata mesajı.</summary>
    Error,
    /// <summary>Soru; onay istemek için.</summary>
    Question
}

/// <summary>Temalı mesaj kutusu. <c>if (OndaMessageBox.Ask(this, "Silinsin mi?")) ...</c></summary>
public static class OndaMessageBox
{
    /// <summary>Mesaj kutusu açıkken sahibi pencere karartılsın mı? (varsayılan: evet)</summary>
    public static bool DimOwner { get; set; } = true;

    /// <summary>Mesaj kutusu gösterir. Başlık verilmezse türe göre <see cref="OndaStrings.Current"/>'tan alınır (Bilgi, Uyarı…).</summary>
    public static DialogResult Show(IWin32Window? owner, string text, string? title = null,
        OndaMessageKind kind = OndaMessageKind.Info, MessageBoxButtons buttons = MessageBoxButtons.OK)
    {
        // sağdan sola: sahibi (ya da etkin) pencerenin yönü izlenir
        bool rtl = (owner as Control ?? Form.ActiveForm)?.RightToLeft == RightToLeft.Yes;
        using var f = new MessageForm(text, title ?? DefaultTitle(kind), kind, buttons, rtl);
        f.DimOwner = DimOwner && owner is not null;
        f.AnimateOpen = true;
        f.StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        return owner is null ? f.ShowDialog() : f.ShowDialog(owner);
    }

    /// <summary>Evet/Hayır sorusu sorar; Evet seçilirse <c>true</c> döner. Başlık verilmezse "Onay" başlığı kullanılır.</summary>
    public static bool Ask(IWin32Window? owner, string text, string? title = null)
        => Show(owner, text, title ?? OndaStrings.Current.Confirm, OndaMessageKind.Question, MessageBoxButtons.YesNo) == DialogResult.Yes;

    /// <summary>Bilgi mesajı gösterir.</summary>
    public static void Info(IWin32Window? owner, string text, string? title = null) => Show(owner, text, title, OndaMessageKind.Info);
    /// <summary>Başarı mesajı gösterir.</summary>
    public static void Success(IWin32Window? owner, string text, string? title = null) => Show(owner, text, title, OndaMessageKind.Success);
    /// <summary>Uyarı mesajı gösterir.</summary>
    public static void Warning(IWin32Window? owner, string text, string? title = null) => Show(owner, text, title, OndaMessageKind.Warning);
    /// <summary>Hata mesajı gösterir.</summary>
    public static void Error(IWin32Window? owner, string text, string? title = null) => Show(owner, text, title, OndaMessageKind.Error);

    /// <summary>Mesaj türünün varsayılan başlığı (Bilgi, Başarılı, Uyarı, Hata, Soru).</summary>
    public static string DefaultTitle(OndaMessageKind kind)
    {
        var s = OndaStrings.Current;
        return kind switch
        {
            OndaMessageKind.Success => s.Success,
            OndaMessageKind.Warning => s.Warning,
            OndaMessageKind.Error => s.Error,
            OndaMessageKind.Question => s.Question,
            _ => s.Info,
        };
    }

    internal static (string glyph, Color color) Visual(OndaMessageKind k)
    {
        var c = OndaTheme.Colors;
        return k switch
        {
            OndaMessageKind.Success => ("", c.Success),
            OndaMessageKind.Warning => ("", c.Warning),
            OndaMessageKind.Error => ("", c.Danger),
            OndaMessageKind.Question => ("", c.Primary),
            _ => ("", c.Info),
        };
    }

    sealed class MessageForm : OndaForm
    {
        int W => Dpi(460);
        int Pad => Dpi(24);
        int IconD => Dpi(44);
        int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
        readonly string _text;
        readonly OndaMessageKind _kind;
        readonly int _textH;

        public MessageForm(string text, string title, OndaMessageKind kind, MessageBoxButtons buttons, bool rtl)
        {
            _text = text; _kind = kind;
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            Text = title;
            ShowInTaskbar = false;
            ShowMinimizeButton = ShowMaximizeButton = false;
            Resizable = false;
            CloseOnEscape = true;
            AccessibleName = title;
            AccessibleDescription = text;

            int textW = W - Pad * 2 - IconD - Dpi(16);
            _textH = Math.Max(IconD, TextRenderer.MeasureText(text, OndaTheme.Font, new Size(textW, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height);
            Size = new Size(W, CaptionPx + Pad + _textH + Pad + Dpi(36) + Dpi(18));

            var s = OndaStrings.Current;
            var defs = buttons switch
            {
                MessageBoxButtons.OKCancel => new[] { (s.Ok, DialogResult.OK), (s.Cancel, DialogResult.Cancel) },
                MessageBoxButtons.YesNo => new[] { (s.Yes, DialogResult.Yes), (s.No, DialogResult.No) },
                MessageBoxButtons.YesNoCancel => new[] { (s.Yes, DialogResult.Yes), (s.No, DialogResult.No), (s.Cancel, DialogResult.Cancel) },
                MessageBoxButtons.RetryCancel => new[] { (s.Retry, DialogResult.Retry), (s.Cancel, DialogResult.Cancel) },
                _ => new[] { (s.Ok, DialogResult.OK) },
            };

            int x = W - Pad, y = Height - Dpi(18) - Dpi(36);
            for (int i = defs.Length - 1; i >= 0; i--)
            {
                var (caption, result) = defs[i];
                var b = new OndaButton
                {
                    Text = caption,
                    DialogResult = result,
                    Kind = i == 0 ? (kind == OndaMessageKind.Error ? OndaButtonKind.Danger : OndaButtonKind.Primary) : OndaButtonKind.Secondary,
                    Size = new Size(Math.Max(Dpi(96), Gfx.Measure(caption, OndaTheme.Font).Width + Dpi(36)), Dpi(36)),
                };
                x -= b.Width;
                b.Location = new Point(rtl ? W - x - b.Width : x, y);
                x -= Dpi(8);
                Controls.Add(b);
                if (i == 0) { AcceptButton = b; b.TabIndex = 0; }
                if (result is DialogResult.Cancel or DialogResult.No || defs.Length == 1) CancelButton = b;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            (AcceptButton as Control)?.Focus();
            System.Media.SystemSounds.Asterisk.Play();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Smooth();
            var (glyph, color) = Visual(_kind);
            int top = CaptionPx + Pad;
            bool rtl = RightToLeft == RightToLeft.Yes;
            Rectangle M(Rectangle r) => rtl ? Gfx.Mirror(r, Width) : r;
            var ir = M(new Rectangle(Pad, top, IconD, IconD));
            using (var b = new SolidBrush(ColorX.Alpha(color, 36))) g.FillEllipse(b, ir);
            Gfx.Text(g, glyph, OndaTheme.IconFontLarge, ir, color, Gfx.Center);

            int tx = Pad + IconD + Dpi(16);
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | (_textH <= IconD ? TextFormatFlags.VerticalCenter : 0)
                | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0);
            TextRenderer.DrawText(g, _text, OndaTheme.Font, M(new Rectangle(tx, top, W - tx - Pad, _textH)), OndaTheme.Colors.Text, flags);
        }
    }
}
