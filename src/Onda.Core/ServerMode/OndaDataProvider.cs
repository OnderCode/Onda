using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Onda;

/// <summary>
/// Sunucu modu veri kaynağı: grid bütün kayıtları belleğe almaz, yalnız ekrandaki sayfaları bu arabirimden ister.
/// Veritabanı, web API ya da hesaplanan veri için kendi sağlayıcınızı yazın; hazırları:
/// <see cref="OndaListDataProvider{T}"/> (bellekteki liste) ve <see cref="OndaQueryableDataProvider{T}"/> (IQueryable / EF Core).
/// </summary>
/// <typeparam name="T">Satır türü.</typeparam>
/// <remarks>
/// Aynı anda birden çok çağrı gelebilir (önden yükleme); sağlayıcı iş parçacığı güvenli olmalı ya da
/// <see cref="OndaPageCache{T}"/>'in eşzamanlı istek sınırını 1'de bırakın (varsayılan). İptal edilen istekte
/// <see cref="OperationCanceledException"/> fırlatmak doğrudur; grid bunu hata saymaz.
/// </remarks>
public interface IOndaDataProvider<T>
{
    /// <summary>Sorgunun istediği sayfayı ve filtreden geçen toplam satır sayısını döner.</summary>
    Task<OndaDataPage<T>> FetchAsync(OndaDataQuery query, CancellationToken cancellationToken);
}

/// <summary>Sağlayıcının döndüğü sayfa: satırlar, filtreden geçen toplam satır sayısı ve isteğe bağlı kolon toplamları.</summary>
/// <typeparam name="T">Satır türü.</typeparam>
public sealed class OndaDataPage<T>
{
    static readonly T[] Empty = new T[0];

    /// <param name="items">Sayfadaki satırlar (en fazla <see cref="OndaDataQuery.Take"/> kadar).</param>
    /// <param name="totalCount">Filtre ve aramadan geçen bütün satırların sayısı (sayfa değil).</param>
    /// <param name="totals">Kolon adı → toplam (<see cref="OndaDataQuery.TotalColumns"/> için); yoksa null.</param>
    public OndaDataPage(IReadOnlyList<T>? items, int totalCount, IReadOnlyDictionary<string, double>? totals = null)
    {
        Items = items ?? Empty;
        TotalCount = Math.Max(0, totalCount);
        Totals = totals;
    }

    /// <summary>Sayfadaki satırlar.</summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>Filtreden geçen toplam satır sayısı.</summary>
    public int TotalCount { get; }

    /// <summary>Kolon toplamları (kolon adı → toplam); sağlayıcı vermediyse null.</summary>
    public IReadOnlyDictionary<string, double>? Totals { get; }
}
