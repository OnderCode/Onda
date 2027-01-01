using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Onda;

/// <summary>Kayda bağlı küçük bilgileri (not, kaşe) ortak bir klasörde tutar: her biri ayrı XML dosyasıdır, iki kişi birbirini ezmez.</summary>
internal static class RecordFolder
{
    const long MaxFile = 64 * 1024;

    /// <summary>Klasördeki dosyaları okur; bozuk, büyük ya da o an yazılmakta olan dosya atlanır.</summary>
    // root: beklenen kök öğe, başka dosyalar atlanır; read: dosyanın adını (kimliğini) ve içeriğini nesneye çevirir
    public static List<T> Load<T>(string folder, string root, string owner, Func<string, XElement, T> read)
    {
        var list = new List<T>();
        if (!Directory.Exists(folder)) return list;
        foreach (var file in Directory.GetFiles(folder, "*.xml"))
        {
            try
            {
                if (new FileInfo(file).Length > MaxFile) continue;
                XElement? x;
                // klasöre başkası da yazabilir: dış varlık ve DTD kapalı
                using (var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                    x = XDocument.Load(r).Root;
                if (x != null && x.Name == root) list.Add(read(Path.GetFileNameWithoutExtension(file), x));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or FormatException or InvalidOperationException)
            {
                Trace.TraceWarning(owner + ": dosya okunamadı: " + Path.GetFileName(file) + ": " + ex.Message);
            }
        }
        return list;
    }

    public static void Save(string folder, string id, XElement x)
    {
        string file = FileOf(folder, id);
        Directory.CreateDirectory(folder);
        // yarım yazılmış dosyayı kimse okumasın: önce geçici dosya, sonra yer değiştirme
        string temp = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            x.Save(temp, SaveOptions.DisableFormatting);
            if (File.Exists(file)) File.Replace(temp, file, null); else File.Move(temp, file);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static void Remove(string folder, string id)
    {
        string file = FileOf(folder, id);
        if (File.Exists(file)) File.Delete(file);
    }

    public static string FullPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Yol boş.", nameof(path));
        return Path.GetFullPath(path);
    }

    static string FileOf(string folder, string id)
    {
        // kimlik dosya adı olur: klasörün dışına çıkamamalı
        if (string.IsNullOrEmpty(id) || id.Length > 64 || !id.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))
            throw new ArgumentException("Kimlik yalnız İngilizce harf, rakam ve tire içerebilir.", nameof(id));
        return Path.Combine(folder, id + ".xml");
    }
}
