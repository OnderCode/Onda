using System;

namespace Onda;

/// <summary>
/// Sınıftan derleme anında kayıt formu ve tablo kolonları üretir (Onda Source Generator, yansıma yok).
/// <c>Musteri</c> sınıfı için <c>MusteriOndaForm</c> statik sınıfı oluşur: <c>Edit(owner, item)</c>, <c>Configure(grid)</c>, <c>Configure(list)</c>.
/// <code>
/// [OndaForm(Title = "Müşteri")]
/// public class Musteri
/// {
///     [OndaField(Label = "Ünvan", Required = true, Span = true)] public string Unvan { get; set; } = "";
///     [OndaField(Kind = OndaFieldKind.Vkn)] public string VergiNo { get; set; } = "";
///     public decimal Bakiye { get; set; }
/// }
/// // MusteriOndaForm.Edit(this, musteri);  MusteriOndaForm.Configure(grid);
/// </code>
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class OndaFormAttribute : Attribute
{
    /// <summary>Başlıksız öznitelik; pencere başlığı sınıf adından gelir.</summary>
    public OndaFormAttribute() { }

    /// <summary>Pencere başlığını verir.</summary>
    public OndaFormAttribute(string title) { Title = title; }

    /// <summary>Düzenleme penceresinin başlığı (boşsa sınıf adı).</summary>
    public string? Title { get; set; }

    /// <summary>Form satırındaki alan sayısı (1–4, varsayılan 2).</summary>
    public int Columns { get; set; } = 2;
}

/// <summary>Üretilen formdaki alanın türü. <see cref="Auto"/>: özellik türüne ve adına göre seçilir.</summary>
public enum OndaFieldKind
{
    /// <summary>Türe ve ada göre otomatik (ör. decimal Tutar → Money, string Iban → Iban, bool → Bool).</summary>
    Auto,
    /// <summary>Düz metin.</summary>
    Text,
    /// <summary>T.C. kimlik numarası (doğrulamalı).</summary>
    Tckn,
    /// <summary>Vergi kimlik numarası (doğrulamalı).</summary>
    Vkn,
    /// <summary>IBAN (doğrulamalı, biçimli).</summary>
    Iban,
    /// <summary>Telefon.</summary>
    Phone,
    /// <summary>E-posta.</summary>
    Email,
    /// <summary>Tam sayı.</summary>
    Integer,
    /// <summary>Ondalıklı sayı.</summary>
    Decimal,
    /// <summary>Tutar (₺, binlik ayırıcı).</summary>
    Money,
    /// <summary>Tarih seçici.</summary>
    Date,
    /// <summary>Açma/kapama anahtarı.</summary>
    Bool,
    /// <summary>Açılır liste (string için <see cref="OndaFieldAttribute.Choices"/> gerekir; enum'da üyeler).</summary>
    Choice,
    /// <summary>Uzun metin (satırın tamamını kaplar).</summary>
    Multiline,
    /// <summary>Parola (göster/gizle düğmeli; tabloya kolon olarak eklenmez).</summary>
    Password,
}

/// <summary>Özelliğin üretilen formdaki alanını ayarlar.</summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class OndaFieldAttribute : Attribute
{
    /// <summary>Varsayılan ayarlı alan.</summary>
    public OndaFieldAttribute() { }

    /// <summary>Alan başlığını verir.</summary>
    public OndaFieldAttribute(string label) { Label = label; }

    /// <summary>Alan başlığı (boşsa özellik adından: <c>DogumTarihi</c> → "Dogum tarihi").</summary>
    public string? Label { get; set; }

    /// <summary>Sıra; verilmeyenler sıralılardan sonra, tanım sırasıyla gelir.</summary>
    public int Order { get; set; }

    /// <summary>Alan türü (varsayılan otomatik).</summary>
    public OndaFieldKind Kind { get; set; }

    /// <summary>Boş bırakılamaz.</summary>
    public bool Required { get; set; }

    /// <summary>Salt okunur gösterilir, değiştirilemez.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Kutunun sağındaki sabit yazı (₺, kg, gün…).</summary>
    public string? Suffix { get; set; }

    /// <summary>Bölüm başlığı: değiştiği yerde formda başlık satırı açılır.</summary>
    public string? Group { get; set; }

    /// <summary>Alan satırın tamamını kaplar.</summary>
    public bool Span { get; set; }

    /// <summary>Açılır liste seçenekleri (string + Choice). Enum'da üye sayısı kadar verilirse görünen adlar olur.</summary>
    public string[]? Choices { get; set; }

    /// <summary>Kutunun altındaki açıklama.</summary>
    public string? Help { get; set; }
}

/// <summary>Üretilen tablo kolonunun türü. <see cref="Auto"/>: özellik türüne ve adına göre seçilir.</summary>
public enum OndaCellKind
{
    /// <summary>Türe ve ada göre otomatik (DateTime → Date, bool → Check, enum → Badge, decimal Tutar → Money).</summary>
    Auto,
    /// <summary>Metin.</summary>
    Text,
    /// <summary>Sayı (sağa yaslı).</summary>
    Number,
    /// <summary>Tutar.</summary>
    Money,
    /// <summary>Tarih.</summary>
    Date,
    /// <summary>Renkli rozet.</summary>
    Badge,
    /// <summary>Onay işareti.</summary>
    Check,
    /// <summary>İlerleme çubuğu.</summary>
    Progress,
}

/// <summary>Özelliğin üretilen tablo kolonunu ayarlar (<c>Configure(OndaGrid)</c>).</summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class OndaColumnAttribute : Attribute
{
    /// <summary>Varsayılan ayarlı kolon.</summary>
    public OndaColumnAttribute() { }

    /// <summary>Kolon başlığını verir.</summary>
    public OndaColumnAttribute(string header) { Header = header; }

    /// <summary>Kolon başlığı (boşsa alan başlığı ya da özellik adı).</summary>
    public string? Header { get; set; }

    /// <summary>Genişlik (mantıksal piksel; 0 = türe göre).</summary>
    public int Width { get; set; }

    /// <summary>Sıra; verilmezse alanın <see cref="OndaFieldAttribute.Order"/> değeri, o da yoksa tanım sırası.</summary>
    public int Order { get; set; }

    /// <summary>Kolon türü (varsayılan otomatik).</summary>
    public OndaCellKind Kind { get; set; }

    /// <summary>Kolon kalan genişliği doldurur. Hiçbir kolonda verilmezse ilk metin kolonu doldurur.</summary>
    public bool Fill { get; set; }

    /// <summary>Alt satırda toplam gösterilir.</summary>
    public bool Total { get; set; }

    /// <summary>Kolon başlangıçta gizli.</summary>
    public bool Hidden { get; set; }

    /// <summary>.NET biçim dizesi (ör. "N2", "dd.MM.yyyy").</summary>
    public string? Format { get; set; }
}

/// <summary>Özellik üretilen formda da tabloda da yer almaz.</summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class OndaIgnoreAttribute : Attribute
{
}
