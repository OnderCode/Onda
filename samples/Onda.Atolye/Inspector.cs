using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Onda.Atolye;

/// <summary>
/// Sağdaki özellik paneli: bileşenin özelliklerini türüne uygun Onda düzenleyicileriyle gösterir,
/// değişiklik anında bileşene uygulanır ve <see cref="Changes"/>'a (kod sekmesi için) yazılır.
/// </summary>
sealed class Inspector : OndaPanel
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "\uE721", ShowClearButton = true, Placeholder = "Özellik ara…" };
    readonly OndaFormLayout _form = new() { Columns = 1, LabelPosition = OndaLabelPosition.Top };
    readonly OndaEmptyState _empty = new() { Icon = "\uE90F", Title = "Düzenlenecek özellik yok", Description = "Bu bileşen senaryolarla kullanılır." };
    object? _target;
    readonly Dictionary<string, object?> _initial = new();

    /// <summary>Kullanıcının değiştirdiği özellikler, sırasıyla (ad → yeni değer).</summary>
    public Dictionary<string, object?> Changes { get; } = new();
    public event EventHandler? Changed;

    public Inspector()
    {
        UseSurface = true;
        Padding = new Padding(16, 14, 16, 12);
        _search.Dock = DockStyle.Top;
        _form.Dock = DockStyle.Fill;   // OndaFormLayout kendisi kayar
        _empty.Dock = DockStyle.Fill;
        _empty.Visible = false;
        Controls.Add(_form);
        Controls.Add(_empty);
        Controls.Add(new OndaPanel { Dock = DockStyle.Top, Height = 10 });
        Controls.Add(_search);
        _search.TextChanged += (_, _) => Rebuild();
    }

    public void Show(Sample sample)
    {
        _target = sample.Target;
        Changes.Clear();
        _initial.Clear();
        _search.Text = "";
        Rebuild(sample.KeyProperties);
    }

    string[] _keys = Array.Empty<string>();

    void Rebuild(string[]? keys = null)
    {
        if (keys != null) _keys = keys;
        _form.SuspendLayout();
        _form.Clear();
        var props = _target == null ? new List<PropertyInfo>() : Editable(_target.GetType()).ToList();
        string q = _search.Text.Trim();
        if (q.Length > 0) props = props.Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || (XmlDocs.Property(p) ?? "").Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
        var key = props.Where(p => _keys.Contains(p.Name)).OrderBy(p => Array.IndexOf(_keys, p.Name)).ToList();
        if (key.Count > 0)
        {
            _form.AddGroup("Öne çıkanlar");
            foreach (var p in key) AddEditor(p);
            _form.EndGroup();
        }
        foreach (var g in props.Except(key).GroupBy(Category).OrderBy(g => g.Key == "Onda" ? 0 : 1).ThenBy(g => g.Key))
        {
            _form.AddGroup(g.Key == "Onda" ? "Onda" : g.Key);
            foreach (var p in g.OrderBy(p => p.Name)) AddEditor(p);
            _form.EndGroup();
        }
        _form.ResumeLayout();
        bool any = _form.Items.Any();
        _form.Visible = any;
        _empty.Visible = !any;
        _form.AutoScrollPosition = Point.Empty;
    }

    static string Category(PropertyInfo p) => p.GetCustomAttributes<CategoryAttribute>(true).FirstOrDefault()?.Category switch
    {
        null or "Onda" => "Onda",
        "Appearance" => "Görünüm",
        "Behavior" => "Davranış",
        "Layout" => "Yerleşim",
        "Data" => "Veri",
        var c => c,
    };

    static readonly HashSet<string> CommonControl = new() { "Text", "Enabled" };

    /// <summary>Düzenlenebilir özellikler: Onda türlerinde tanımlı, okunur-yazılır, tasarımcıda görünen, desteklenen türde.</summary>
    public static IEnumerable<PropertyInfo> Editable(Type t) =>
        t.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0 && p.SetMethod!.IsPublic
                && p.GetCustomAttributes<BrowsableAttribute>(true).All(b => b.Browsable)
                && (p.DeclaringType?.Namespace == "Onda" || CommonControl.Contains(p.Name))
                && Supported(p.PropertyType))
            .GroupBy(p => p.Name).Select(g => g.First());

    static bool Supported(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t == typeof(bool) || t == typeof(string) || t.IsEnum || t == typeof(Color) || t == typeof(int) || t == typeof(double) || t == typeof(float) || t == typeof(decimal);
    }

    void AddEditor(PropertyInfo p)
    {
        var target = _target!;
        object? value;
        try { value = p.GetValue(target); } catch { return; }
        if (!_initial.ContainsKey(p.Name)) _initial[p.Name] = value;
        var type = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        Control editor;
        if (type == typeof(bool))
        {
            var sw = new OndaSwitch { Checked = value is true, Text = value is true ? "Açık" : "Kapalı", Width = 200 };
            sw.CheckedChanged += (_, _) => { sw.Text = sw.Checked ? "Açık" : "Kapalı"; Set(p, sw.Checked); };
            editor = sw;
        }
        else if (type.IsEnum)
        {
            var cb = new OndaComboBox { DataSource = Enum.GetValues(type), SelectedItem = value };
            cb.SelectedValueChanged += (_, _) => { if (cb.SelectedItem != null) Set(p, cb.SelectedItem); };
            editor = cb;
        }
        else if (type == typeof(Color))
        {
            var cp = new OndaColorPicker { Value = value is Color col ? col : Color.Empty };
            cp.ValueChanged += (_, _) => Set(p, cp.Value);
            editor = cp;
        }
        else if (type == typeof(string))
        {
            var tb = new OndaTextBox { Text = value as string ?? "" };
            tb.TextChanged += (_, _) => Set(p, tb.Text);
            editor = tb;
        }
        else
        {
            bool integer = type == typeof(int);
            var nu = new OndaNumericUpDown
            {
                Minimum = integer ? -100000 : -1000000,
                Maximum = integer ? 100000 : 1000000,
                DecimalPlaces = integer ? 0 : 2,
                Increment = integer ? 1 : 0.1m,
                AllowEmpty = p.PropertyType != type,
                Value = value == null ? null : Convert.ToDecimal(value, CultureInfo.InvariantCulture),
            };
            nu.ValueChanged += (_, _) =>
            {
                if (nu.Value is not { } v) { if (p.PropertyType != type) Set(p, null); return; }
                Set(p, Convert.ChangeType(v, type, CultureInfo.InvariantCulture));
            };
            editor = nu;
        }
        _form.AddField(p.Name, editor, hint: XmlDocs.Property(p));
    }

    void Set(PropertyInfo p, object? value)
    {
        try
        {
            p.SetValue(_target, value);
            if (Equals(_initial.GetValueOrDefault(p.Name), value)) Changes.Remove(p.Name);
            else Changes[p.Name] = value;
            (_target as Control)?.Invalidate();
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (TargetInvocationException ex) { OndaToast.Error(ex.InnerException?.Message ?? ex.Message, p.Name); }
        catch (ArgumentException ex) { OndaToast.Error(ex.Message, p.Name); }
    }

    /// <summary>Değeri C# kaynağı olarak yazar.</summary>
    public static string Literal(object? v) => v switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n") + "\"",
        Enum e => string.Join(" | ", e.ToString().Split(", ").Select(x => e.GetType().Name + "." + x)),
        Color c when c.IsNamedColor => "Color." + c.Name,
        Color c => c.A == 255 ? $"Color.FromArgb({c.R}, {c.G}, {c.B})" : $"Color.FromArgb({c.A}, {c.R}, {c.G}, {c.B})",
        decimal d => d.ToString(CultureInfo.InvariantCulture) + "m",
        float f => f.ToString(CultureInfo.InvariantCulture) + "f",
        double d => d.ToString(CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };
}

/// <summary>Bileşenin bütün Onda olaylarını dinler, her tetiklenişi listeye yazar.</summary>
sealed class EventWatcher : IDisposable
{
    readonly List<(object Target, EventInfo Event, Delegate Handler)> _subs = new();
    readonly Action<string, string> _log;

    public EventWatcher(object target, Action<string, string> log)
    {
        _log = log;
        foreach (var e in target.GetType().GetEvents(BindingFlags.Instance | BindingFlags.Public))
        {
            if (e.DeclaringType?.Namespace != "Onda" && e.Name is not ("Click" or "TextChanged")) continue;
            var invoke = e.EventHandlerType?.GetMethod("Invoke");
            var ps = invoke?.GetParameters();
            if (ps is not { Length: 2 } || invoke!.ReturnType != typeof(void)) continue;
            var sink = new Sink(e.Name, this);
            var m = typeof(Sink).GetMethod(nameof(Sink.On))!.MakeGenericMethod(ps[1].ParameterType);
            try
            {
                var d = Delegate.CreateDelegate(e.EventHandlerType!, sink, m);
                e.AddEventHandler(target, d);
                _subs.Add((target, e, d));
            }
            catch (ArgumentException) { }
        }
    }

    sealed class Sink
    {
        readonly string _name; readonly EventWatcher _w;
        public Sink(string name, EventWatcher w) { _name = name; _w = w; }
        public void On<TArgs>(object? sender, TArgs e) => _w._log(_name, Describe(e));
    }

    static string Describe(object? e)
    {
        if (e == null || e.GetType() == typeof(EventArgs)) return "";
        var sb = new StringBuilder();
        foreach (var p in e.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (p.GetIndexParameters().Length > 0 || p.DeclaringType == typeof(EventArgs)) continue;
            object? v;
            try { v = p.GetValue(e); } catch { continue; }
            string s = v switch
            {
                null => "null",
                string str => "\"" + (str.Length > 40 ? str.Substring(0, 40) + "…" : str) + "\"",
                System.Collections.ICollection c => $"{c.Count} öğe",
                _ => Text(v),
            };
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(p.Name).Append(": ").Append(s);
        }
        return sb.ToString();
    }

    // Onda nesnelerinde Text/Title/Name varsa onu yaz (ToString tür adını döner)
    static string Text(object v)
    {
        var t = v.GetType();
        if (v is DateTime dt) return dt.ToString("g");
        if (t.IsPrimitive || t.IsEnum || v is decimal or TimeSpan or Color) return Convert.ToString(v, CultureInfo.CurrentCulture) ?? "";
        foreach (var n in new[] { "Text", "Title", "Name", "Caption" })
            if (t.GetProperty(n)?.GetValue(v) is string s && s.Length > 0) return t.Name + " \"" + s + "\"";
        var str = v.ToString() ?? "";
        return str.Length > 50 ? str.Substring(0, 50) + "…" : str;
    }

    public void Dispose()
    {
        foreach (var (t, e, d) in _subs) try { e.RemoveEventHandler(t, d); } catch { }
        _subs.Clear();
    }
}
