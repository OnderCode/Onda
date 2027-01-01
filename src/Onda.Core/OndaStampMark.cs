using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>Bir kayda basılmış kaşe. Veritabanı tablosuna olduğu gibi eşlenebilir.</summary>
public sealed class OndaStampMark
{
    /// <summary>Kaşe adı bu kadar harften uzun olamaz.</summary>
    public const int MaxNameLength = 24;

    /// <summary>Kaşenin değişmeyen kimliği.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Kaydın türü (sınıfın adı): "Talep".</summary>
    public string RecordType { get; set; } = "";

    /// <summary>Kaydın anahtarı, metin olarak.</summary>
    public string RecordKey { get; set; } = "";

    /// <summary>Kaşenin üstünde yazan: "ONAYLANDI". Rengi aynı adla tanımlanan kaşeden gelir.</summary>
    public string Name { get; set; } = "";

    /// <summary>Basan.</summary>
    public string Author { get; set; } = "";

    /// <summary>Basıldığı an (yerel saat).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Kaşenin ortasının formdaki yeri, okuma yönünde: 0 satır başı, 1 satır sonu.</summary>
    public double X { get; set; } = 0.78;

    /// <summary>Kaşenin ortasının formdaki yeri: 0 üst, 1 alt.</summary>
    public double Y { get; set; } = 0.24;

    internal OndaStampMark Clone() => (OndaStampMark)MemberwiseClone();
}

/// <summary>
/// Kaşelerin durduğu yer. Hazır olanı <see cref="OndaStampFolder"/>; önemli onaylarda bu üç yöntemi yazıp kaşeleri veritabanında tutun.
/// </summary>
public interface IOndaStampStore
{
    /// <summary>
    /// Bütün kaşeleri okur. Arayüz beklemesin diye arka plan iş parçacığında çağrılır: kendi bağlantınızı açın, kontrole dokunmayın.
    /// </summary>
    IEnumerable<OndaStampMark> Load();

    /// <summary>Kaşeyi ekler; aynı <see cref="OndaStampMark.Id"/> varsa üstüne yazar. Hata atarsa kaşe basılmaz ve kullanıcıya söylenir.</summary>
    void Save(OndaStampMark stamp);

    /// <summary>Kaşeyi kaldırır; başkası kaldırmışsa hata vermez.</summary>
    void Remove(OndaStampMark stamp);
}
