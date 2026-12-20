using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace Onda;

/// <summary>
/// Uygulama ayar deposu: <c>%LOCALAPPDATA%\&lt;Uygulama&gt;\onda-settings.json</c> dosyasında anahtar/değer saklar.
/// Değerler metin, tam sayı, ondalıklı sayı, mantıksal ya da JSON nesnesi (<see cref="IDictionary{TKey,TValue}"/>) olabilir.
/// Yazma atomiktir (geçici dosya + değiştirme); bozuk dosya sessizce sıfırlanır (eski içerik <c>.bak</c> olarak saklanır ve Trace'e yazılır).
/// Her yöntem iş parçacığı güvenlidir; yazma hataları yok sayılır (ayar kaybı uygulamayı düşürmez).
/// </summary>
public sealed class OndaSettingsStore
{
    static readonly object Gate = new();
    static readonly Dictionary<string, OndaSettingsStore> Files = new(StringComparer.OrdinalIgnoreCase);
    static OndaSettingsStore? _default;

    readonly object _lock = new();
    Dictionary<string, object?>? _data;

    OndaSettingsStore(string path) => Path = path;

    /// <summary>Uygulama adına göre depoyu verir (aynı ada aynı örnek).</summary>
    public static OndaSettingsStore ForApp(string appName) => ForFile(PathFor(appName));

    /// <summary>Verilen dosya yoluna göre depoyu verir (aynı yola aynı örnek; testler için).</summary>
    public static OndaSettingsStore ForFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Yol boş.", nameof(path));
        var full = System.IO.Path.GetFullPath(path);
        lock (Gate)
        {
            if (!Files.TryGetValue(full, out var s)) Files[full] = s = new OndaSettingsStore(full);
            return s;
        }
    }

    /// <summary>
    /// Varsayılan depo: atanmadıysa çalışan uygulamanın adından (giriş derlemesi) üretilir.
    /// <c>OndaPersist</c> başka depo verilmezse bunu kullanır.
    /// </summary>
    public static OndaSettingsStore Default
    {
        get
        {
            lock (Gate) return _default ??= ForApp(DefaultAppName());
        }
        set { lock (Gate) _default = value; }
    }

    static string DefaultAppName()
    {
        try
        {
            var n = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name;
            if (!string.IsNullOrWhiteSpace(n)) return n!;
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException) { }
        return "Onda";
    }

    static string PathFor(string appName)
    {
        if (string.IsNullOrWhiteSpace(appName)) throw new ArgumentException("Uygulama adı boş.", nameof(appName));
        var safe = appName;
        foreach (var c in System.IO.Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
        return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), safe, "onda-settings.json");
    }

    /// <summary>Ayar dosyasının tam yolu.</summary>
    public string Path { get; }

    /// <summary>Herhangi bir ayar değişince (yazıldıktan sonra); anahtar adını verir.</summary>
    public event EventHandler<string>? Changed;

    // ---------------- Okuma ----------------

    /// <summary>Anahtar kayıtlı mı?</summary>
    public bool Contains(string key) { lock (_lock) return Load().ContainsKey(key); }

    /// <summary>Metin değeri; yoksa ya da başka türdeyse <paramref name="fallback"/>.</summary>
    public string? GetString(string key, string? fallback = null)
    {
        lock (_lock)
            return Load().TryGetValue(key, out var v) && v is string s ? s : fallback;
    }

    /// <summary>Tam sayı değeri; yoksa ya da sayı değilse <paramref name="fallback"/>.</summary>
    public int GetInt(string key, int fallback = 0)
    {
        lock (_lock)
        {
            if (Load().TryGetValue(key, out var v))
            {
                if (v is double d && d >= int.MinValue && d <= int.MaxValue) return (int)Math.Round(d);
                if (v is string s && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) return i;
            }
            return fallback;
        }
    }

    /// <summary>Ondalıklı sayı değeri.</summary>
    public double GetDouble(string key, double fallback = 0)
    {
        lock (_lock)
        {
            if (Load().TryGetValue(key, out var v))
            {
                if (v is double d) return d;
                if (v is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double x)) return x;
            }
            return fallback;
        }
    }

    /// <summary>Mantıksal değer.</summary>
    public bool GetBool(string key, bool fallback = false)
    {
        lock (_lock)
        {
            if (Load().TryGetValue(key, out var v))
            {
                if (v is bool b) return b;
                if (v is string s && bool.TryParse(s, out bool x)) return x;
            }
            return fallback;
        }
    }

    /// <summary>JSON nesnesi değeri (kopya döner); yoksa ya da nesne değilse null.</summary>
    public IDictionary<string, object?>? GetObject(string key)
    {
        lock (_lock)
            return Load().TryGetValue(key, out var v) && v is Dictionary<string, object?> d ? Copy(d) : null;
    }

    /// <summary>Anahtarın değerini JSON metni olarak verir; yoksa null.</summary>
    public string? GetJson(string key)
    {
        lock (_lock)
        {
            if (!Load().TryGetValue(key, out var v)) return null;
            var sb = new StringBuilder();
            Write(sb, v);
            return sb.ToString();
        }
    }

    // ---------------- Yazma ----------------

    /// <summary>Metin değerini yazar (null: anahtarı siler).</summary>
    public void SetString(string key, string? value) => Set(key, value);

    /// <summary>Tam sayı değerini yazar.</summary>
    public void SetInt(string key, int value) => Set(key, (double)value);

    /// <summary>Ondalıklı sayı değerini yazar.</summary>
    public void SetDouble(string key, double value) => Set(key, value);

    /// <summary>Mantıksal değeri yazar.</summary>
    public void SetBool(string key, bool value) => Set(key, value);

    /// <summary>
    /// JSON nesnesini yazar. Değerler metin, sayı, bool, null, iç içe sözlük ya da liste olabilir; başka türler metne çevrilir.
    /// </summary>
    public void SetObject(string key, IDictionary<string, object?> value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        Set(key, Normalize(value));
    }

    /// <summary>Ham JSON metnini (nesne, dizi ya da değer) ayrıştırıp yazar. Geçersiz JSON'da false döner ve hiçbir şey değişmez.</summary>
    public bool SetJson(string key, string json)
    {
        if (json == null) throw new ArgumentNullException(nameof(json));
        var parsed = MiniJson.Parse(json);
        if (parsed == null && json.Trim() != "null") return false;
        Set(key, parsed);
        return true;
    }

    /// <summary>Anahtarı siler. Vardıysa true.</summary>
    public bool Remove(string key)
    {
        bool removed;
        lock (_lock)
        {
            var d = Load();
            removed = d.Remove(key);
            if (removed) Save(d);
        }
        if (removed) Changed?.Invoke(this, key);
        return removed;
    }

    /// <summary>Bütün ayarları siler (dosya da silinir).</summary>
    public void Clear()
    {
        lock (_lock)
        {
            _data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            try { if (File.Exists(Path)) File.Delete(Path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Trace.TraceWarning("Onda ayar dosyası silinemedi: " + ex.Message); }
        }
        Changed?.Invoke(this, "");
    }

    /// <summary>Bellekteki önbelleği atıp dosyayı yeniden okur (başka süreç değiştirdiyse).</summary>
    public void Reload() { lock (_lock) _data = null; }

    void Set(string key, object? value)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        lock (_lock)
        {
            var d = Load();
            if (value == null) d.Remove(key); else d[key] = value;
            Save(d);
        }
        Changed?.Invoke(this, key);
    }

    // ---------------- Dosya ----------------

    Dictionary<string, object?> Load()
    {
        if (_data != null) return _data;
        var data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(Path))
            {
                var text = File.ReadAllText(Path, Encoding.UTF8);
                if (text.Trim().Length > 0)
                {
                    if (MiniJson.Parse(text) is Dictionary<string, object?> root)
                        foreach (var kv in root) data[kv.Key] = kv.Value;
                    else Quarantine("geçerli bir JSON nesnesi değil");
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Onda ayar dosyası okunamadı: " + ex.Message);
        }
        return _data = data;
    }

    void Quarantine(string reason)
    {
        Trace.TraceWarning("Onda ayar dosyası bozuk (" + reason + "), sıfırlandı: " + Path);
        try { File.Copy(Path, Path + ".bak", true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    void Save(Dictionary<string, object?> data)
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            Write(sb, data);
            var tmp = Path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            try
            {
                if (File.Exists(Path)) File.Replace(tmp, Path, null);
                else File.Move(tmp, Path);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Onda ayar dosyası yazılamadı: " + ex.Message);
        }
    }

    // ---------------- JSON yazıcı ----------------

    static Dictionary<string, object?> Copy(Dictionary<string, object?> src)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in src) d[kv.Key] = kv.Value is Dictionary<string, object?> c ? Copy(c) : kv.Value;
        return d;
    }

    static object? Normalize(object? v)
    {
        switch (v)
        {
            case null: return null;
            case string or bool or double: return v;
            case int i: return (double)i;
            case long l: return (double)l;
            case float f: return (double)f;
            case decimal m: return (double)m;
            case short or byte or sbyte or ushort or uint or ulong: return Convert.ToDouble(v, CultureInfo.InvariantCulture);
            case IDictionary<string, object?> dict:
                {
                    var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (var kv in dict) d[kv.Key] = Normalize(kv.Value);
                    return d;
                }
            case IEnumerable e:
                {
                    var l = new List<object?>();
                    foreach (var x in e) l.Add(Normalize(x));
                    return l;
                }
            default: return Convert.ToString(v, CultureInfo.InvariantCulture);
        }
    }

    static void Write(StringBuilder sb, object? v, int indent = 0)
    {
        switch (v)
        {
            case null: sb.Append("null"); break;
            case bool b: sb.Append(b ? "true" : "false"); break;
            case string s: WriteString(sb, s); break;
            case double d:
                if (double.IsNaN(d) || double.IsInfinity(d)) sb.Append("null");
                else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                break;
            case Dictionary<string, object?> dict:
                {
                    if (dict.Count == 0) { sb.Append("{}"); break; }
                    sb.Append("{\n");
                    int n = 0;
                    foreach (var kv in dict)
                    {
                        sb.Append(' ', (indent + 1) * 2);
                        WriteString(sb, kv.Key);
                        sb.Append(": ");
                        Write(sb, kv.Value, indent + 1);
                        if (++n < dict.Count) sb.Append(',');
                        sb.Append('\n');
                    }
                    sb.Append(' ', indent * 2).Append('}');
                    break;
                }
            case List<object?> list:
                {
                    sb.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        Write(sb, list[i], indent + 1);
                    }
                    sb.Append(']');
                    break;
                }
            default: Write(sb, Normalize(v), indent); break;
        }
    }

    static void WriteString(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
    }
}
