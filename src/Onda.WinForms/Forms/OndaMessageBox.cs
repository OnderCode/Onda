namespace Onda;

public enum OndaMessageKind { Info, Success, Warning, Error, Question }

/// <summary>Temalı mesaj kutusu. <c>if (OndaMessageBox.Ask(this, "Silinsin mi?")) ...</c></summary>
public static class OndaMessageBox
{
    public static DialogResult Show(IWin32Window? owner, string text, string title = "Bilgi",
        OndaMessageKind kind = OndaMessageKind.Info, MessageBoxButtons buttons = MessageBoxButtons.OK)
    {
        using var f = new MessageForm(text, title, kind, buttons);
        f.StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        return owner is null ? f.ShowDialog() : f.ShowDialog(owner);
    }

    public static bool Ask(IWin32Window? owner, string text, string title = "Onay")
        => Show(owner, text, title, OndaMessageKind.Question, MessageBoxButtons.YesNo) == DialogResult.Yes;

    public static void Info(IWin32Window? owner, string text, string title = "Bilgi") => Show(owner, text, title, OndaMessageKind.Info);
    public static void Success(IWin32Window? owner, string text, string title = "Başarılı") => Show(owner, text, title, OndaMessageKind.Success);
    public static void Warning(IWin32Window? owner, string text, string title = "Uyarı") => Show(owner, text, title, OndaMessageKind.Warning);
    public static void Error(IWin32Window? owner, string text, string title = "Hata") => Show(owner, text, title, OndaMessageKind.Error);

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
        const int W = 460, Pad = 24, IconD = 44;
        readonly string _text;
        readonly OndaMessageKind _kind;
        readonly int _textH;

        public MessageForm(string text, string title, OndaMessageKind kind, MessageBoxButtons buttons)
        {
            _text = text; _kind = kind;
            Text = title;
            ShowInTaskbar = false;
            ShowMinimizeButton = ShowMaximizeButton = false;
            Resizable = false;
            CloseOnEscape = true;

            int textW = W - Pad * 2 - IconD - 16;
            _textH = Math.Max(IconD, TextRenderer.MeasureText(text, OndaTheme.Font, new Size(textW, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height);
            Size = new Size(W, CaptionHeight + Pad + _textH + Pad + 36 + 18);

            var defs = buttons switch
            {
                MessageBoxButtons.OKCancel => new[] { ("Tamam", DialogResult.OK), ("Vazgeç", DialogResult.Cancel) },
                MessageBoxButtons.YesNo => new[] { ("Evet", DialogResult.Yes), ("Hayır", DialogResult.No) },
                MessageBoxButtons.YesNoCancel => new[] { ("Evet", DialogResult.Yes), ("Hayır", DialogResult.No), ("Vazgeç", DialogResult.Cancel) },
                MessageBoxButtons.RetryCancel => new[] { ("Tekrar dene", DialogResult.Retry), ("Vazgeç", DialogResult.Cancel) },
                _ => new[] { ("Tamam", DialogResult.OK) },
            };

            int x = W - Pad, y = Height - 18 - 36;
            for (int i = defs.Length - 1; i >= 0; i--)
            {
                var (caption, result) = defs[i];
                var b = new OndaButton
                {
                    Text = caption,
                    DialogResult = result,
                    Kind = i == 0 ? (kind == OndaMessageKind.Error ? OndaButtonKind.Danger : OndaButtonKind.Primary) : OndaButtonKind.Secondary,
                    Size = new Size(Math.Max(96, Gfx.Measure(caption, OndaTheme.Font).Width + 36), 36),
                };
                x -= b.Width;
                b.Location = new Point(x, y);
                x -= 8;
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
            int top = CaptionHeight + Pad;
            using (var b = new SolidBrush(ColorX.Alpha(color, 36))) g.FillEllipse(b, Pad, top, IconD, IconD);
            Gfx.Text(g, glyph, OndaTheme.IconFontLarge, new Rectangle(Pad, top, IconD, IconD), color, Gfx.Center);

            int tx = Pad + IconD + 16;
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | (_textH <= IconD ? TextFormatFlags.VerticalCenter : 0);
            TextRenderer.DrawText(g, _text, OndaTheme.Font, new Rectangle(tx, top, W - tx - Pad, _textH), OndaTheme.Colors.Text, flags);
        }
    }
}
