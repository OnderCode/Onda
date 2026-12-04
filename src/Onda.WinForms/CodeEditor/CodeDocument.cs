using System.Text;

namespace Onda;

/// <summary>Metindeki konum: 0 tabanlı satır ve sütun.</summary>
internal readonly struct CodePos : IComparable<CodePos>, IEquatable<CodePos>
{
    public readonly int Line, Col;
    public CodePos(int line, int col) { Line = line; Col = col; }

    public int CompareTo(CodePos o) => Line != o.Line ? Line.CompareTo(o.Line) : Col.CompareTo(o.Col);
    public bool Equals(CodePos o) => Line == o.Line && Col == o.Col;
    public override bool Equals(object? obj) => obj is CodePos p && Equals(p);
    public override int GetHashCode() => Line * 7919 + Col;
    public override string ToString() => Line + ":" + Col;

    public static bool operator ==(CodePos a, CodePos b) => a.Equals(b);
    public static bool operator !=(CodePos a, CodePos b) => !a.Equals(b);
    public static bool operator <(CodePos a, CodePos b) => a.CompareTo(b) < 0;
    public static bool operator >(CodePos a, CodePos b) => a.CompareTo(b) > 0;
    public static bool operator <=(CodePos a, CodePos b) => a.CompareTo(b) <= 0;
    public static bool operator >=(CodePos a, CodePos b) => a.CompareTo(b) >= 0;
}

/// <summary>Belgede yapılmış tek bir değişiklik: <see cref="Start"/> konumunda <see cref="Removed"/> gitti, <see cref="Inserted"/> geldi.</summary>
internal readonly struct CodeEdit
{
    public readonly CodePos Start;
    public readonly string Removed, Inserted;
    public CodeEdit(CodePos start, string removed, string inserted) { Start = start; Removed = removed; Inserted = inserted; }
    /// <summary>Eklenen metnin bittiği konum.</summary>
    public CodePos End => CodeDocument.EndOf(Start, Inserted);
}

/// <summary>
/// Kod düzenleyicinin metin modeli: satır listesi. Satır sonu her zaman '\n' (içeri alınırken \r\n ve \r çevrilir).
/// Bütün değişiklikler <see cref="Replace"/> üzerinden geçer.
/// </summary>
internal sealed class CodeDocument
{
    readonly List<string> _lines = new() { "" };

    /// <summary>Bir değişiklik olunca: başlangıç konumu, eski ve yeni satır sayısı (değişen aralığın).</summary>
    public event Action<CodePos, int, int>? Edited;

    /// <summary>Her değişiklikte artar.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<string> Lines => _lines;
    public int LineCount => _lines.Count;
    public string this[int line] => _lines[line];
    public CodePos End => new(_lines.Count - 1, _lines[_lines.Count - 1].Length);

    /// <summary>\r\n ve \r karakterlerini \n yapar.</summary>
    public static string Normalize(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s!.IndexOf('\r') < 0 ? s : s.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    /// <summary>Tüm metni değiştirir (geri alma geçmişi dışarıda sıfırlanır).</summary>
    public void SetText(string? text)
    {
        var parts = Normalize(text).Split('\n');
        int old = _lines.Count;
        _lines.Clear();
        _lines.AddRange(parts);
        Version++;
        Edited?.Invoke(new CodePos(0, 0), old, _lines.Count);
    }

    public string GetText() => string.Join("\n", _lines);

    /// <summary>[a, b) aralığındaki metin.</summary>
    public string GetText(CodePos a, CodePos b)
    {
        a = Clamp(a); b = Clamp(b);
        if (b < a) (a, b) = (b, a);
        if (a.Line == b.Line) return _lines[a.Line].Substring(a.Col, b.Col - a.Col);
        var sb = new StringBuilder();
        sb.Append(_lines[a.Line], a.Col, _lines[a.Line].Length - a.Col);
        for (int i = a.Line + 1; i < b.Line; i++) sb.Append('\n').Append(_lines[i]);
        sb.Append('\n').Append(_lines[b.Line], 0, b.Col);
        return sb.ToString();
    }

    public CodePos Clamp(CodePos p)
    {
        int l = MathX.Clamp(p.Line, 0, _lines.Count - 1);
        return new CodePos(l, MathX.Clamp(p.Col, 0, _lines[l].Length));
    }

    /// <summary>Metnin başından itibaren karakter sırası ('\n' bir karakter).</summary>
    public int OffsetOf(CodePos p)
    {
        p = Clamp(p);
        int off = 0;
        for (int i = 0; i < p.Line; i++) off += _lines[i].Length + 1;
        return off + p.Col;
    }

    /// <summary>Karakter sırasının konumu (taşarsa sona sabitlenir).</summary>
    public CodePos PosOf(int offset)
    {
        if (offset <= 0) return new CodePos(0, 0);
        for (int i = 0; i < _lines.Count; i++)
        {
            int len = _lines[i].Length;
            if (offset <= len) return new CodePos(i, offset);
            offset -= len + 1;
        }
        return End;
    }

    /// <summary><paramref name="start"/>'a eklenen metnin bittiği konum.</summary>
    public static CodePos EndOf(CodePos start, string inserted)
    {
        int nl = 0, last = -1;
        for (int i = 0; i < inserted.Length; i++)
            if (inserted[i] == '\n') { nl++; last = i; }
        return nl == 0 ? new CodePos(start.Line, start.Col + inserted.Length) : new CodePos(start.Line + nl, inserted.Length - last - 1);
    }

    /// <summary>[a, b) aralığını <paramref name="text"/> ile değiştirir; yapılan değişikliği döner.</summary>
    public CodeEdit Replace(CodePos a, CodePos b, string text)
    {
        a = Clamp(a); b = Clamp(b);
        if (b < a) (a, b) = (b, a);
        text = Normalize(text);
        string removed = GetText(a, b);
        string head = _lines[a.Line].Substring(0, a.Col), tail = _lines[b.Line].Substring(b.Col);
        var parts = text.Split('\n');
        var fresh = new string[parts.Length];
        for (int i = 0; i < parts.Length; i++) fresh[i] = parts[i];
        fresh[0] = head + fresh[0];
        fresh[fresh.Length - 1] += tail;
        int oldCount = b.Line - a.Line + 1;
        if (oldCount == 1 && fresh.Length == 1) _lines[a.Line] = fresh[0];
        else
        {
            _lines.RemoveRange(a.Line, oldCount);
            _lines.InsertRange(a.Line, fresh);
        }
        Version++;
        Edited?.Invoke(a, oldCount, fresh.Length);
        return new CodeEdit(a, removed, text);
    }
}
