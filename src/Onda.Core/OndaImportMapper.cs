using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace Onda;

/// <summary>İçe aktarma sırasında bir satırdaki bir hücre için bulunan hata.</summary>
public sealed class OndaImportError
{
    /// <summary>Hatayı oluşturur.</summary>
    public OndaImportError(int row, string column, string message)
    {
        Row = row; Column = column ?? ""; Message = message ?? "";
    }

    /// <summary>Dosyadaki satır numarası: başlık satırı 1, ilk veri satırı 2 (Excel/CSV'de görünen numara).</summary>
    public int Row { get; }

    /// <summary>Hatalı sütunun başlığı.</summary>
    public string Column { get; }

    /// <summary>Kullanıcıya gösterilebilir açıklama.</summary>
    public string Message { get; }

    /// <inheritdoc />
    public override string ToString() => string.Format(CultureInfo.CurrentCulture, OndaStrings.Current.ImportErrorLineFormat, Row, Column, Message);
}

/// <summary>Eşleştirilebilen bir hedef özellik.</summary>
public sealed class OndaImportProperty
{
    internal OndaImportProperty(PropertyInfo info, string caption, bool required)
    {
        Info = info; Caption = caption; Required = required;
    }

    internal PropertyInfo Info { get; }

    /// <summary>Özellik adı (eşleştirmede kullanılan anahtar).</summary>
    public string Name => Info.Name;

    /// <summary>Kullanıcıya gösterilen ad ([Display(Name)] ya da [DisplayName], yoksa özellik adı).</summary>
    public string Caption { get; }

    /// <summary>Özelliğin türü.</summary>
    public Type Type => Info.PropertyType;

    /// <summary>[Required] ile işaretli mi (boş değer hata olur)?</summary>
    public bool Required { get; set; }
}

/// <summary>Eşleştirme sonucu: aktarılabilen kayıtlar ve hatalar.</summary>
public sealed class OndaImportResult<T>
{
    internal OndaImportResult(List<T> items, List<int> rows, List<OndaImportError> errors)
    {
        Items = items; ItemRows = rows; Errors = errors;
    }

    /// <summary>Hatasız satırlardan üretilen kayıtlar.</summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary><see cref="Items"/> ile aynı sırada, kaydın geldiği dosya satırı numaraları (başlık = 1).</summary>
    public IReadOnlyList<int> ItemRows { get; }

    /// <summary>Hatalar (satır, sütun, ileti). Hatalı satırlar <see cref="Items"/> içine girmez.</summary>
    public IReadOnlyList<OndaImportError> Errors { get; }

    /// <summary>Hatası olan satır numaraları (başlık = 1).</summary>
    public ISet<int> ErrorRows
    {
        get
        {
            var set = new HashSet<int>();
            foreach (var e in Errors) set.Add(e.Row);
            return set;
        }
    }
}

/// <summary>
/// Tablo başlıklarını <typeparamref name="T"/> özelliklerine eşler ve satırları nesneye çevirir.
/// Eşleştirme özellik adı, [Display(Name)] ya da [DisplayName] ile yapılır; Türkçe harf, boşluk ve işaret duyarsızdır
/// ("Ürün Adı" → <c>UrunAdi</c>). Değerler özelliğin türüne çevrilir (sayı "1.234,56" / "1,234.56", tarih, evet/hayır, enum…).
/// </summary>
public sealed class OndaImportMapper<T> where T : new()
{
    readonly List<OndaImportProperty> _props = new();
    readonly Dictionary<string, List<Func<object?, string?>>> _rules = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Hedef özellikleri ([Browsable(false)] ve yazılamayanlar hariç) çıkarır.</summary>
    public OndaImportMapper()
    {
        foreach (var p in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!p.CanWrite || p.GetIndexParameters().Length > 0 || p.GetSetMethod() == null) continue;
            if (!IsSupported(p.PropertyType)) continue;
            string? caption = null; bool required = false, hidden = false;
            foreach (var a in p.GetCustomAttributes(true))
            {
                var an = a.GetType().Name;
                if (a is BrowsableAttribute b && !b.Browsable) hidden = true;
                else if (an == "DisplayAttribute") caption ??= (a.GetType().GetMethod("GetName")?.Invoke(a, null) as string) ?? (a.GetType().GetProperty("Name")?.GetValue(a, null) as string);
                else if (a is DisplayNameAttribute dn && !string.IsNullOrEmpty(dn.DisplayName)) caption ??= dn.DisplayName;
                else if (an == "RequiredAttribute") required = true;
            }
            if (hidden) continue;
            _props.Add(new OndaImportProperty(p, string.IsNullOrWhiteSpace(caption) ? p.Name : caption!, required));
        }
    }

    static bool IsSupported(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t == typeof(string) || t.IsPrimitive || t.IsEnum || t == typeof(decimal) || t == typeof(DateTime) ||
               t == typeof(DateTimeOffset) || t == typeof(TimeSpan) || t == typeof(Guid);
    }

    /// <summary>Sayı ve tarih çevirisinde belirsiz durumlar için kullanılan kültür (varsayılan tr-TR).</summary>
    public CultureInfo Culture { get; set; } = OndaFormat.Tr;

    /// <summary>Eşleştirilebilen hedef özellikler.</summary>
    public IReadOnlyList<OndaImportProperty> Properties => _props;

    /// <summary>Özelliği zorunlu yapar (boş hücre hata olur).</summary>
    public OndaImportMapper<T> Require(string property)
    {
        Find(property).Required = true;
        return this;
    }

    /// <summary>
    /// Özellik için doğrulama kuralı ekler. <paramref name="isValid"/> hücrenin metnini alır; <c>OndaRules.Tckn</c>, <c>OndaRules.Email</c>
    /// gibi yöntemler doğrudan verilebilir. Boş hücreler denetlenmez.
    /// </summary>
    public OndaImportMapper<T> Validate(string property, Func<string?, bool> isValid, string? message = null)
    {
        if (isValid == null) throw new ArgumentNullException(nameof(isValid));
        return Check(property, v => isValid(OndaTable.CellText(v).Trim()) ? null : (message ?? OndaStrings.Current.ImportInvalid));
    }

    /// <summary>Özellik için çevrilmiş değeri denetleyen kural ekler: hata iletisini döndürür, geçerliyse null.</summary>
    public OndaImportMapper<T> Check(string property, Func<object?, string?> check)
    {
        if (check == null) throw new ArgumentNullException(nameof(check));
        var p = Find(property);
        if (!_rules.TryGetValue(p.Name, out var list)) _rules[p.Name] = list = new List<Func<object?, string?>>();
        list.Add(check);
        return this;
    }

    OndaImportProperty Find(string name)
    {
        foreach (var p in _props) if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
        throw new ArgumentException("Özellik bulunamadı: " + name, nameof(name));
    }

    static string Key(string? s)
    {
        var f = OndaText.Fold(s);
        var a = new char[f.Length];
        int n = 0;
        foreach (var c in f) if (char.IsLetterOrDigit(c)) a[n++] = c;
        return new string(a, 0, n);
    }

    /// <summary>
    /// Her başlık için özellik adını önerir (eşleşme yoksa null). Bir özellik en çok bir başlığa verilir (soldaki kazanır).
    /// Önce özellik adı, sonra görünen ad karşılaştırılır.
    /// </summary>
    public string?[] AutoMap(IReadOnlyList<string> headers)
    {
        if (headers == null) throw new ArgumentNullException(nameof(headers));
        var result = new string?[headers.Count];
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < headers.Count; i++)
            {
                if (result[i] != null) continue;
                var k = Key(headers[i]);
                if (k.Length == 0) continue;
                foreach (var p in _props)
                {
                    if (used.Contains(p.Name)) continue;
                    if (Key(pass == 0 ? p.Name : p.Caption) == k) { result[i] = p.Name; used.Add(p.Name); break; }
                }
            }
        return result;
    }

    /// <summary>
    /// Satırları nesnelere çevirir. <paramref name="mapping"/>: her sütun için özellik adı (null/boş = atla);
    /// verilmezse <see cref="AutoMap"/> kullanılır. Hatası olan satır atlanır ve hatalar listelenir.
    /// </summary>
    public OndaImportResult<T> Map(OndaTable table, IReadOnlyList<string?>? mapping = null)
    {
        if (table == null) throw new ArgumentNullException(nameof(table));
        mapping ??= AutoMap(table.Headers);
        var s = OndaStrings.Current;

        // sütun → özellik
        var targets = new OndaImportProperty?[table.ColumnCount];
        for (int i = 0; i < targets.Length && i < mapping.Count; i++)
        {
            var name = mapping[i];
            if (string.IsNullOrEmpty(name)) continue;
            targets[i] = Find(name!);
        }

        var items = new List<T>();
        var rowNos = new List<int>();
        var errors = new List<OndaImportError>();

        for (int r = 0; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];
            int rowNo = r + 2;
            var item = new T();
            bool bad = false;
            for (int c = 0; c < targets.Length; c++)
            {
                var p = targets[c];
                if (p == null) continue;
                object? raw = c < row.Length ? row[c] : null;
                string header = table.Headers[c];

                if (OndaImportConvert.IsEmpty(raw))
                {
                    if (p.Required) { errors.Add(new OndaImportError(rowNo, header, s.ImportRequired)); bad = true; }
                    continue;
                }
                if (!OndaImportConvert.TryConvert(raw, p.Type, Culture, out var value))
                {
                    errors.Add(new OndaImportError(rowNo, header, string.Format(CultureInfo.CurrentCulture, s.ImportBadValueFormat, OndaTable.CellText(raw), TypeName(p.Type))));
                    bad = true;
                    continue;
                }
                if (_rules.TryGetValue(p.Name, out var rules))
                    foreach (var rule in rules)
                    {
                        var msg = rule(value);
                        if (msg != null) { errors.Add(new OndaImportError(rowNo, header, msg)); bad = true; break; }
                    }
                if (value != null) p.Info.SetValue(item, value);
            }
            if (bad) continue;
            items.Add(item);
            rowNos.Add(rowNo);
        }
        return new OndaImportResult<T>(items, rowNos, errors);
    }

    /// <summary>Hedef türün kullanıcıya gösterilen adı ("tam sayı", "tarih"…).</summary>
    public static string TypeName(Type type)
    {
        var s = OndaStrings.Current;
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(string)) return s.ImportTypeText;
        if (t == typeof(bool)) return s.ImportTypeBool;
        if (t == typeof(DateTime) || t == typeof(DateTimeOffset)) return s.ImportTypeDate;
        if (t == typeof(decimal) || t == typeof(double) || t == typeof(float)) return s.ImportTypeNumber;
        if (t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) || t == typeof(sbyte) || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort)) return s.ImportTypeInteger;
        return s.ImportTypeOther;
    }
}
