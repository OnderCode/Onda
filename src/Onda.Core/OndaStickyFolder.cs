using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Onda;

/// <summary>
/// Notları bir klasörde saklar; her not ayrı dosyadır. Klasör ağda paylaşılırsa notları herkes görür, iki kişi aynı anda yazınca
/// birbirini ezmez.
/// </summary>
public sealed class OndaStickyFolder : IOndaStickyStore
{
    const long MaxFile = 64 * 1024;

    /// <param name="path">Klasör; yoksa ilk notta oluşturulur.</param>
    public OndaStickyFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Yol boş.", nameof(path));
        FolderPath = Path.GetFullPath(path);
    }

    /// <summary>Notların durduğu klasör.</summary>
    public string FolderPath { get; }

    /// <summary>Klasördeki notları okur; bozuk ya da o an yazılmakta olan dosya atlanır.</summary>
    public IEnumerable<OndaStickyNote> Load()
    {
        var notes = new List<OndaStickyNote>();
        if (!Directory.Exists(FolderPath)) return notes;
        foreach (var file in Directory.GetFiles(FolderPath, "*.xml"))
        {
            try { if (Read(file) is { } n) notes.Add(n); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or FormatException or InvalidOperationException)
            {
                Trace.TraceWarning("OndaStickyFolder: not okunamadı: " + Path.GetFileName(file) + ": " + ex.Message);
            }
        }
        return notes;
    }

    static OndaStickyNote? Read(string file)
    {
        if (new FileInfo(file).Length > MaxFile) return null;
        XElement? x;
        // klasöre başkası da yazabilir: dış varlık ve DTD kapalı
        using (var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            x = XDocument.Load(r).Root;
        if (x == null || x.Name != "note") return null;
        string At(string name) => (string?)x.Attribute(name) ?? "";
        return new OndaStickyNote
        {
            Id = Path.GetFileNameWithoutExtension(file),
            RecordType = At("type"), RecordKey = At("key"), Field = At("field"), Label = At("label"), Author = At("author"),
            Text = x.Value.Replace("\r\n", "\n").Replace("\n", Environment.NewLine),
            CreatedAt = DateTime.Parse(At("created"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime(),
            Until = At("until") is { Length: > 0 } u ? DateTime.ParseExact(u, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        };
    }

    /// <inheritdoc />
    public void Save(OndaStickyNote note)
    {
        string file = FileOf(note);
        Directory.CreateDirectory(FolderPath);
        var x = new XElement("note",
            new XAttribute("type", StickyBook.Clean(note.RecordType)), new XAttribute("key", StickyBook.Clean(note.RecordKey)),
            new XAttribute("field", StickyBook.Clean(note.Field)), new XAttribute("label", StickyBook.Clean(note.Label)),
            new XAttribute("author", StickyBook.Clean(note.Author)),
            new XAttribute("created", note.CreatedAt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)),
            note.Until is { } u ? new XAttribute("until", u.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
            StickyBook.Clean(note.Text));
        // yarım yazılmış dosyayı kimse okumasın: önce geçici dosya, sonra yer değiştirme
        string temp = Path.Combine(FolderPath, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            x.Save(temp, SaveOptions.DisableFormatting);
            if (File.Exists(file)) File.Replace(temp, file, null); else File.Move(temp, file);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    /// <inheritdoc />
    public void Remove(OndaStickyNote note)
    {
        string file = FileOf(note);
        if (File.Exists(file)) File.Delete(file);
    }

    string FileOf(OndaStickyNote note)
    {
        if (note == null) throw new ArgumentNullException(nameof(note));
        // kimlik dosya adı olur: klasörün dışına çıkamamalı
        if (string.IsNullOrEmpty(note.Id) || note.Id.Length > 64 || !note.Id.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))
            throw new ArgumentException("Not kimliği yalnız İngilizce harf, rakam ve tire içerebilir.", nameof(note));
        return Path.Combine(FolderPath, note.Id + ".xml");
    }
}
