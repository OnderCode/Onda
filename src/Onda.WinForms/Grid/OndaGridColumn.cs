using System.ComponentModel;

namespace Onda;

/// <summary>OndaGrid kolonunun veri türü; gösterim ve hizayı belirler.</summary>
public enum OndaColumnKind
{
    /// <summary>Düz metin.</summary>
    Text,
    /// <summary>Sayı: sağa yaslı, binlik ayraçlı.</summary>
    Number,
    /// <summary>Tutar: sağa yaslı, iki ondalık ve para birimi simgesi.</summary>
    Money,
    /// <summary>Tarih (saat varsa saatiyle).</summary>
    Date,
    /// <summary>Onay kutusu (bool); ortalı, tek tıkla değişir.</summary>
    Check,
    /// <summary>Renkli rozet olarak çizilen metin.</summary>
    Badge,
    /// <summary>İlerleme çubuğu (değer 0 ile ProgressMax arasında).</summary>
    Progress,
}

/// <summary>OndaGrid kolonu.</summary>
public sealed class OndaGridColumn
{
    public OndaGridColumn() { }

    public OndaGridColumn(string field, string caption, int width = 120, OndaColumnKind kind = OndaColumnKind.Text)
    {
        Field = field; Caption = caption; Width = width; Kind = kind;
    }

    /// <summary>Bağlanan özellik/kolon adı. Boşsa satırın kendisi (string listeleri için).</summary>
    public string Field { get; set; } = "";
    /// <summary>Kolon başlığında görünen yazı.</summary>
    public string Caption { get; set; } = "";
    /// <summary>Kolon genişliği (piksel).</summary>
    public int Width { get; set; } = 120;
    /// <summary>Kolonun sürüklenerek daraltılabileceği en küçük genişlik (piksel).</summary>
    public int MinWidth { get; set; } = 48;
    /// <summary>Kolon, grid genişledikçe artan alanı doldurur (birden çok Fill kolonu eşit paylaşır). Width bu durumda en küçük genişliktir.</summary>
    public bool Fill { get; set; }
    /// <summary>Kolonun veri türü; gösterimi ve hizayı belirler.</summary>
    public OndaColumnKind Kind { get; set; }
    /// <summary>.NET biçim dizesi. Örn: "N2", "dd.MM.yyyy", "P0".</summary>
    public string? Format { get; set; }
    /// <summary>Hücre yazısının hizası; boşsa kolon türüne göre belirlenir (sayılar sağa, onay kutusu ortaya).</summary>
    public HorizontalAlignment? Align { get; set; }
    /// <summary>Kolon görünür mü.</summary>
    public bool Visible { get; set; } = true;
    /// <summary>Alt satırda toplamı göster (sayısal kolonlar).</summary>
    public bool ShowTotal { get; set; }
    /// <summary>Başlığa tıklayınca kolona göre sıralanabilir.</summary>
    public bool Sortable { get; set; } = true;
    /// <summary>Kolonun filtre satırında filtre yazılabilir.</summary>
    public bool Filterable { get; set; } = true;
    /// <summary>Grid düzenlenebilirken (AllowEdit) bu kolon kilitli kalsın.</summary>
    public bool ReadOnly { get; set; }
    /// <summary>Filtre satırındaki metin. Sayısal kolonlarda &gt;1000, &lt;=50, =0 gibi ifadeler de çalışır.</summary>
    public string FilterText { get; set; } = "";
    /// <summary>Badge kolonunda değere göre renk.</summary>
    public Func<object?, Color>? BadgeColor { get; set; }
    /// <summary>Progress kolonunda en büyük değer (varsayılan 100).</summary>
    public double ProgressMax { get; set; } = 100;
    /// <summary>Progress kolonunda orana (0..1) göre renk.</summary>
    public Func<double, Color>? ProgressColor { get; set; }
    /// <summary>Hücre metnini tamamen özelleştirmek için.</summary>
    public Func<object?, string>? Formatter { get; set; }

    internal PropertyDescriptor? Prop;

    internal HorizontalAlignment EffectiveAlign => Align ?? Kind switch
    {
        OndaColumnKind.Number or OndaColumnKind.Money => HorizontalAlignment.Right,
        OndaColumnKind.Check => HorizontalAlignment.Center,
        _ => HorizontalAlignment.Left,
    };

    internal bool IsNumeric => Kind is OndaColumnKind.Number or OndaColumnKind.Money or OndaColumnKind.Progress;
}

public sealed class OndaRowEventArgs(object item, int index) : EventArgs
{
    public object Item { get; } = item;
    public int Index { get; } = index;
}
