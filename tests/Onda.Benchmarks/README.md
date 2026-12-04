# Onda.Benchmarks

Sunucu modu ve veri motorunun performans ölçümleri ([BenchmarkDotNet](https://benchmarkdotnet.org)).
Bu proje `Onda.slnx`'e bilerek eklenmedi; normal derleme ve testleri yavaşlatmasın diye ayrı çalıştırılır.

## Çalıştırma

Depo kökünden:

```bat
dotnet run -c Release --project tests\Onda.Benchmarks -- --filter *
```

Yalnız birini çalıştırmak için filtreyi daraltın:

```bat
dotnet run -c Release --project tests\Onda.Benchmarks -- --filter *DataView*
dotnet run -c Release --project tests\Onda.Benchmarks -- --filter *QueryableProvider*
dotnet run -c Release --project tests\Onda.Benchmarks -- --filter *PageCache*
```

Sonuçlar `BenchmarkDotNet.Artifacts\results` klasörüne (Markdown, CSV, HTML) yazılır. Ölçümler `[ShortRunJob]`
ile kısa tutuldu (3 ısınma + 3 ölçüm); daha kesin sonuç için sınıflardaki özniteliği `[SimpleJob]` yapın.

## Ne ölçülüyor

| Sınıf | Ölçüm |
|---|---|
| `DataViewBenchmarks` | `OndaDataView`: sayısal + metin filtresi ve sıralama; çok kelimeli Türkçe arama (100 bin ve 1 milyon satır) |
| `QueryableProviderBenchmarks` | `OndaQueryableDataProvider`: grid sorgusunu ifade ağacına çevirme (EF Core'a gitmeden önceki kısım) ve 100 bin satırlık bellekte bir sayfa |
| `PageCacheBenchmarks` | `OndaPageCache`: çizimde satır başına okuma, her çizimde çağrılan aralık bildirimi, önbellek isabeti |
