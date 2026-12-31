using System;
using System.Collections.Generic;
using System.Linq;

namespace Onda;

/// <summary>Pencerede aramanın arayüzsüz kısmı: neyin eşleştiği ve sonuçların okunma sırası.</summary>
internal static class FindOrder
{
    /// <summary>Sözcüklerin hepsi alanın adında ya da değerinde geçiyor mu ("vade 45": adı Vade, değeri 45).</summary>
    public static bool Matches(IReadOnlyList<string> foldedWords, params string?[] texts)
    {
        if (foldedWords.Count == 0) return false;
        foreach (var w in foldedWords)
        {
            bool found = false;
            foreach (var t in texts) if (OndaText.Contains(t, w)) { found = true; break; }
            if (!found) return false;
        }
        return true;
    }

    /// <summary>
    /// Yan yana duranları satır sayarak okuma sırasına dizer. Birkaç piksel aşağıda başlayan komşu aynı satırdadır:
    /// üst kenarı satırın ilk öğesinin ortasından yukarıda kalıyorsa.
    /// </summary>
    public static List<T> Reading<T>(IEnumerable<T> items, Func<T, (int X, int Y, int Width, int Height)> bounds, bool rightToLeft = false)
    {
        var left = items.Select(i => (Item: i, B: bounds(i))).OrderBy(i => i.B.Y).ToList();
        var result = new List<T>(left.Count);
        for (int i = 0; i < left.Count;)
        {
            int limit = left[i].B.Y + Math.Max(1, left[i].B.Height / 2), n = i + 1;
            while (n < left.Count && left[n].B.Y < limit) n++;
            var row = left.GetRange(i, n - i);
            result.AddRange((rightToLeft ? row.OrderByDescending(r => r.B.X + r.B.Width) : row.OrderBy(r => r.B.X)).Select(r => r.Item));
            i = n;
        }
        return result;
    }
}
