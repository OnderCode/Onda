using System.Globalization;
using System.Linq.Expressions;
using Xunit;

namespace Onda.Tests;

public sealed class Sip
{
    public int Id { get; set; }
    public string Musteri { get; set; } = "";
    public string? Sehir { get; set; }
    public decimal Tutar { get; set; }
    public int Adet { get; set; }
    public double Puan { get; set; }
    public DateTime Tarih { get; set; }
    public DateTime? Teslim { get; set; }
    public bool Odendi { get; set; }
    public int? Indirim { get; set; }
}

/// <summary>Sağlayıcıyı kapıda bekletir: testler "sayfa henüz gelmedi" anını görebilsin. İptali dinler.</summary>
sealed class GateProvider<T>(IOndaDataProvider<T> inner) : IOndaDataProvider<T>
{
    readonly object _lock = new();
    TaskCompletionSource<bool> _gate = NewGate();
    public readonly List<OndaDataQuery> Queries = new();
    public int Cancelled;
    public bool Open { get; set; }
    public int FailCount { get; set; }

    static TaskCompletionSource<bool> NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() { lock (_lock) { var g = _gate; _gate = NewGate(); g.TrySetResult(true); } }

    public async Task<OndaDataPage<T>> FetchAsync(OndaDataQuery query, CancellationToken ct)
    {
        Task gate;
        lock (_lock) { Queries.Add(query); gate = _gate.Task; }
        if (!Open)
        {
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (ct.Register(() => tcs.TrySetCanceled()))
            {
                var done = await Task.WhenAny(gate, tcs.Task);
                if (done == tcs.Task) { Interlocked.Increment(ref Cancelled); ct.ThrowIfCancellationRequested(); }
            }
        }
        lock (_lock)
            if (FailCount > 0) { FailCount--; throw new InvalidOperationException("Bağlantı kesildi"); }
        return await inner.FetchAsync(query, ct);
    }
}

/// <summary>
/// Tek iş parçacıklı eşitleme bağlamı. Uygulamada önbellek olayları arayüz iş parçacığına sıralanır; testte grid'in pencere
/// tutamacı olmadığı için xUnit'in çok iş parçacıklı bağlamında testin adımlarıyla aynı anda çalışabiliyordu (CI'da kararsızlık).
/// Testin devamları ve önbellek olayları burada, uygulamadaki gibi sırayla çalışır.
/// </summary>
sealed class UiPump : SynchronizationContext
{
    readonly System.Collections.Concurrent.BlockingCollection<KeyValuePair<SendOrPostCallback, object?>> _queue = new();

    public override void Post(SendOrPostCallback d, object? state)
    {
        // test bittikten sonra gelen geç bildirimler (kapatılmış grid) bırakılır
        try { if (!_queue.IsAddingCompleted) _queue.Add(new KeyValuePair<SendOrPostCallback, object?>(d, state)); }
        catch (InvalidOperationException) { }
    }

    public override void Send(SendOrPostCallback d, object? state) => throw new NotSupportedException();

    public static void Run(Func<Task> body)
    {
        var previous = Current;
        var pump = new UiPump();
        SetSynchronizationContext(pump);
        try
        {
            var task = body();
            task.ContinueWith(_ => pump._queue.CompleteAdding(), TaskScheduler.Default);
            foreach (var item in pump._queue.GetConsumingEnumerable()) item.Key(item.Value);
            task.GetAwaiter().GetResult();
        }
        finally { SetSynchronizationContext(previous); }
    }

    /// <summary>
    /// Koşul gerçekleşene kadar bekler. Yalnız saate bakmaz: yoğun CI makinesinde süreç saniyelerce durabilir, o sırada
    /// beklenen iş de ilerlemez. Hem süre dolmuş hem de bu bağlam yeterince dönmüşse koşul gerçekten gerçekleşmiyor demektir.
    /// Sonucu sabit süre (<c>Task.Delay(400)</c>) bekleyerek denetlemeyin, bunu kullanın.
    /// </summary>
    public static async Task Until(Func<bool> cond, int timeoutMs = 5000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int turn = 0; !cond(); turn++)
        {
            if (sw.ElapsedMilliseconds > timeoutMs && turn >= MinTurns)
                throw new TimeoutException($"Koşul gerçekleşmedi ({sw.ElapsedMilliseconds} ms, {turn} tur).");
            await Task.Delay(5);
        }
    }

    /// <summary><see cref="Until"/>'in pencere iletisi döndüren (eşzamanlı) karşılığı; koşul gerçekleştiyse true.</summary>
    public static bool PumpUntil(Func<bool> cond, int timeoutMs = 5000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int turn = 0; !cond(); turn++)
        {
            if (sw.ElapsedMilliseconds > timeoutMs && turn >= MinTurns) return false;
            Application.DoEvents();
            Thread.Sleep(5);
        }
        return true;
    }

    const int MinTurns = 200;
}

/// <summary>Sunucu modu: sorgu nesnesi, filtre çözümleme, ifade ağacı, sağlayıcılar, sayfa önbelleği ve grid bağlantısı.</summary>
public class ServerModeTests
{
    public ServerModeTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static readonly CultureInfo Tr = new("tr-TR");

    static List<Sip> Data(int n = 200)
    {
        var cities = new[] { "İstanbul", "Ankara", "İzmir", "Şanlıurfa", null };
        var names = new[] { "Işık Kırtasiye", "Ege Yapı", "Anadolu Gıda", "Çınar Mobilya" };
        return Enumerable.Range(1, n).Select(i => new Sip
        {
            Id = i,
            Musteri = names[i % names.Length],
            Sehir = cities[i % cities.Length],
            Tutar = i * 12.5m,
            Adet = i % 10,
            Puan = i / 10.0,
            Tarih = new DateTime(2026, 1, 1).AddDays(i - 1),
            Teslim = i % 3 == 0 ? null : new DateTime(2026, 2, 1).AddDays(i % 20),
            Odendi = i % 2 == 0,
            Indirim = i % 4 == 0 ? null : i % 7,
        }).ToList();
    }

    static Task Until(Func<bool> cond) => UiPump.Until(cond);

    // ---------------- OndaDataQuery ----------------

    [Fact]
    public void Query_HasValueEquality_FilterOrderIrrelevant()
    {
        var a = new OndaDataQuery(0, 100).WithFilter("Tutar", ">100").WithFilter("Sehir", "ist").WithSort("Tarih", true).WithSearch("ege");
        var b = new OndaDataQuery(0, 100).WithSearch("ege").WithSort("Tarih", true).WithFilter("Sehir", "ist").WithFilter("Tutar", ">100");
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.Equal(a.ToString(), b.ToString());
        Assert.NotEqual(a, a.WithSort("Tarih"));
        Assert.NotEqual(a, a.WithPage(100, 100));
    }

    [Fact]
    public void Query_ToString_IsReadableCacheKey()
    {
        var q = new OndaDataQuery(200, 100).WithSort("Tarih", true).WithFilter("Tutar", ">1000").WithSearch("kalem mavi");
        Assert.Equal("skip=200;take=100;sort=Tarih desc;filter[Tutar]=>1000;search=kalem mavi;", q.ToString());
    }

    [Fact]
    public void Query_EscapesSeparators_SoKeysDoNotCollide()
    {
        var a = new OndaDataQuery(0, 10).WithFilter("A", "x;filter[B]=y");
        var b = new OndaDataQuery(0, 10).WithFilter("A", "x").WithFilter("B", "y");
        Assert.NotEqual(a.ToString(), b.ToString());
    }

    [Fact]
    public void Query_DropsEmptyFilters_AndClampsPaging()
    {
        var q = new OndaDataQuery(-5, -1, filters: new[] { new KeyValuePair<string, string>("A", "  "), new KeyValuePair<string, string>("B", " 5 ") });
        Assert.Equal(0, q.Skip);
        Assert.Equal(0, q.Take);
        Assert.Single(q.Filters);
        Assert.Equal("5", q.Filters["B"]);
        Assert.Empty(q.WithFilter("B", "").Filters);
    }

    [Fact]
    public void Query_SameShape_IgnoresPagingOnly()
    {
        var q = new OndaDataQuery(0, 100).WithFilter("Adet", ">2");
        Assert.True(q.SameShape(q.WithPage(500, 100)));
        Assert.False(q.SameShape(q.WithSearch("x")));
        Assert.Equal(new[] { "Tarih", "Id desc" }, q.WithSort("Tarih").ThenBy("Id", true).Sorts.Select(s => s.ToString()));
    }

    // ---------------- OndaFilterTerm ----------------

    [Theory]
    [InlineData(">1.000", OndaFilterKind.Compare, 1500, true)]
    [InlineData(">1.000", OndaFilterKind.Compare, 999, false)]
    [InlineData("<>0", OndaFilterKind.Compare, 0, false)]
    [InlineData("250", OndaFilterKind.Compare, 250, true)]
    [InlineData("1.000..2.500", OndaFilterKind.Range, 2500, true)]
    [InlineData("1.000..2.500", OndaFilterKind.Range, 2500.5, false)]
    [InlineData("2.500..1.000", OndaFilterKind.Range, 1200, true)]
    [InlineData("100..", OndaFilterKind.Range, 100, true)]
    [InlineData("..100", OndaFilterKind.Range, 101, false)]
    public void Term_Number(string expr, OndaFilterKind kind, double value, bool match)
    {
        var t = OndaFilterTerm.Parse(expr, OndaFilterValueType.Number, Tr);
        Assert.Equal(kind, t.Kind);
        Assert.Equal(match, t.Matches(value, Tr));
    }

    [Fact]
    public void Term_NumberColumnWithText_FallsBackToText_AndNullNeverMatches()
    {
        var t = OndaFilterTerm.Parse("abc", OndaFilterValueType.Number, Tr);
        Assert.Equal(OndaFilterKind.Text, t.Kind);
        Assert.False(OndaFilterTerm.Parse(">0", OndaFilterValueType.Number, Tr).Matches(null));
        Assert.True(OndaFilterTerm.Parse("", OndaFilterValueType.Number, Tr).Matches(null));
    }

    [Theory]
    [InlineData("ist", OndaTextMatch.Contains, "İSTANBUL", true)]
    [InlineData("ist*", OndaTextMatch.StartsWith, "İstanbul", true)]
    [InlineData("tan*", OndaTextMatch.StartsWith, "İstanbul", false)]
    [InlineData("=ankara", OndaTextMatch.Equals, "Ankara", true)]
    [InlineData("=ank", OndaTextMatch.Equals, "Ankara", false)]
    [InlineData("isik", OndaTextMatch.Contains, "Işık Kırtasiye", true)]
    public void Term_Text(string expr, OndaTextMatch mode, string value, bool match)
    {
        var t = OndaFilterTerm.Parse(expr, OndaFilterValueType.Text, Tr);
        Assert.Equal(mode, t.TextMatch);
        Assert.Equal(match, t.Matches(value, Tr));
    }

    [Theory]
    [InlineData("15.03.2026", "2026-03-15", "2026-03-16", false)]
    [InlineData("03.2026", "2026-03-01", "2026-04-01", false)]
    [InlineData("2026", "2026-01-01", "2027-01-01", false)]
    [InlineData(">15.03.2026", "2026-03-16", null, false)]
    [InlineData(">=15.03.2026", "2026-03-15", null, false)]
    [InlineData("<15.03.2026", null, "2026-03-15", false)]
    [InlineData("<=15.03.2026", null, "2026-03-16", false)]
    [InlineData("<>15.03.2026", "2026-03-15", "2026-03-16", true)]
    [InlineData("01.03.2026..31.03.2026", "2026-03-01", "2026-04-01", false)]
    public void Term_Date(string expr, string? from, string? to, bool negate)
    {
        var t = OndaFilterTerm.Parse(expr, OndaFilterValueType.Date, Tr);
        Assert.Equal(OndaFilterKind.DateRange, t.Kind);
        Assert.Equal(from == null ? (DateTime?)null : DateTime.Parse(from, CultureInfo.InvariantCulture), t.From);
        Assert.Equal(to == null ? (DateTime?)null : DateTime.Parse(to, CultureInfo.InvariantCulture), t.To);
        Assert.Equal(negate, t.Negate);
    }

    [Fact]
    public void Term_DateAndBoolean_Match()
    {
        var d = OndaFilterTerm.Parse("03.2026", OndaFilterValueType.Date, Tr);
        Assert.True(d.Matches(new DateTime(2026, 3, 31, 23, 59, 0)));
        Assert.False(d.Matches(new DateTime(2026, 4, 1)));
        Assert.True(OndaFilterTerm.Parse("<>15.03.2026", OndaFilterValueType.Date, Tr).Matches(new DateTime(2026, 3, 14)));
        var b = OndaFilterTerm.Parse("Evet", OndaFilterValueType.Boolean, Tr);
        Assert.Equal(OndaFilterKind.Boolean, b.Kind);
        Assert.True(b.Matches(true));
        Assert.False(OndaFilterTerm.Parse("hayır", OndaFilterValueType.Boolean, Tr).Matches(true));
        Assert.Equal(OndaFilterValueType.Number, OndaFilterTerm.ValueTypeOf(typeof(decimal?)));
        Assert.Equal(OndaFilterValueType.Date, OndaFilterTerm.ValueTypeOf(typeof(DateTime?)));
    }

    // ---------------- OndaQueryableDataProvider: ifade ağacı ----------------

    static OndaQueryableDataProvider<Sip> Db(List<Sip> data) => new(data.AsQueryable()) { TextMode = OndaTextMode.Database, Culture = Tr };

    static int[] Ids(OndaQueryableDataProvider<Sip> p, OndaDataQuery q) => p.ApplySort(p.ApplyFilters(p.Source, q), q).Select(s => s.Id).ToArray();

    static int[] Expected(List<Sip> data, Func<Sip, bool> f) => data.Where(f).Select(s => s.Id).ToArray();

    [Fact]
    public void Expr_NumberCompare_UsesTypedComparisonAndParameters()
    {
        var data = Data();
        var p = Db(data);
        var q = new OndaDataQuery().WithFilter("Tutar", ">1.000");
        var pred = p.BuildPredicate(q)!;
        Assert.Equal(ExpressionType.GreaterThan, pred.Body.NodeType);
        var right = Assert.IsAssignableFrom<MemberExpression>(((BinaryExpression)pred.Body).Right); // sabit değil: parametre (EF Core SQL parametresi yapar)
        Assert.Equal(typeof(decimal), right.Type);
        Assert.Equal(Expected(data, s => s.Tutar > 1000), Ids(p, q));
    }

    [Fact]
    public void Expr_Range_IsInclusiveAndAlso()
    {
        var data = Data();
        var p = Db(data);
        var q = new OndaDataQuery().WithFilter("Tutar", "100..250");
        Assert.Equal(ExpressionType.AndAlso, p.BuildPredicate(q)!.Body.NodeType);
        Assert.Equal(Expected(data, s => s.Tutar >= 100 && s.Tutar <= 250), Ids(p, q));
    }

    [Fact]
    public void Expr_IntegerColumn_WithFraction_IsAdjusted()
    {
        var data = Data();
        var p = Db(data);
        Assert.Equal(Expected(data, s => s.Adet > 4), Ids(p, new OndaDataQuery().WithFilter("Adet", ">4,5")));
        Assert.Equal(Expected(data, s => s.Adet <= 4), Ids(p, new OndaDataQuery().WithFilter("Adet", "<4,5")));
        Assert.Empty(Ids(p, new OndaDataQuery().WithFilter("Adet", "=4,5")));
        Assert.Empty(Ids(p, new OndaDataQuery().WithFilter("Adet", ">99999999999")));
    }

    [Fact]
    public void Expr_DoubleEquality_UsesTolerance()
    {
        var data = Data();
        Assert.Equal(new[] { 3 }, Ids(Db(data), new OndaDataQuery().WithFilter("Puan", "=0,3")));
    }

    [Fact]
    public void Expr_NullableNotEqual_ExcludesNulls()
    {
        var data = Data();
        Assert.Equal(Expected(data, s => s.Indirim != null && s.Indirim != 0), Ids(Db(data), new OndaDataQuery().WithFilter("Indirim", "<>0")));
    }

    [Fact]
    public void Expr_Text_DatabaseMode_UsesContainsAndStartsWith()
    {
        var data = Data();
        var p = Db(data);
        var contains = p.BuildPredicate(new OndaDataQuery().WithFilter("Musteri", "Gıda"))!;
        Assert.Contains("Contains", contains.ToString());
        Assert.DoesNotContain("Fold", contains.ToString());
        Assert.Equal(Expected(data, s => s.Musteri.Contains("Gıda")), Ids(p, new OndaDataQuery().WithFilter("Musteri", "Gıda")));
        Assert.Contains("StartsWith", p.BuildPredicate(new OndaDataQuery().WithFilter("Sehir", "İz*"))!.ToString());
        Assert.Equal(Expected(data, s => s.Sehir != null && s.Sehir.StartsWith("İz")), Ids(p, new OndaDataQuery().WithFilter("Sehir", "İz*")));
        Assert.Equal(Expected(data, s => s.Sehir == "Ankara"), Ids(p, new OndaDataQuery().WithFilter("Sehir", "=Ankara")));
    }

    [Fact]
    public void Expr_Date_DayMonthAndNullable()
    {
        var data = Data();
        var p = Db(data);
        Assert.Equal(Expected(data, s => s.Tarih.Month == 2 && s.Tarih.Year == 2026), Ids(p, new OndaDataQuery().WithFilter("Tarih", "02.2026")));
        Assert.Equal(Expected(data, s => s.Tarih >= new DateTime(2026, 6, 1)), Ids(p, new OndaDataQuery().WithFilter("Tarih", ">=01.06.2026")));
        Assert.Equal(Expected(data, s => s.Teslim != null && s.Teslim < new DateTime(2026, 2, 5)), Ids(p, new OndaDataQuery().WithFilter("Teslim", "<05.02.2026")));
        Assert.Equal(Expected(data, s => s.Teslim != null && s.Teslim.Value.Date != new DateTime(2026, 2, 5)), Ids(p, new OndaDataQuery().WithFilter("Teslim", "<>05.02.2026")));
    }

    [Fact]
    public void Expr_Boolean_AndSearch_AndTogether()
    {
        var data = Data();
        var p = Db(data);
        var q = new OndaDataQuery().WithFilter("Odendi", "evet").WithSearch("Ege", new[] { "Musteri", "Sehir" });
        Assert.Equal(Expected(data, s => s.Odendi && (s.Musteri.Contains("Ege") || (s.Sehir ?? "").Contains("Ege"))), Ids(p, q));
        Assert.Empty(Ids(p, new OndaDataQuery().WithSearch("ege yok")));
    }

    [Fact]
    public void Expr_FoldedMode_IsTurkishInsensitive_AndAutoDetected()
    {
        var data = Data();
        var p = new OndaQueryableDataProvider<Sip>(data.AsQueryable()) { Culture = Tr };
        Assert.True(p.UsesFoldedText);
        Assert.Equal(Expected(data, s => s.Musteri == "Işık Kırtasiye"), Ids(p, new OndaDataQuery().WithSearch("ISIK kirtasiye")));
        Assert.Equal(Expected(data, s => s.Sehir == "Şanlıurfa"), Ids(p, new OndaDataQuery().WithFilter("Sehir", "sanli*")));
    }

    [Fact]
    public void Expr_UnknownColumn_Throws()
    {
        var p = Db(Data());
        Assert.Throws<ArgumentException>(() => p.BuildPredicate(new OndaDataQuery().WithFilter("Yok", "1")));
        Assert.Throws<ArgumentException>(() => p.ApplySort(p.Source, new OndaDataQuery().WithSort("Yok")));
    }

    [Fact]
    public void Sort_AppendsKeyColumn_ForStablePaging()
    {
        var data = Data();
        var p = Db(data);
        var q = new OndaDataQuery(0, 1000).WithSort("Musteri", descending: true);
        Assert.Equal(data.OrderByDescending(s => s.Musteri).ThenBy(s => s.Id).Select(s => s.Id), p.Apply(q).Select(s => s.Id));
        Assert.Contains("ThenBy", p.Apply(q).Expression.ToString());
        p.KeyColumn = "";
        Assert.DoesNotContain("ThenBy", p.Apply(q).Expression.ToString());
    }

    [Fact]
    public async Task Queryable_Paging_Boundaries()
    {
        var p = Db(Data(250));
        var last = await p.FetchAsync(new OndaDataQuery(200, 100), CancellationToken.None);
        Assert.Equal(250, last.TotalCount);
        Assert.Equal(50, last.Items.Count);
        Assert.Equal(201, last.Items[0].Id);
        var beyond = await p.FetchAsync(new OndaDataQuery(1000, 100), CancellationToken.None);
        Assert.Empty(beyond.Items);
        Assert.Equal(250, beyond.TotalCount);
    }

    [Fact]
    public async Task Queryable_CountsOncePerShape_AndReturnsTotals()
    {
        var data = Data();
        var p = Db(data);
        var q = new OndaDataQuery(0, 50).WithFilter("Adet", ">5").WithTotals(new[] { "Tutar" });
        var a = await p.FetchAsync(q, CancellationToken.None);
        await p.FetchAsync(q.WithPage(50, 50), CancellationToken.None);
        await p.FetchAsync(q.WithSort("Tutar", true), CancellationToken.None); // sıralama sayıyı değiştirmez
        Assert.Equal(1, p.CountQueryCount);
        Assert.Equal((double)data.Where(s => s.Adet > 5).Sum(s => s.Tutar), a.Totals!["Tutar"], 3);
        await p.FetchAsync(q.WithFilter("Adet", ">6"), CancellationToken.None);
        Assert.Equal(2, p.CountQueryCount);
    }

    // ---------------- OndaListDataProvider ----------------

    [Fact]
    public async Task List_FiltersSearchesSorts_LikeQueryable()
    {
        var data = Data();
        var list = new OndaListDataProvider<Sip>(data) { Culture = Tr };
        var db = new OndaQueryableDataProvider<Sip>(data.AsQueryable()) { Culture = Tr };
        var q = new OndaDataQuery(0, 1000).WithFilter("Tutar", "100..1.500").WithFilter("Tarih", "<15.03.2026").WithSearch("ege").WithSort("Tutar", true);
        var a = await list.FetchAsync(q, CancellationToken.None);
        var b = await db.FetchAsync(q, CancellationToken.None);
        Assert.Equal(b.Items.Select(s => s.Id), a.Items.Select(s => s.Id));
        Assert.Equal(b.TotalCount, a.TotalCount);
        Assert.NotEmpty(a.Items);
    }

    [Fact]
    public async Task List_MultiSort_IsStable_AndBuildsViewOncePerShape()
    {
        var data = Data();
        var p = new OndaListDataProvider<Sip>(data) { Culture = Tr };
        var q = new OndaDataQuery(0, 20).WithSort("Musteri").ThenBy("Adet", true);
        var first = await p.FetchAsync(q, CancellationToken.None);
        await p.FetchAsync(q.WithPage(20, 20), CancellationToken.None);
        Assert.Equal(1, p.ViewBuildCount);
        var expected = data.OrderBy(s => s.Musteri, StringComparer.Create(Tr, true)).ThenByDescending(s => s.Adet).ThenBy(s => s.Id).Take(20).Select(s => s.Id);
        Assert.Equal(expected, first.Items.Select(s => s.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => p.FetchAsync(new OndaDataQuery().WithFilter("Yok", "1"), CancellationToken.None));
    }

    [Fact]
    public async Task List_CancelledToken_Throws()
    {
        var p = new OndaListDataProvider<Sip>(Data());
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => p.FetchAsync(new OndaDataQuery(), cts.Token));
    }

    // ---------------- OndaPageCache ----------------

    [Fact]
    public async Task Cache_SecondRequestIsHit_AndConcurrentRequestsShareOneFetch()
    {
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data()));
        using var cache = new OndaPageCache<Sip>(gate, pageSize: 50);
        var t1 = cache.GetPageAsync(1);
        var t2 = cache.GetPageAsync(1);
        await Until(() => gate.Queries.Count == 1);
        gate.Release();
        var p1 = await t1;
        Assert.Same(p1, await t2);
        var again = await cache.GetPageAsync(1);
        Assert.Equal(50, again!.Items.Count);
        Assert.Single(gate.Queries);
        Assert.Equal(50, gate.Queries[0].Skip);
        Assert.Equal(1, cache.Stats.Fetches);
        Assert.True(cache.Stats.Hits >= 2);
        Assert.True(cache.TryGetItem(75, out var item));
        Assert.Equal(76, item.Id);
        Assert.Equal(75, cache.IndexOf(item));
    }

    [Fact]
    public async Task Cache_EnsureRange_RequestsVisibleAndPrefetchesInScrollDirection()
    {
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data(1000))) { Open = true };
        using var cache = new OndaPageCache<Sip>(gate, pageSize: 100, maxConcurrentFetches: 4);
        Assert.Equal(2, cache.EnsureRange(0, 30)); // sayfa 0 + önden 1
        await Until(() => cache.IsPageLoaded(0) && cache.IsPageLoaded(1));
        Assert.Equal(0, cache.EnsureRange(0, 30)); // tekrar istemez
        cache.EnsureRange(150, 180);               // aşağı: 1 var, önden 2
        await Until(() => cache.IsPageLoaded(2));
        cache.EnsureRange(950, 999);               // son sayfa: önden yok
        await Until(() => cache.IsPageLoaded(9));
        cache.EnsureRange(510, 540);               // yukarı kaydırma: önden 4
        await Until(() => cache.IsPageLoaded(5) && cache.IsPageLoaded(4));
        Assert.False(cache.IsPageLoaded(6));
        Assert.Equal(1000, cache.TotalCount);
    }

    [Fact]
    public async Task Cache_CancelsRequestsThatScrolledAway()
    {
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data(5000)));
        using var cache = new OndaPageCache<Sip>(gate, pageSize: 100, maxConcurrentFetches: 4);
        cache.EnsureRange(0, 20);
        await Until(() => gate.Queries.Count == 2);
        cache.EnsureRange(3000, 3020); // eski aralık artık gerekmiyor
        await Until(() => gate.Cancelled == 2 && gate.Queries.Count == 4);
        gate.Release();
        await Until(() => cache.IsPageLoaded(30));
        Assert.False(cache.IsPageLoaded(0));
        Assert.True(cache.Stats.Cancelled >= 2);
    }

    [Fact]
    public async Task Cache_QueryChange_InvalidatesAndDiscardsLateResults()
    {
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data()));
        using var cache = new OndaPageCache<Sip>(gate, pageSize: 50, maxConcurrentFetches: 2);
        var old = cache.GetPageAsync(0);
        await Until(() => gate.Queries.Count == 1);
        Assert.True(cache.SetQuery(new OndaDataQuery().WithFilter("Odendi", "evet")));
        Assert.False(cache.SetQuery(new OndaDataQuery(500, 7).WithFilter("Odendi", "evet"))); // yalnız sayfa farkı: aynı biçim
        Assert.Null(await old);
        gate.Open = true;
        var fresh = await cache.GetPageAsync(0);
        Assert.Equal(100, fresh!.TotalCount);
        Assert.All(fresh.Items, s => Assert.True(s.Odendi));
        Assert.Equal(50, cache.Query.Take);
    }

    [Fact]
    public async Task Cache_EvictsLeastRecentlyUsed_ButKeepsVisiblePages()
    {
        var p = new OndaListDataProvider<Sip>(Data(2000));
        using var cache = new OndaPageCache<Sip>(p, pageSize: 10, capacity: 3);
        for (int i = 0; i < 6; i++) await cache.GetPageAsync(i);
        Assert.True(cache.Stats.LoadedPages <= 3 + 6); // istenen sayfalar korunur
        cache.EnsureRange(500, 505);
        await Until(() => cache.IsPageLoaded(50) && cache.IsPageLoaded(51));
        Assert.True(cache.Stats.LoadedPages <= 3);
        Assert.True(cache.IsPageLoaded(50));
    }

    [Fact]
    public async Task Cache_Failure_RaisesEvent_AndRetryRecovers()
    {
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data())) { Open = true, FailCount = 1 };
        using var cache = new OndaPageCache<Sip>(gate, pageSize: 50);
        OndaDataLoadEventArgs? failed = null;
        cache.PageFailed += (_, e) => failed = e;
        Assert.Null(await cache.GetPageAsync(0));
        Assert.NotNull(failed);
        Assert.Equal(0, failed!.Page);
        Assert.IsType<InvalidOperationException>(cache.LastError);
        cache.EnsureRange(0, 10);
        Assert.False(cache.IsPageLoading(0) || cache.IsPageLoaded(0)); // hatalı sayfa kendiliğinden yeniden istenmez
        cache.Retry();
        await Until(() => cache.IsPageLoaded(0));
        Assert.Null(cache.LastError);
    }

    // ---------------- Grid ----------------

    static (OndaGrid grid, OndaGridColumn tutar) MakeGrid()
    {
        var g = new OndaGrid { Size = new Size(800, 400) };
        g.Columns.Add(new OndaGridColumn("Id", "No", 80, OndaColumnKind.Number));
        g.Columns.Add(new OndaGridColumn("Musteri", "Müşteri", 200));
        g.Columns.Add(new OndaGridColumn("Sehir", "Şehir", 120));
        OndaGridColumn tutar;
        g.Columns.Add(tutar = new OndaGridColumn("Tutar", "Tutar", 120, OndaColumnKind.Money) { ShowTotal = true });
        return (g, tutar);
    }

    [Fact]
    public void Grid_TotalFromProvider_RowsAreSkeletonUntilPageArrives() => UiPump.Run(async () =>
    {
        var (g, tutar) = MakeGrid();
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data(1000)));
        g.SetDataProvider(gate, pageSize: 50);
        Assert.True(g.IsServerMode);
        Assert.Same(gate, g.DataProvider);
        Assert.False(g.ServerTotalKnown);
        Assert.Equal(0, g.RowCount);
        Assert.True(g.ServerShimmer);              // iskelet parıltısı
        await Until(() => gate.Queries.Count >= 1);
        gate.Open = true;
        gate.Release();
        await Until(() => g.RowCount == 1000);
        Assert.Equal(1000, g.TotalCount);
        Assert.Equal(1000, g.RowSlotCount);
        Assert.True(g.IsServerRowLoaded(0));
        Assert.False(g.IsServerRowLoaded(900));    // ekran dışı sayfa istenmedi
        Assert.Equal((double)Data(1000).Sum(s => s.Tutar), g.Sum(tutar), 3);
        Assert.Contains(new[] { "Tutar" }[0], g.ServerQuery!.TotalColumns);
        g.Dispose();
    });

    [Fact]
    public void Peek_ShowsPlaceholder_UntilRowArrives() => UiPump.Run(async () =>
    {
        var (g, _) = MakeGrid();
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data(1000))) { Open = true };
        g.SetDataProvider(gate, pageSize: 50);
        await Until(() => g.RowCount == 1000);
        using var peek = new OndaPeek(g) { Headless = true };
        peek.Card<Sip>(x => "No " + x.Id);
        gate.Open = false;
        g.SelectedIndex = 900;
        peek.Show();
        Assert.True(peek.IsOpen);
        Assert.True(peek.Content!.Pending);
        g.EnsureVisible(900, smooth: false);
        g.ServerEnsureVisible();
        gate.Open = true; gate.Release();
        await Until(() => g.SelectedItem != null);
        ((IOndaGridPeek)peek).GridPainted(); // satır gelince tablo yeniden çizilir
        Assert.False(peek.Content!.Pending);
        Assert.Equal("No 901", peek.Content.Title);
        g.Dispose();
    });

    [Fact]
    public void Grid_CtrlEnd_SelectsLastRow_AndLoadsItsPage() => UiPump.Run(async () =>
    {
        var (g, _) = MakeGrid();
        g.SetDataProvider(new OndaListDataProvider<Sip>(Data(1000)), pageSize: 50);
        await Until(() => g.RowCount == 1000);
        g.SelectedIndex = g.RowCount - 1;
        Assert.Equal(999, g.SelectedIndex);
        g.ServerEnsureVisible();
        g.EnsureVisible(999, smooth: false);
        g.ServerEnsureVisible();
        await Until(() => g.SelectedItem != null);
        Assert.Equal(1000, ((Sip)g.SelectedItem!).Id);
        g.MoveSelection(-60); // PageUp benzeri
        Assert.Equal(939, g.SelectedIndex);
        g.Dispose();
    });

    [Fact]
    public void Grid_FilterAndSearchAreDebounced_SortIsImmediate() => UiPump.Run(async () =>
    {
        var (g, tutar) = MakeGrid();
        g.SetDataProvider(new OndaListDataProvider<Sip>(Data(1000)), pageSize: 50);
        await Until(() => g.RowCount == 1000);
        tutar.FilterText = ">10.000";
        g.ApplyView();
        Assert.True(g.HasPendingServerQuery);
        Assert.Empty(g.ServerQuery!.Filters);          // henüz gönderilmedi
        Assert.True(g.FlushServerQuery());
        Assert.Equal(">10.000", g.ServerQuery!.Filters["Tutar"]);
        await Until(() => g.RowCount == 200);           // 12,5 × i > 10.000 → i > 800
        g.Sort(tutar, descending: true);
        Assert.False(g.HasPendingServerQuery);
        Assert.Equal("Tutar desc", g.ServerQuery!.Sorts.Single().ToString());
        g.SearchText = "ege";
        Assert.True(g.HasPendingServerQuery);
        g.SearchText = "";                               // geri silindi: istek gerekmez
        Assert.False(g.HasPendingServerQuery);
        g.Dispose();
    });

    [Fact]
    public void Grid_ShouldDebounce_OnlyForFilterOrSearch()
    {
        var q = new OndaDataQuery(0, 50).WithFilter("A", "1");
        Assert.False(OndaGrid.ShouldDebounce(q, q.WithSort("A", true)));
        Assert.True(OndaGrid.ShouldDebounce(q, q.WithFilter("A", "12")));
        Assert.True(OndaGrid.ShouldDebounce(q, q.WithSearch("x")));
    }

    [Fact]
    public void Grid_ProviderError_RaisesDataError_AndRetryLoads() => UiPump.Run(async () =>
    {
        var (g, _) = MakeGrid();
        var gate = new GateProvider<Sip>(new OndaListDataProvider<Sip>(Data(300))) { Open = true, FailCount = 1 };
        OndaDataLoadEventArgs? err = null;
        int loaded = 0;
        g.DataError += (_, e) => err = e;
        g.DataLoaded += (_, _) => Interlocked.Increment(ref loaded);
        g.SetDataProvider(gate, pageSize: 50);
        await Until(() => err != null && g.ServerError != null);
        Assert.Equal("Bağlantı kesildi", err!.Error!.Message);
        g.RetryDataLoad();
        await Until(() => g.IsServerRowLoaded(0));
        Assert.Null(g.ServerError);
        Assert.True(loaded >= 1);
        g.Dispose();
    });

    [Fact]
    public void Grid_EditDetailsAndRowDrag_AreOffInServerMode_DataSourceLeavesIt() => UiPump.Run(async () =>
    {
        var (g, _) = MakeGrid();
        g.AllowEdit = true;
        g.AllowRowReorder = true;
        g.DetailSource = _ => new List<Sip>();
        g.SetDataProvider(new OndaListDataProvider<Sip>(Data(100)), pageSize: 50);
        await Until(() => g.IsServerRowLoaded(0));
        g.SelectedIndex = 0;
        Assert.False(g.BeginEdit());
        Assert.False(g.HasDetails);
        Assert.Equal(0, g.RowHandleW);
        g.DataSource = Data(5);
        Assert.False(g.IsServerMode);
        Assert.Equal(5, g.RowCount);
        Assert.True(g.HasDetails);
        g.Dispose();
    });

    [Fact]
    public void Grid_AutoGeneratesColumnsFromProviderType()
    {
        var g = new OndaGrid();
        g.SetDataProvider(new OndaListDataProvider<Sip>(Data(10)));
        Assert.Contains(g.Columns, c => c.Field == "Musteri");
        Assert.Contains(g.Columns, c => c.Field == "Tarih" && c.Kind == OndaColumnKind.Date);
        g.ClearDataProvider();
        Assert.False(g.IsServerMode);
        Assert.Equal(0, g.RowCount);
        g.Dispose();
    }
}
