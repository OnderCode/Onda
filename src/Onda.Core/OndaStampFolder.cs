using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace Onda;

/// <summary>
/// Kaşeleri bir klasörde saklar; her kaşe ayrı dosyadır. Klasör ağda paylaşılırsa kaşeleri herkes görür.
/// </summary>
/// <remarks>Klasöre yazabilen herkes dosyaları elle de değiştirebilir: kaşe imza yerine geçmez. Önemli onaylarda <see cref="IOndaStampStore"/> ile veritabanı kullanın.</remarks>
public sealed class OndaStampFolder : IOndaStampStore
{
    /// <param name="path">Klasör; yoksa ilk kaşede oluşturulur.</param>
    public OndaStampFolder(string path) { FolderPath = RecordFolder.FullPath(path); }

    /// <summary>Kaşelerin durduğu klasör.</summary>
    public string FolderPath { get; }

    /// <summary>Klasördeki kaşeleri okur; bozuk ya da o an yazılmakta olan dosya atlanır.</summary>
    public IEnumerable<OndaStampMark> Load() => RecordFolder.Load(FolderPath, "stamp", nameof(OndaStampFolder), Read);

    static OndaStampMark Read(string id, XElement x)
    {
        string At(string name) => (string?)x.Attribute(name) ?? "";
        double Pos(string name) => double.Parse(At(name), NumberStyles.Float, CultureInfo.InvariantCulture);
        return new OndaStampMark
        {
            Id = id, RecordType = At("type"), RecordKey = At("key"), Name = At("name"), Author = At("author"), X = Pos("x"), Y = Pos("y"),
            CreatedAt = DateTime.Parse(At("created"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime(),
        };
    }

    /// <inheritdoc />
    public void Save(OndaStampMark stamp)
    {
        if (stamp == null) throw new ArgumentNullException(nameof(stamp));
        RecordFolder.Save(FolderPath, stamp.Id, new XElement("stamp",
            new XAttribute("type", StickyBook.Clean(stamp.RecordType)), new XAttribute("key", StickyBook.Clean(stamp.RecordKey)),
            new XAttribute("name", StickyBook.Clean(stamp.Name)), new XAttribute("author", StickyBook.Clean(stamp.Author)),
            new XAttribute("created", stamp.CreatedAt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)),
            new XAttribute("x", StampBook.Unit(stamp.X).ToString("0.####", CultureInfo.InvariantCulture)),
            new XAttribute("y", StampBook.Unit(stamp.Y).ToString("0.####", CultureInfo.InvariantCulture))));
    }

    /// <inheritdoc />
    public void Remove(OndaStampMark stamp) => RecordFolder.Remove(FolderPath, (stamp ?? throw new ArgumentNullException(nameof(stamp))).Id);
}
