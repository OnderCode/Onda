using System.Reflection;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Bir alanı tanıma, bulma ve ekrana getirme: <see cref="OndaTrail"/> ve <see cref="OndaFind"/> ortak kullanır.</summary>
internal static class FieldAccess
{
    [DllImport("user32.dll")] static extern IntPtr GetFocus();

    /// <summary>Klavye odağındaki kontrol (bu iş parçacığında); yoksa null.</summary>
    public static Control? Focused() => GetFocus() is var h && h != IntPtr.Zero ? Control.FromChildHandle(h) : null;

    /// <summary>Alanın kullanıcıya görünen adı; yoksa boş.</summary>
    public static string LabelOf(Control c)
    {
        string s = c is OndaInputBase i ? i.Label : c is OndaCheckableControl ch ? ch.Text : "";
        if (string.IsNullOrWhiteSpace(s)) s = c.AccessibleName ?? "";
        return s.Trim().TrimEnd(':', '*', ' ');
    }

    /// <summary>Kontrolün içinde bulunduğu sekmeleri ve bölümleri açar.</summary>
    public static void ShowParents(Control c)
    {
        for (Control? p = c; p?.Parent != null; p = p.Parent)
        {
            if (p is OndaTabPage tab && p.Parent is OndaTabs tabs) tabs.SelectedTab = tab;
            else if (p.Parent is OndaAccordion acc)
                foreach (var s in acc.Sections) if (s.Body == p && !p.Visible) acc.ExpandNow(s);
        }
    }

    /// <summary>Kaydırılan panellerin içindeki kontrolü görünür alana getirir.</summary>
    public static void ScrollIntoView(Control c)
    {
        for (Control? s = c.Parent; s != null; s = s.Parent)
        {
            if (s is ScrollableControl { AutoScroll: true } sc) sc.ScrollControlIntoView(c);
            else if (s is OndaAccordion acc) acc.ScrollIntoView(acc.RectangleToClient(c.RectangleToScreen(c.ClientRectangle)));
        }
    }

    // ---------------- Kendi görünürlüğü ----------------

    // Control.Visible üstteki sayfa kapalıysa da false döner. "Program bu alanı bilerek gizledi mi" sorusunun yanıtı yalnız
    // Windows Forms'un içindeki STATE_VISIBLE bayrağındadır; net48'de int, sonrasında enum alan aynı adlı üye.
    const int StateVisible = 2;
    static readonly MethodInfo? GetState = FindGetState();
    static readonly object? VisibleFlag = GetState?.GetParameters()[0].ParameterType is { IsEnum: true } t ? Enum.ToObject(t, StateVisible) : StateVisible;

    static MethodInfo? FindGetState()
    {
        foreach (var m in typeof(Control).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            if (m.Name == "GetState" && m.ReturnType == typeof(bool) && m.GetParameters() is { Length: 1 } p
                && (p[0].ParameterType == typeof(int) || p[0].ParameterType.IsEnum)) return m;
        return null;
    }

    /// <summary>
    /// Kontrolün kendisi gizlenmemiş mi (üstündeki sayfa kapalı olabilir). Anlaşılamıyorsa görünen duruma bakılır:
    /// gizlenmiş bir alanı göstermektense kapalı sayfadakini bulamamak yeğdir.
    /// </summary>
    public static bool ShownItself(Control c) => c.Visible || (GetState != null && (bool)GetState.Invoke(c, new[] { VisibleFlag })!);
}
