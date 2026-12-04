using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Onda;

/// <summary>Metin filtresi ve aramanın ifade ağacına nasıl çevrileceği.</summary>
public enum OndaTextMode
{
    /// <summary>Kaynak bellekteyse (<see cref="EnumerableQuery"/>) <see cref="Folded"/>, değilse <see cref="Database"/>.</summary>
    Auto,
    /// <summary><c>Contains</c>/<c>StartsWith</c>/<c>==</c>: EF Core gibi sağlayıcılar SQL'e çevirir (LIKE); harf duyarlılığı veritabanı harmanlamasına bağlıdır.</summary>
    Database,
    /// <summary>Türkçe harf duyarsız (<see cref="OndaText.Fold"/>); yalnız bellekteki kaynaklar için (SQL'e çevrilemez).</summary>
    Folded,
}

/// <summary>
/// <see cref="IQueryable{T}"/> üzerinde sunucu modu sağlayıcısı: grid sorgusunu <c>Where</c>/<c>OrderBy</c>/<c>Skip</c>/<c>Take</c>
/// ifade ağacına çevirir; EF Core, LINQ to DB gibi sağlayıcılar bunu doğrudan SQL'e dönüştürür. Filtre satırı sözdizimi
/// (<c>&gt;1000</c>, <c>100..500</c>, <c>&lt;&gt;0</c>, <c>ist*</c>, <c>=Ankara</c>, <c>03.2026</c>, <c>&gt;=01.01.2026</c>) türüne göre
/// sayı karşılaştırması, aralık, metin (Contains/StartsWith) ve tarih aralığı olur. Değerler sabit değil parametre olarak
/// gömülür (SQL sorgu planı yeniden kullanılır). EF Core bağımlılığı yoktur.
/// </summary>
/// <typeparam name="T">Satır (varlık) türü.</typeparam>
/// <example>
/// <code>
/// // EF Core: zaman uyumsuz çağrılar için yöntemleri ezin
/// sealed class SiparisKaynagi(AppDb db) : OndaQueryableDataProvider&lt;Siparis&gt;(db.Siparisler.AsNoTracking())
/// {
///     protected override Task&lt;int&gt; CountAsync(IQueryable&lt;Siparis&gt; q, CancellationToken ct) =&gt; q.CountAsync(ct);
///     protected override Task&lt;List&lt;Siparis&gt;&gt; ToListAsync(IQueryable&lt;Siparis&gt; q, CancellationToken ct) =&gt; q.ToListAsync(ct);
/// }
/// grid.SetDataProvider(new SiparisKaynagi(db));
/// </code>
/// </example>
public class OndaQueryableDataProvider<T> : IOndaDataProvider<T>
{
    static readonly MethodInfo StringContains = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
    static readonly MethodInfo StringStartsWith = typeof(string).GetMethod(nameof(string.StartsWith), new[] { typeof(string) })!;
    static readonly MethodInfo Fold = typeof(OndaText).GetMethod(nameof(OndaText.Fold), new[] { typeof(string) })!;
    static readonly MethodInfo ObjectToString = typeof(object).GetMethod(nameof(ToString), Type.EmptyTypes)!;
    static readonly MethodInfo TermMatches = typeof(OndaFilterTerm).GetMethod(nameof(OndaFilterTerm.Matches))!;
    static readonly MethodInfo DisplayTextMethod = typeof(OndaFilterTerm).GetMethod(nameof(OndaFilterTerm.DisplayText), BindingFlags.NonPublic | BindingFlags.Static)!;

    readonly object _gate = new object();
    string? _countKey;
    int _count;
    Dictionary<string, double>? _totals;
    int _countQueries;

    /// <param name="source">Sorgulanacak kaynak (ör. <c>db.Siparisler.AsNoTracking()</c> ya da <c>liste.AsQueryable()</c>).</param>
    public OndaQueryableDataProvider(IQueryable<T> source) => Source = source ?? throw new ArgumentNullException(nameof(source));

    /// <summary>Sorgulanan kaynak.</summary>
    public IQueryable<T> Source { get; }

    /// <summary>Filtre ifadelerindeki sayı ve tarihlerin kültürü (varsayılan: oluşturulduğu andaki kültür).</summary>
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    /// <summary>
    /// Sayfalamanın kararlı olması için son sıralama ölçütü olarak eklenen anahtar kolon. null ise <c>Id</c> ya da
    /// <c>&lt;Tür&gt;Id</c> özelliği aranır; bulunamazsa eklenmez. Boş metin: hiç eklenmez.
    /// </summary>
    public string? KeyColumn { get; set; }

    /// <summary>Metin filtresi ve aramanın çevrilme biçimi.</summary>
    public OndaTextMode TextMode { get; set; } = OndaTextMode.Auto;

    /// <summary>Aynı filtre/arama için toplam satır sayısı ve toplamlar bir kez sorgulanır (varsayılan açık). Veri değişince <see cref="Invalidate"/>.</summary>
    public bool CacheTotalCount { get; set; } = true;

    /// <summary>Saklanan toplam satır sayısını ve toplamları atar (kayıt eklenip silindikten sonra).</summary>
    public void Invalidate() { lock (_gate) { _countKey = null; _totals = null; } }

    /// <summary>Count sorgusunun kaç kez çalıştığı (önbellek denetimi için).</summary>
    internal int CountQueryCount => _countQueries;

    /// <summary>Etkin metin çevirme biçimi (Auto çözülmüş).</summary>
    public bool UsesFoldedText => TextMode == OndaTextMode.Folded || (TextMode == OndaTextMode.Auto && Source.Provider is EnumerableQuery);

    // ---------------- Sorgu → ifade ağacı ----------------

    /// <summary>Filtre ve aramanın <c>Where</c> koşulu; ikisi de boşsa null.</summary>
    public Expression<Func<T, bool>>? BuildPredicate(OndaDataQuery query)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        var x = Expression.Parameter(typeof(T), "x");
        bool folded = UsesFoldedText;
        Expression? body = null;
        foreach (var kv in query.Filters.OrderBy(k => k.Key, StringComparer.Ordinal))
            body = And(body, FilterExpression(x, kv.Key, kv.Value, folded));
        body = And(body, SearchExpression(x, query, folded));
        return body == null ? null : Expression.Lambda<Func<T, bool>>(body, x);
    }

    /// <summary>Kaynağa filtre ve aramayı uygular (sıralama ve sayfa yok).</summary>
    public IQueryable<T> ApplyFilters(IQueryable<T> source, OndaDataQuery query)
    {
        var p = BuildPredicate(query);
        return p == null ? source : source.Where(p);
    }

    /// <summary>Sıralamayı uygular; sona kararlı sayfalama için <see cref="KeyColumn"/> eklenir.</summary>
    public IQueryable<T> ApplySort(IQueryable<T> source, OndaDataQuery query)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        var sorts = query.Sorts.ToList();
        string? key = ResolveKeyColumn();
        if (key != null && !sorts.Any(s => string.Equals(s.Column, key, StringComparison.OrdinalIgnoreCase))) sorts.Add(new OndaSortField(key));
        bool first = true;
        foreach (var s in sorts)
        {
            var chain = OndaMembers<T>.Resolve(s.Column) ?? throw UnknownColumn(s.Column);
            var x = Expression.Parameter(typeof(T), "x");
            var member = OndaMembers<T>.Access(x, chain);
            var lambda = Expression.Lambda(member, x);
            string name = first ? (s.Descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy))
                                : (s.Descending ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy));
            var method = typeof(Queryable).GetMethods().First(m => m.Name == name && m.GetParameters().Length == 2).MakeGenericMethod(typeof(T), member.Type);
            source = (IQueryable<T>)method.Invoke(null, new object[] { source, lambda })!;
            first = false;
        }
        return source;
    }

    /// <summary>Filtre + arama + sıralama + Skip/Take: sağlayıcıya gidecek tam sorgu.</summary>
    public IQueryable<T> Apply(OndaDataQuery query) => ApplySort(ApplyFilters(Source, query), query).Skip(query.Skip).Take(query.Take);

    /// <summary>Kolon toplamı için seçici: <c>x =&gt; (double?)x.Kolon</c>.</summary>
    public Expression<Func<T, double?>> SumSelector(string column)
    {
        var chain = OndaMembers<T>.Resolve(column) ?? throw UnknownColumn(column);
        var x = Expression.Parameter(typeof(T), "x");
        return Expression.Lambda<Func<T, double?>>(Expression.Convert(OndaMembers<T>.Access(x, chain), typeof(double?)), x);
    }

    string? ResolveKeyColumn()
    {
        if (KeyColumn != null) return KeyColumn.Trim().Length == 0 ? null : KeyColumn.Trim();
        foreach (var name in new[] { "Id", typeof(T).Name + "Id" })
            if (OndaMembers<T>.Resolve(name) is { } chain && IsSortable(OndaMembers<T>.TypeOf(chain[chain.Length - 1]))) return chain[chain.Length - 1].Name;
        return null;
    }

    static bool IsSortable(Type t) => typeof(IComparable).IsAssignableFrom(Nullable.GetUnderlyingType(t) ?? t);

    static ArgumentException UnknownColumn(string column) => new ArgumentException($"'{typeof(T).Name}' türünde '{column}' adlı özellik yok.", nameof(column));

    static Expression? And(Expression? a, Expression? b) => a == null ? b : b == null ? a : Expression.AndAlso(a, b);
    static Expression? Or(Expression? a, Expression? b) => a == null ? b : b == null ? a : Expression.OrElse(a, b);

    /// <summary>Tek kolon filtresinin koşulu; ifade boşsa null.</summary>
    internal Expression? FilterExpression(ParameterExpression x, string column, string expression, bool folded)
    {
        var chain = OndaMembers<T>.Resolve(column) ?? throw UnknownColumn(column);
        var member = OndaMembers<T>.Access(x, chain);
        var term = OndaFilterTerm.Parse(expression, OndaFilterTerm.ValueTypeOf(member.Type), Culture);
        switch (term.Kind)
        {
            case OndaFilterKind.None: return null;
            case OndaFilterKind.Compare: return NumberCompare(member, term.Op, term.Number);
            case OndaFilterKind.Range:
                return And(term.Low is double lo ? NumberCompare(member, OndaCompare.GreaterOrEqual, lo) : null,
                           term.High is double hi ? NumberCompare(member, OndaCompare.LessOrEqual, hi) : null) ?? NotNull(member);
            case OndaFilterKind.DateRange: return DateExpression(member, term);
            case OndaFilterKind.Boolean: return Expression.Equal(member, Param(term.Boolean, member.Type));
            default: return TextExpression(member, term, folded);
        }
    }

    // ---- sayı ----

    static readonly Dictionary<Type, (double min, double max)> IntegerRanges = new Dictionary<Type, (double, double)>
    {
        [typeof(byte)] = (byte.MinValue, byte.MaxValue), [typeof(sbyte)] = (sbyte.MinValue, sbyte.MaxValue),
        [typeof(short)] = (short.MinValue, short.MaxValue), [typeof(ushort)] = (ushort.MinValue, ushort.MaxValue),
        [typeof(int)] = (int.MinValue, int.MaxValue), [typeof(uint)] = (uint.MinValue, uint.MaxValue),
        [typeof(long)] = (long.MinValue, long.MaxValue), [typeof(ulong)] = (ulong.MinValue, ulong.MaxValue),
    };

    static Expression NumberCompare(Expression member, OndaCompare op, double v)
    {
        var u = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
        if (OndaFilterTerm.ValueTypeOf(u) != OndaFilterValueType.Number) return Expression.Constant(false);
        if (IntegerRanges.TryGetValue(u, out var range))
        {
            // tam sayı kolonunda kesirli değer: >12,5 → >=13, <12,5 → <=12, =12,5 hiçbir şey
            if (Math.Abs(v - Math.Round(v)) > 1e-9)
            {
                switch (op)
                {
                    case OndaCompare.Greater: case OndaCompare.GreaterOrEqual: op = OndaCompare.GreaterOrEqual; v = Math.Ceiling(v); break;
                    case OndaCompare.Less: case OndaCompare.LessOrEqual: op = OndaCompare.LessOrEqual; v = Math.Floor(v); break;
                    case OndaCompare.Equal: return Expression.Constant(false);
                    default: return NotNull(member);
                }
            }
            else v = Math.Round(v);
            if (v < range.min || v > range.max) // türün aralığı dışında: sonuç sabittir
            {
                bool above = v > range.max;
                switch (op)
                {
                    case OndaCompare.Greater: case OndaCompare.GreaterOrEqual: return above ? Expression.Constant(false) : NotNull(member);
                    case OndaCompare.Less: case OndaCompare.LessOrEqual: return above ? NotNull(member) : Expression.Constant(false);
                    case OndaCompare.Equal: return Expression.Constant(false);
                    default: return NotNull(member);
                }
            }
        }
        else if (u == typeof(decimal) && Math.Abs(v) >= 7.9e28) return Expression.Constant(false);

        object value = u == typeof(decimal) ? (object)(decimal)v : Convert.ChangeType(v, u, CultureInfo.InvariantCulture);
        bool floating = u == typeof(double) || u == typeof(float);
        if (floating && (op == OndaCompare.Equal || op == OndaCompare.NotEqual))
        {
            // OndaNumberFilter ile aynı tolerans
            var lo = Param(Convert.ChangeType(v - 0.0001, u, CultureInfo.InvariantCulture), member.Type);
            var hi = Param(Convert.ChangeType(v + 0.0001, u, CultureInfo.InvariantCulture), member.Type);
            Expression inside = Expression.AndAlso(Expression.GreaterThan(member, lo), Expression.LessThan(member, hi));
            return op == OndaCompare.Equal ? inside : And(NotNull(member), Expression.Not(inside))!;
        }
        var c = Param(value, member.Type);
        switch (op)
        {
            case OndaCompare.Greater: return Expression.GreaterThan(member, c);
            case OndaCompare.GreaterOrEqual: return Expression.GreaterThanOrEqual(member, c);
            case OndaCompare.Less: return Expression.LessThan(member, c);
            case OndaCompare.LessOrEqual: return Expression.LessThanOrEqual(member, c);
            case OndaCompare.NotEqual: return And(NotNull(member), Expression.NotEqual(member, c))!; // boş değer hiçbir sayısal filtreye uymaz
            default: return Expression.Equal(member, c);
        }
    }

    // ---- tarih ----

    static Expression DateExpression(Expression member, OndaFilterTerm term)
    {
        var u = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
        if (u != typeof(DateTime) && u != typeof(DateTimeOffset)) return Expression.Constant(false);
        object Box(DateTime d) => u == typeof(DateTimeOffset) ? (object)new DateTimeOffset(d) : d;
        Expression? inside = null;
        if (term.From is DateTime f) inside = And(inside, Expression.GreaterThanOrEqual(member, Param(Box(f), member.Type)));
        if (term.To is DateTime t) inside = And(inside, Expression.LessThan(member, Param(Box(t), member.Type)));
        inside ??= NotNull(member);
        return term.Negate ? And(NotNull(member), Expression.Not(inside))! : inside;
    }

    // ---- metin ----

    Expression TextExpression(Expression member, OndaFilterTerm term, bool folded)
    {
        if (folded) // bellekte: liste sağlayıcısıyla birebir aynı kural (Türkçe harf duyarsız)
            return Expression.Call(Expression.Constant(term), TermMatches, Expression.Convert(member, typeof(object)), Expression.Constant(Culture));

        var u = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
        if (u == typeof(DateTime) || u == typeof(DateTimeOffset)) return Expression.Constant(false);
        Expression text;
        Expression guard;
        if (member.Type == typeof(string)) { text = member; guard = Expression.NotEqual(member, Expression.Constant(null, typeof(string))); }
        else if (member.Type != u) { text = Expression.Call(Expression.Property(member, "Value"), u.GetMethod(nameof(ToString), Type.EmptyTypes) ?? ObjectToString); guard = NotNull(member); }
        else
        {
            text = Expression.Call(member, u.GetMethod(nameof(ToString), Type.EmptyTypes) ?? ObjectToString);
            guard = u.IsValueType ? (Expression)Expression.Constant(true) : Expression.NotEqual(member, Expression.Constant(null, member.Type));
        }
        var p = Param(term.Text, typeof(string));
        Expression test = term.TextMatch switch
        {
            OndaTextMatch.StartsWith => Expression.Call(text, StringStartsWith, p),
            OndaTextMatch.Equals => Expression.Equal(text, p),
            _ => Expression.Call(text, StringContains, p),
        };
        return guard is ConstantExpression { Value: true } ? test : Expression.AndAlso(guard, test);
    }

    Expression? SearchExpression(ParameterExpression x, OndaDataQuery query, bool folded)
    {
        var words = query.SearchWords;
        if (words.Length == 0) return null;
        var cols = query.SearchColumns.Count > 0 ? query.SearchColumns.ToArray() : OndaMembers<T>.StringProperties();
        var members = new List<Expression>();
        foreach (var col in cols)
        {
            var chain = OndaMembers<T>.Resolve(col);
            if (chain == null) continue; // grid'in hesaplanan kolonları kaynakta olmayabilir
            var m = OndaMembers<T>.Access(x, chain);
            if (m.Type == typeof(string)) members.Add(m);
            else if (folded) members.Add(Expression.Call(DisplayTextMethod, Expression.Convert(m, typeof(object)), Expression.Constant(Culture)));
        }
        if (members.Count == 0) return Expression.Constant(false);
        Expression? all = null;
        foreach (var w in words)
        {
            Expression? any = null;
            foreach (var m in members)
            {
                Expression test = folded
                    ? Expression.Call(Expression.Call(Fold, m), StringContains, Param(OndaText.Fold(w), typeof(string)))
                    : Expression.AndAlso(Expression.NotEqual(m, Expression.Constant(null, typeof(string))), Expression.Call(m, StringContains, Param(w, typeof(string))));
                any = Or(any, test);
            }
            all = And(all, any);
        }
        return all;
    }

    static Expression NotNull(Expression member) =>
        !member.Type.IsValueType || Nullable.GetUnderlyingType(member.Type) != null
            ? Expression.NotEqual(member, Expression.Constant(null, member.Type))
            : (Expression)Expression.Constant(true);

    /// <summary>Değeri sabit yerine kapalı alan erişimi olarak gömer: EF Core bunu SQL parametresine çevirir.</summary>
    static Expression Param(object? value, Type type)
    {
        var holderType = typeof(OndaQueryValue<>).MakeGenericType(type);
        var holder = Activator.CreateInstance(holderType, value is null ? null : ConvertTo(value, type));
        return Expression.Field(Expression.Constant(holder), nameof(OndaQueryValue<int>.Value));
    }

    static object? ConvertTo(object value, Type type)
    {
        var u = Nullable.GetUnderlyingType(type) ?? type;
        return u.IsInstanceOfType(value) ? value : Convert.ChangeType(value, u, CultureInfo.InvariantCulture);
    }

    // ---------------- Çalıştırma ----------------

    /// <summary>Sorguyu <see cref="IQueryable{T}"/> kaynağına uygular (süzme, sıralama, sayfalama) ve sayfayı döndürür.</summary>
    /// <inheritdoc />
    public virtual async Task<OndaDataPage<T>> FetchAsync(OndaDataQuery query, CancellationToken cancellationToken)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        cancellationToken.ThrowIfCancellationRequested();
        var filtered = ApplyFilters(Source, query);

        string countKey = query.WithSort(null).ShapeKey;
        int total;
        Dictionary<string, double>? totals;
        bool cached;
        lock (_gate)
        {
            cached = CacheTotalCount && string.Equals(_countKey, countKey, StringComparison.Ordinal);
            total = _count;
            totals = _totals;
        }
        if (!cached)
        {
            total = await CountAsync(filtered, cancellationToken);
            Interlocked.Increment(ref _countQueries);
            totals = null;
            if (query.TotalColumns.Count > 0)
            {
                totals = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (var col in query.TotalColumns)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    totals[col] = await SumAsync(filtered, col, cancellationToken) ?? 0;
                }
            }
            lock (_gate) { _countKey = countKey; _count = total; _totals = totals; }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var items = query.Take == 0 || query.Skip >= total
            ? new List<T>()
            : await ToListAsync(ApplySort(filtered, query).Skip(query.Skip).Take(query.Take), cancellationToken);
        return new OndaDataPage<T>(items, total, totals);
    }

    /// <summary>Filtrelenmiş sorgunun satır sayısı. EF Core için <c>q.CountAsync(ct)</c> ile ezin.</summary>
    protected virtual Task<int> CountAsync(IQueryable<T> query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(query.Count());
    }

    /// <summary>Sayfanın satırları. EF Core için <c>q.ToListAsync(ct)</c> ile ezin.</summary>
    protected virtual Task<List<T>> ToListAsync(IQueryable<T> query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(query.ToList());
    }

    /// <summary>Kolon toplamı. EF Core için <c>q.SumAsync(SumSelector(column), ct)</c> ile ezin.</summary>
    protected virtual Task<double?> SumAsync(IQueryable<T> query, string column, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(query.Sum(SumSelector(column)));
    }
}

/// <summary>İfade ağacındaki parametre değerinin taşıyıcısı (EF Core alan erişimini SQL parametresi yapar).</summary>
/// <typeparam name="TValue">Değer türü.</typeparam>
public sealed class OndaQueryValue<TValue>
{
    /// <param name="value">Değer.</param>
    public OndaQueryValue(TValue value) => Value = value;

    /// <summary>Değer.</summary>
    public readonly TValue Value;
}
