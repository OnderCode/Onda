// Demo'nun İngilizcesi: derlemeden önce kaynaklar obj klasörüne kopyalanır, kopyadaki metinler en.txt'den çevrilir.
// Demo'nun kendisi böylece sade bir örnek olarak kalır; iki dil aynı exe'de, ayrı ad alanlarında durur.
// MSBuild bu dosyayı derleme sırasında görev olarak derler (Onda.Demo.csproj), Demo'nun kendisine girmez.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

public class CeviriGorevi : Task
{
    [Required] public ITaskItem[] Kaynaklar { get; set; }
    /// <summary>
    /// Satır başına "kaynak SEKME çeviri"; ikisi de tırnaklarıyla birlikte C# metni. Satır sonu ⏎ ile yazılır.
    /// "Dosya.cs|metin" yalnız o dosyadaki metni, "Dosya.cs>ad" o dosyadaki bir adı ya da yorumu çevirir.
    /// </summary>
    [Required] public string Sozluk { get; set; }
    [Required] public string Hedef { get; set; }

    public override bool Execute()
    {
        var sozluk = new Dictionary<string, string>();
        foreach (var satir in File.ReadAllLines(Sozluk, Encoding.UTF8))
        {
            if (satir.Length == 0 || satir[0] == '#') continue;
            int t = satir.IndexOf('\t');
            if (t < 0) { sozluk[satir] = satir; continue; } // çevrilmeyen özel ad
            sozluk[satir.Substring(0, t).Replace("⏎", "\n")] = satir.Substring(t + 1).Replace("⏎", "\n");
        }
        var eksik = new SortedSet<string>(StringComparer.Ordinal);
        var kullanilan = new HashSet<string>();
        foreach (var k in Kaynaklar)
        {
            string yol = k.GetMetadata("FullPath"), goreli = k.ItemSpec.Replace('\\', '/');
            string ana = File.ReadAllText(yol, Encoding.UTF8).Replace("\r\n", "\n");
            var cikti = new StringBuilder();
            string dosya = Path.GetFileName(yol) + ">";
            var adlar = sozluk.Where(s => s.Key.StartsWith(dosya, StringComparison.Ordinal)).ToList();
            foreach (var parca in Parcala(ana))
            {
                if (!parca.Value)
                {
                    string kod = parca.Key.Replace("namespace Onda.Demo", "namespace Onda.Demo.En").Replace("using Onda.Demo.Pages", "using Onda.Demo.En.Pages");
                    foreach (var ad in adlar)
                    {
                        string yeniKod = Regex.Replace(kod, @"(?<!\w)" + Regex.Escape(ad.Key.Substring(dosya.Length)) + @"(?!\w)", ad.Value);
                        if (yeniKod != kod) kullanilan.Add(ad.Key);
                        kod = yeniKod;
                    }
                    cikti.Append(kod); continue;
                }
                string ceviri;
                // Yalnız bir dosyada farklı çevrilecek metin: "Dosya.cs|metin"
                string yerel = Path.GetFileName(yol) + "|" + parca.Key;
                if (sozluk.TryGetValue(yerel, out ceviri)) { kullanilan.Add(yerel); cikti.Append(ceviri); }
                else if (sozluk.TryGetValue(parca.Key, out ceviri)) { kullanilan.Add(parca.Key); cikti.Append(ceviri); }
                else { cikti.Append(parca.Key); eksik.Add(Path.GetFileName(yol) + "\t" + parca.Key.Replace("\n", "⏎")); }
            }
            string hedef = Path.Combine(Hedef, goreli);
            Directory.CreateDirectory(Path.GetDirectoryName(hedef));
            string yeni = cikti.ToString();
            if (!File.Exists(hedef) || File.ReadAllText(hedef) != yeni) File.WriteAllText(hedef, yeni, new UTF8Encoding(true));
        }
        File.WriteAllLines(Path.Combine(Hedef, "cevrilmeyen.txt"), eksik);
        foreach (var e in eksik.Where(e => e.IndexOfAny("çğıöşüÇĞİÖŞÜ".ToCharArray()) >= 0))
            Log.LogMessage(MessageImportance.High, "Demo İngilizcesi eksik: " + e);
        foreach (var s in sozluk.Keys.Where(s => !kullanilan.Contains(s)))
            Log.LogMessage(MessageImportance.High, "Demo İngilizcesinde kullanılmayan satır: " + s.Replace("\n", "⏎"));
        return !Log.HasLoggedErrors;
    }

    /// <summary>Kaynağı kod ve metin (true) parçalarına ayırır. İç içe metinler dıştaki $"…" ile tek parçadır.</summary>
    public static IEnumerable<KeyValuePair<string, bool>> Parcala(string s)
    {
        int bas = 0, i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { int n = s.IndexOf('\n', i); i = n < 0 ? s.Length : n; continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') { i = s.IndexOf("*/", i + 2, StringComparison.Ordinal) + 2; continue; }
            if (c == '\'') { i += s[i + 1] == '\\' ? 3 : 2; while (s[i] != '\'') i++; i++; continue; }
            int son = MetinSonu(s, i);
            if (son < 0) { i++; continue; }
            if (i > bas) yield return new KeyValuePair<string, bool>(s.Substring(bas, i - bas), false);
            yield return new KeyValuePair<string, bool>(s.Substring(i, son - i), true);
            bas = i = son;
        }
        if (bas < s.Length) yield return new KeyValuePair<string, bool>(s.Substring(bas), false);
    }

    /// <summary><paramref name="i"/> konumunda metin başlıyorsa bittiği yer, yoksa -1.</summary>
    static int MetinSonu(string s, int i)
    {
        int j = i, dolar = 0; bool at = false;
        while (j < s.Length && (s[j] == '$' || s[j] == '@')) { if (s[j] == '$') dolar++; else at = true; j++; }
        if (j >= s.Length || s[j] != '"') return -1;
        int tirnak = 0;
        while (j + tirnak < s.Length && s[j + tirnak] == '"') tirnak++;
        if (tirnak >= 3 && !at) // ham metin
            return s.IndexOf(new string('"', tirnak), j + tirnak, StringComparison.Ordinal) + tirnak;
        j++;
        while (true)
        {
            char c = s[j];
            if (c == '"') { if (at && j + 1 < s.Length && s[j + 1] == '"') { j += 2; continue; } return j + 1; }
            if (c == '\\' && !at) { j += 2; continue; }
            if (dolar > 0 && c == '{')
            {
                if (s[j + 1] == '{') { j += 2; continue; }
                int derin = 1; j++;
                while (derin > 0)
                {
                    int ic = MetinSonu(s, j);
                    if (ic > 0) { j = ic; continue; }
                    if (s[j] == '\'') { j += s[j + 1] == '\\' ? 3 : 2; while (s[j] != '\'') j++; j++; continue; }
                    if (s[j] == '{') derin++; else if (s[j] == '}') derin--;
                    j++;
                }
                continue;
            }
            j++;
        }
    }
}
