using System.Runtime.InteropServices;

namespace Onda;

/// <summary>
/// Panoyu en az dokunuşla okur: yalnız düz yazı, yalnız makul boyda. Parola yöneticilerinin "izleyenler okumasın" işaretine uyar.
/// </summary>
internal static class LinkClipboard
{
    const uint UnicodeText = 13;

    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr mem);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr mem);
    [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr mem);

    static readonly uint Private = RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");

    /// <summary>Pano her değiştiğinde artan sayı; içeriği okumadan değiştiğini anlamaya yarar.</summary>
    public static uint Sequence() => GetClipboardSequenceNumber();

    /// <summary>Panodaki yazı; yazı yoksa boş. Panoyu o anda başka program tutuyorsa null (biraz sonra yeniden denenir).</summary>
    public static string? Read()
    {
        if (!IsClipboardFormatAvailable(UnicodeText) || IsClipboardFormatAvailable(Private)) return "";
        if (!OpenClipboard(IntPtr.Zero)) return null;
        try
        {
            var mem = GetClipboardData(UnicodeText);
            if (mem == IntPtr.Zero) return "";
            int chars = (int)Math.Min(GlobalSize(mem).ToUInt64() / 2, LinkText.MaxScan);
            var p = GlobalLock(mem);
            if (p == IntPtr.Zero) return "";
            try
            {
                string s = Marshal.PtrToStringUni(p, chars);
                int end = s.IndexOf('\0');
                return end < 0 ? s : s.Substring(0, end);
            }
            finally { GlobalUnlock(mem); }
        }
        finally { CloseClipboard(); }
    }

    /// <summary>Yazıyı panoya koyar; pano kullanılamıyorsa false.</summary>
    public static bool Write(string text)
    {
        try { Clipboard.SetText(text); return true; }
        catch (ExternalException) { return false; }
    }
}
