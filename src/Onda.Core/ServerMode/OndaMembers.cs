using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Onda;

/// <summary>Kolon adından (nokta ile iç içe: <c>Musteri.Sehir</c>) özellik zinciri, türü ve derlenmiş okuyucusu.</summary>
internal static class OndaMembers<T>
{
    static readonly ConcurrentDictionary<string, Func<T, object?>?> Getters = new ConcurrentDictionary<string, Func<T, object?>?>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Özellik/alan zinciri; bulunamazsa null. Ad büyük/küçük harf duyarsızdır.</summary>
    public static MemberInfo[]? Resolve(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var parts = path.Split('.');
        var list = new List<MemberInfo>(parts.Length);
        var type = typeof(T);
        foreach (var raw in parts)
        {
            string name = raw.Trim();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
            MemberInfo? m = type.GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0 && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                                .OrderBy(p => p.Name == name ? 0 : 1).FirstOrDefault()
                            ?? (MemberInfo?)type.GetField(name, flags);
            if (m == null) return null;
            list.Add(m);
            type = TypeOf(m);
        }
        return list.ToArray();
    }

    public static Type TypeOf(MemberInfo m) => m is PropertyInfo p ? p.PropertyType : ((FieldInfo)m).FieldType;

    /// <summary>Kolonun değer türü; bulunamazsa null.</summary>
    public static Type? MemberType(string path)
    {
        var chain = Resolve(path);
        return chain == null ? null : TypeOf(chain[chain.Length - 1]);
    }

    /// <summary>x => x.A.B erişim ifadesi (ara düğümler için null denetimi yapmaz: EF Core gibi sağlayıcılar kendisi çözer).</summary>
    public static Expression Access(Expression x, MemberInfo[] chain)
    {
        Expression e = x;
        foreach (var m in chain) e = Expression.MakeMemberAccess(e, m);
        return e;
    }

    /// <summary>Derlenmiş değer okuyucu; ara düğüm null ise null döner. Bulunamazsa null.</summary>
    public static Func<T, object?>? Getter(string path) => Getters.GetOrAdd(path, Build);

    static Func<T, object?>? Build(string path)
    {
        var chain = Resolve(path);
        if (chain == null) return null;
        var x = Expression.Parameter(typeof(T), "x");
        // ara düğümler null olabilir: (x.A == null ? null : (object)x.A.B)
        Expression body = Expression.Convert(Access(x, chain), typeof(object));
        for (int i = chain.Length - 1; i >= 1; i--)
        {
            var parent = Access(x, chain.Take(i).ToArray());
            if (parent.Type.IsValueType && Nullable.GetUnderlyingType(parent.Type) == null) continue;
            body = Expression.Condition(Expression.Equal(parent, Expression.Constant(null, parent.Type)), Expression.Constant(null, typeof(object)), body);
        }
        if (!typeof(T).IsValueType)
            body = Expression.Condition(Expression.Equal(x, Expression.Constant(null, typeof(T))), Expression.Constant(null, typeof(object)), body);
        return Expression.Lambda<Func<T, object?>>(body, x).Compile();
    }

    /// <summary>Metin türündeki bütün herkese açık özellikler (aramanın varsayılan kolonları).</summary>
    public static string[] StringProperties() =>
        typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string) && p.GetIndexParameters().Length == 0 && p.CanRead)
            .Select(p => p.Name).ToArray();
}
