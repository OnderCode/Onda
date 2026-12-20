using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace Onda;

/// <summary>
/// Sık kullanılan simgeler (Segoe Fluent Icons / Segoe MDL2 Assets karakterleri). <see cref="OndaButton.Icon"/> gibi
/// simge alan özelliklere verilir: <c>btnKaydet.Icon = OndaIcons.Save;</c>. Tasarımcıda bu özellikler adla seçilen bir listeyle açılır.
/// </summary>
public static class OndaIcons
{
    /// <summary>Ekle (+).</summary>
    public const string Add = "";
    /// <summary>Düzenle (kalem).</summary>
    public const string Edit = "";
    /// <summary>Sil (çöp kutusu).</summary>
    public const string Delete = "";
    /// <summary>Kaydet (disket).</summary>
    public const string Save = "";
    /// <summary>Ara (büyüteç).</summary>
    public const string Search = "";
    /// <summary>Yenile.</summary>
    public const string Refresh = "";
    /// <summary>Eşitle.</summary>
    public const string Sync = "";
    /// <summary>Yazdır.</summary>
    public const string Print = "";
    /// <summary>Ayarlar (dişli).</summary>
    public const string Settings = "";
    /// <summary>Kapat / vazgeç (×).</summary>
    public const string Close = "";
    /// <summary>Onay işareti.</summary>
    public const string Check = "";
    /// <summary>Süzgeç.</summary>
    public const string Filter = "";
    /// <summary>Sırala.</summary>
    public const string Sort = "";
    /// <summary>İndir.</summary>
    public const string Download = "";
    /// <summary>Yükle.</summary>
    public const string Upload = "";
    /// <summary>Gönder.</summary>
    public const string Send = "";
    /// <summary>E-posta.</summary>
    public const string Mail = "";
    /// <summary>Telefon.</summary>
    public const string Phone = "";
    /// <summary>Cep telefonu.</summary>
    public const string Mobile = "";
    /// <summary>Takvim.</summary>
    public const string Calendar = "";
    /// <summary>Saat.</summary>
    public const string Clock = "";
    /// <summary>Kişi kartı.</summary>
    public const string Contact = "";
    /// <summary>Kişi ekle.</summary>
    public const string AddPerson = "";
    /// <summary>Kişiler.</summary>
    public const string People = "";
    /// <summary>Ana sayfa.</summary>
    public const string Home = "";
    /// <summary>Klasör.</summary>
    public const string Folder = "";
    /// <summary>Belge.</summary>
    public const string Document = "";
    /// <summary>Sayfa.</summary>
    public const string Page = "";
    /// <summary>Paket / koli.</summary>
    public const string Package = "";
    /// <summary>Alışveriş sepeti.</summary>
    public const string Cart = "";
    /// <summary>Mağaza.</summary>
    public const string Shop = "";
    /// <summary>Banka.</summary>
    public const string Bank = "";
    /// <summary>Hesap makinesi.</summary>
    public const string Calculator = "";
    /// <summary>Etiket.</summary>
    public const string Tag = "";
    /// <summary>Kilit.</summary>
    public const string Lock = "";
    /// <summary>Kilidi aç.</summary>
    public const string Unlock = "";
    /// <summary>Uyarı (üçgen).</summary>
    public const string Warning = "";
    /// <summary>Bilgi.</summary>
    public const string Info = "";
    /// <summary>Hata.</summary>
    public const string Error = "";
    /// <summary>Yardım.</summary>
    public const string Help = "";
    /// <summary>Zil / bildirim.</summary>
    public const string Bell = "";
    /// <summary>Yıldız.</summary>
    public const string Star = "";
    /// <summary>Dolu yıldız.</summary>
    public const string StarFilled = "";
    /// <summary>Kalp.</summary>
    public const string Heart = "";
    /// <summary>Bayrak.</summary>
    public const string Flag = "";
    /// <summary>Raptiye.</summary>
    public const string Pin = "";
    /// <summary>Paylaş.</summary>
    public const string Share = "";
    /// <summary>Kopyala.</summary>
    public const string Copy = "";
    /// <summary>Yapıştır.</summary>
    public const string Paste = "";
    /// <summary>Kes.</summary>
    public const string Cut = "";
    /// <summary>Geri al.</summary>
    public const string Undo = "";
    /// <summary>Yinele.</summary>
    public const string Redo = "";
    /// <summary>Geri (ok).</summary>
    public const string Back = "";
    /// <summary>İleri (ok).</summary>
    public const string Forward = "";
    /// <summary>Yukarı ok başı.</summary>
    public const string ChevronUp = "";
    /// <summary>Aşağı ok başı.</summary>
    public const string ChevronDown = "";
    /// <summary>Sol ok başı.</summary>
    public const string ChevronLeft = "";
    /// <summary>Sağ ok başı.</summary>
    public const string ChevronRight = "";
    /// <summary>Daha fazla (…).</summary>
    public const string More = "";
    /// <summary>Menü (üç çizgi).</summary>
    public const string Menu = "";
    /// <summary>Liste.</summary>
    public const string List = "";
    /// <summary>Göz / görüntüle.</summary>
    public const string View = "";
    /// <summary>Bağlantı.</summary>
    public const string Link = "";
    /// <summary>Ek (ataç).</summary>
    public const string Attach = "";
    /// <summary>Kamera.</summary>
    public const string Camera = "";
    /// <summary>Konum.</summary>
    public const string Location = "";
    /// <summary>Dünya.</summary>
    public const string World = "";
    /// <summary>Araç.</summary>
    public const string Car = "";
    /// <summary>Ampul / fikir.</summary>
    public const string Lightbulb = "";
    /// <summary>Kod.</summary>
    public const string Code = "";
    /// <summary>Güç.</summary>
    public const string Power = "";
    /// <summary>Oynat.</summary>
    public const string Play = "";
    /// <summary>Duraklat.</summary>
    public const string Pause = "";
    /// <summary>Durdur.</summary>
    public const string Stop = "";
    /// <summary>Yakınlaştır.</summary>
    public const string ZoomIn = "";
    /// <summary>Uzaklaştır.</summary>
    public const string ZoomOut = "";
    /// <summary>Tam ekran.</summary>
    public const string FullScreen = "";

    static IReadOnlyList<KeyValuePair<string, string>>? _all;

    /// <summary>Bütün simgeler: ad → karakter (adlar <see cref="OndaIcons"/> sabitleriyle aynı, alfabetik).</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> All => _all ??= typeof(OndaIcons)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => new KeyValuePair<string, string>(f.Name, (string)f.GetRawConstantValue()!))
        .OrderBy(p => p.Key, StringComparer.Ordinal)
        .ToList();

    /// <summary>Simge karakterinin adı (listede yoksa null).</summary>
    public static string? NameOf(string? glyph)
    {
        if (string.IsNullOrEmpty(glyph)) return null;
        foreach (var p in All) if (p.Value == glyph) return p.Key;
        return null;
    }

    /// <summary>Adı verilen simgenin karakteri (büyük/küçük harf duyarsız; bulunamazsa null).</summary>
    public static string? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        foreach (var p in All) if (string.Equals(p.Key, name!.Trim(), StringComparison.OrdinalIgnoreCase)) return p.Value;
        return null;
    }
}

/// <summary>
/// Simge özelliklerini Özellikler penceresinde adla gösterir ve listeden seçtirir ("Save", "Delete"…). Listede olmayan bir karakter
/// "U+E8A5" biçiminde görünür; kutuya doğrudan bir karakter ya da "U+XXXX" yazılabilir.
/// </summary>
public sealed class OndaIconConverter : StringConverter
{
    /// <inheritdoc />
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

    /// <inheritdoc />
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;

    /// <inheritdoc />
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
        => new(new[] { "" }.Concat(OndaIcons.All.Select(p => p.Value)).ToArray());

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is string s)
        {
            if (s.Length == 0) return OndaStrings.Current.DesignNoIcon;
            var name = OndaIcons.NameOf(s);
            if (name != null) return name;
            if (s.Length == 1 && char.IsSurrogate(s[0]) == false && s[0] >= 0xE000 && s[0] <= 0xF8FF) return "U+" + ((int)s[0]).ToString("X4");
            return s;
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string s)
        {
            s = s.Trim();
            if (s.Length == 0 || s == OndaStrings.Current.DesignNoIcon) return "";
            var glyph = OndaIcons.Find(s);
            if (glyph != null) return glyph;
            if (s.StartsWith("U+", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code) && code is > 0 and <= 0xFFFF)
                return ((char)code).ToString();
            return s;
        }
        return base.ConvertFrom(context, culture, value);
    }
}
