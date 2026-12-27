using System.Runtime.InteropServices;

namespace Onda;

/// <summary>
/// Piksel piksel saydam (gölgesi ve yuvarlak köşesi olan), odak çalmayan pencere. İçeriği hazır bir bitmap'tir;
/// taşıma ve soldurma bitmap'i yeniden yüklemez.
/// </summary>
internal class OndaLayeredWindow : Form
{
    readonly int _exStyle;
    IntPtr _memDc, _hBmp, _oldBmp;
    Size _size;

    /// <param name="clickThrough">Fare olayları alttaki pencereye geçer.</param>
    /// <param name="topMost">Bütün pencerelerin üstünde durur (sahibi olmayan pencereler için).</param>
    public OndaLayeredWindow(bool clickThrough, bool topMost)
    {
        // LAYERED | NOACTIVATE | TOOLWINDOW
        _exStyle = 0x80000 | 0x08000000 | 0x80 | (clickThrough ? 0x20 : 0) | (topMost ? 0x8 : 0);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= _exStyle;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } // WM_MOUSEACTIVATE → MA_NOACTIVATE
        base.WndProc(ref m);
    }

    /// <summary>Gösterilecek bitmap (Format32bppPArgb). Kopyası alınır; ekrana <see cref="Present"/> ile yansır.</summary>
    public void SetBitmap(Bitmap bmp)
    {
        FreeBitmap();
        var screenDc = GetDC(IntPtr.Zero);
        try { _memDc = CreateCompatibleDC(screenDc); }
        finally { ReleaseDC(IntPtr.Zero, screenDc); }
        _hBmp = bmp.GetHbitmap(Color.FromArgb(0));
        _oldBmp = SelectObject(_memDc, _hBmp);
        _size = bmp.Size;
    }

    /// <summary>Pencereyi verilen ekran konumuna ve saydamlığa (0..255) getirir.</summary>
    public void Present(Point location, int alpha)
    {
        if (_hBmp == IntPtr.Zero || !IsHandleCreated) return;
        var size = _size; var src = Point.Empty;
        var blend = new Blend { SourceConstantAlpha = (byte)MathX.Clamp(alpha, 0, 255), AlphaFormat = 1 };
        UpdateLayeredWindow(Handle, IntPtr.Zero, ref location, ref size, _memDc, ref src, 0, ref blend, 2);
    }

    void FreeBitmap()
    {
        if (_memDc == IntPtr.Zero) return;
        SelectObject(_memDc, _oldBmp);
        DeleteObject(_hBmp);
        DeleteDC(_memDc);
        _memDc = _hBmp = _oldBmp = IntPtr.Zero;
    }

    protected override void Dispose(bool disposing) { FreeBitmap(); base.Dispose(disposing); }

    [StructLayout(LayoutKind.Sequential)] struct Blend { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, int crKey, ref Blend pblend, int dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr ho);
}
