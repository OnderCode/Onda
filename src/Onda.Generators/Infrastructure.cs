using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace System.Runtime.CompilerServices
{
    // netstandard2.0'da record/init için gerekli işaret tipi
    internal static class IsExternalInit { }
}

namespace Onda.Generators
{
    /// <summary>
    /// Değer eşitliği olan dizi: artımlı üreticide modeller önbelleğe alınabilsin diye
    /// (T[] referans eşitliğiyle karşılaştırılır, her derlemede "değişti" sayılırdı).
    /// </summary>
    internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T> where T : IEquatable<T>
    {
        readonly T[]? _items;

        public EquatableArray(T[] items) => _items = items;
        public EquatableArray(IEnumerable<T> items) => _items = items.ToArray();

        public static readonly EquatableArray<T> Empty = new(Array.Empty<T>());

        public int Count => _items?.Length ?? 0;
        public T this[int index] => _items![index];

        public bool Equals(EquatableArray<T> other)
        {
            var a = _items ?? Array.Empty<T>();
            var b = other._items ?? Array.Empty<T>();
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
            return true;
        }

        public override bool Equals(object? obj) => obj is EquatableArray<T> o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                foreach (var it in _items ?? Array.Empty<T>()) h = h * 31 + (it?.GetHashCode() ?? 0);
                return h;
            }
        }

        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_items ?? Array.Empty<T>())).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Konumun eşitlenebilir kopyası (modelde SyntaxTree tutulmasın).</summary>
    internal sealed record LocationInfo(string Path, TextSpan Span, LinePositionSpan Lines)
    {
        public Location ToLocation() => Location.Create(Path, Span, Lines);

        public static LocationInfo? From(Location? location)
        {
            if (location is null || location.SourceTree is null) return null;
            return new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
        }
    }

    /// <summary>Raporlanacak tanı (kimlik + konum + mesaj argümanları).</summary>
    internal sealed record DiagnosticInfo(string Id, LocationInfo? Location, EquatableArray<string> Args)
    {
        public static DiagnosticInfo Create(DiagnosticDescriptor d, Location? location, params string[] args) =>
            new(d.Id, LocationInfo.From(location), new EquatableArray<string>(args));
    }
}
