using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace Onda;

/// <summary>
/// Notları bir klasörde saklar; her not ayrı dosyadır. Klasör ağda paylaşılırsa notları herkes görür, iki kişi aynı anda yazınca
/// birbirini ezmez.
/// </summary>
public sealed class OndaStickyFolder : IOndaStickyStore
{
    /// <param name="path">Klasör; yoksa ilk notta oluşturulur.</param>
    public OndaStickyFolder(string path) { FolderPath = RecordFolder.FullPath(path); }

    /// <summary>Notların durduğu klasör.</summary>
    public string FolderPath { get; }

    /// <summary>Klasördeki notları okur; bozuk ya da o an yazılmakta olan dosya atlanır.</summary>
    public IEnumerable<OndaStickyNote> Load() => RecordFolder.Load(FolderPath, "note", nameof(OndaStickyFolder), Read);

    static OndaStickyNote Read(string id, XElement x)
    {
        string At(string name) => (string?)x.Attribute(name) ?? "";
        return new OndaStickyNote
        {
            Id = id,
            RecordType = At("type"), RecordKey = At("key"), Field = At("field"), Label = At("label"), Author = At("author"),
            Text = x.Value.Replace("\r\n", "\n").Replace("\n", Environment.NewLine),
            CreatedAt = DateTime.Parse(At("created"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime(),
            Until = At("until") is { Length: > 0 } u ? DateTime.ParseExact(u, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        };
    }

    /// <inheritdoc />
    public void Save(OndaStickyNote note)
    {
        if (note == null) throw new ArgumentNullException(nameof(note));
        RecordFolder.Save(FolderPath, note.Id, new XElement("note",
            new XAttribute("type", StickyBook.Clean(note.RecordType)), new XAttribute("key", StickyBook.Clean(note.RecordKey)),
            new XAttribute("field", StickyBook.Clean(note.Field)), new XAttribute("label", StickyBook.Clean(note.Label)),
            new XAttribute("author", StickyBook.Clean(note.Author)),
            new XAttribute("created", note.CreatedAt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)),
            note.Until is { } u ? new XAttribute("until", u.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
            StickyBook.Clean(note.Text)));
    }

    /// <inheritdoc />
    public void Remove(OndaStickyNote note) => RecordFolder.Remove(FolderPath, (note ?? throw new ArgumentNullException(nameof(note))).Id);
}
