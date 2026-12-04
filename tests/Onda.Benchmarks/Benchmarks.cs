using System.Globalization;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace Onda.Benchmarks;

public static class Program
{
    // dotnet run -c Release -- --filter *            (hepsi)
    // dotnet run -c Release -- --filter *DataView*   (yalnız biri)
    public static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
}

public sealed class Siparis
{
    public int Id { get; set; }
    public string Musteri { get; set; } = "";
    public string Sehir { get; set; } = "";
    public decimal Tutar { get; set; }
    public int Adet { get; set; }
    public DateTime Tarih { get; set; }
    public bool Odendi { get; set; }
}

static class Veri
{
    static readonly string[] Musteriler = { "Ege Yapı", "Anadolu Kırtasiye", "Marmara Gıda", "Karadeniz Tekstil", "Işık Mobilya", "Çınar Lojistik", "Toros Otomotiv", "Uludağ İçecek" };
    static readonly string[] Sehirler = { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya", "Konya", "Şanlıurfa", "Trabzon" };

    public static List<Siparis> Uret(int n)
    {
        var r = new Random(42);
        var start = new DateTime(2024, 1, 1);
        var list = new List<Siparis>(n);
        for (int i = 0; i < n; i++)
            list.Add(new Siparis
            {
                Id = i + 1,
                Musteri = Musteriler[r.Next(Musteriler.Length)],
                Sehir = Sehirler[r.Next(Sehirler.Length)],
                Tutar = Math.Round((decimal)(r.NextDouble() * 20000), 2),
                Adet = r.Next(1, 50),
                Tarih = start.AddMinutes(i),
                Odendi = r.Next(3) != 0,
            });
        return list;
    }
}

/// <summary>Grid'in bellekteki motoru: sayısal filtre + metin filtresi + sıralama, tam yeniden hesap.</summary>
[ShortRunJob, MemoryDiagnoser]
public class DataViewBenchmarks
{
    List<Siparis> _rows = new();

    [Params(100_000, 1_000_000)]
    public int Rows;

    [GlobalSetup]
    public void Setup()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        _rows = Veri.Uret(Rows);
    }

    static object? Value(Siparis s, string c) => c switch { "Tutar" => s.Tutar, "Adet" => s.Adet, "Sehir" => s.Sehir, "Musteri" => s.Musteri, _ => s.Tarih };
    static string Text(Siparis s, string c) => c switch { "Sehir" => s.Sehir, "Musteri" => s.Musteri, _ => Value(s, c)?.ToString() ?? "" };

    [Benchmark(Description = "Filtre (>5.000 + şehir) + sıralama (Tutar)")]
    public int FilterAndSort()
    {
        var v = new OndaDataView<Siparis, string>(Value, Text);
        v.SetSource(_rows);
        v.SetFilter("Tutar", ">5.000", numeric: true);
        v.SetFilter("Sehir", "ist");
        v.Sort("Tutar", descending: true);
        return v.Refresh().Count;
    }

    [Benchmark(Description = "Çok kelimeli arama (Türkçe katlama)")]
    public int Search()
    {
        var v = new OndaDataView<Siparis, string>(Value, Text) { SearchColumns = new[] { "Musteri", "Sehir" } };
        v.SetSource(_rows);
        v.SearchText = "ışık izmir";
        return v.Refresh().Count;
    }
}

/// <summary>Grid sorgusunu ifade ağacına çevirme maliyeti (EF Core'a gitmeden önceki kısım) ve bellekte bir sayfa.</summary>
[ShortRunJob, MemoryDiagnoser]
public class QueryableProviderBenchmarks
{
    OndaQueryableDataProvider<Siparis> _db = null!;
    OndaQueryableDataProvider<Siparis> _mem = null!;
    OndaDataQuery _query = null!;

    [GlobalSetup]
    public void Setup()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        var rows = Veri.Uret(100_000);
        _db = new OndaQueryableDataProvider<Siparis>(rows.AsQueryable()) { TextMode = OndaTextMode.Database };
        _mem = new OndaQueryableDataProvider<Siparis>(rows.AsQueryable()) { CacheTotalCount = true };
        _query = new OndaDataQuery(500, 100)
            .WithFilter("Tutar", "1.000..15.000").WithFilter("Tarih", ">=01.02.2024").WithFilter("Sehir", "ist*").WithFilter("Odendi", "evet")
            .WithSearch("ege yapı", new[] { "Musteri", "Sehir" }).WithSort("Tutar", true);
    }

    [Benchmark(Description = "BuildPredicate (4 filtre + arama)")]
    public object? BuildPredicate() => _db.BuildPredicate(_query);

    [Benchmark(Description = "Apply: Where+OrderBy+Skip/Take ifadesi")]
    public object BuildFullQuery() => _db.Apply(_query).Expression;

    [Benchmark(Description = "FetchAsync: 100k bellekte, ilk sayfa (sayım önbellekte)")]
    public int FetchPage() => _mem.FetchAsync(_query.WithPage(0, 100), CancellationToken.None).GetAwaiter().GetResult().Items.Count;
}

/// <summary>Sayfa önbelleği: çizimde her satır için yapılan okuma ve her çizimde çağrılan aralık bildirimi.</summary>
[ShortRunJob, MemoryDiagnoser]
public class PageCacheBenchmarks
{
    OndaPageCache<Siparis> _cache = null!;
    int _i;

    [GlobalSetup]
    public void Setup()
    {
        var provider = new OndaListDataProvider<Siparis>(Veri.Uret(1_000_000));
        _cache = new OndaPageCache<Siparis>(provider, pageSize: 100, capacity: 12, maxConcurrentFetches: 4);
        for (int p = 0; p < 4; p++) _cache.GetPageAsync(p).GetAwaiter().GetResult();
    }

    [GlobalCleanup]
    public void Cleanup() => _cache.Dispose();

    [Benchmark(Description = "TryGetItem (isabet)")]
    public bool TryGetItem() => _cache.TryGetItem(_i++ % 300, out _);

    [Benchmark(Description = "EnsureRange (sayfalar bellekte: istek yok)")]
    public int EnsureRangeSteady() => _cache.EnsureRange(100, 125);

    [Benchmark(Description = "GetPageAsync (isabet)")]
    public int GetPageHit() => _cache.GetPageAsync(2).GetAwaiter().GetResult()!.Items.Count;
}
