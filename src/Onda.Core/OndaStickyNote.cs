using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>Bir kaydın bir alanına bırakılan yapışkan not. Veritabanı tablosuna olduğu gibi eşlenebilir.</summary>
public sealed class OndaStickyNote
{
    /// <summary>Uzun metin notta kısaltılır: bu kadar harften fazlası yazılamaz.</summary>
    public const int MaxTextLength = 300;

    /// <summary>Notun değişmeyen kimliği.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Kaydın türü (sınıfın adı): "Cari".</summary>
    public string RecordType { get; set; } = "";

    /// <summary>Kaydın anahtarı, metin olarak.</summary>
    public string RecordKey { get; set; } = "";

    /// <summary>Alanın koddaki adı; kolonun <c>Field</c>'ı ya da kontrolün adı.</summary>
    public string Field { get; set; } = "";

    /// <summary>Alanın not yazılırken ekranda görünen adı. Alan sonradan kalkarsa notun neye ait olduğu bundan anlaşılır.</summary>
    public string Label { get; set; } = "";

    /// <summary>Notun metni.</summary>
    public string Text { get; set; } = "";

    /// <summary>Notu yazan.</summary>
    public string Author { get; set; } = "";

    /// <summary>Yazıldığı an (yerel saat).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Notun görüneceği son gün; null ise kaldırılana kadar durur.</summary>
    public DateTime? Until { get; set; }

    internal OndaStickyNote Clone() => (OndaStickyNote)MemberwiseClone();
}

/// <summary>
/// Notların durduğu yer. Hazır olanı <see cref="OndaStickyFolder"/>; notlar veritabanında dursun isterseniz bu üç yöntemi yazın.
/// </summary>
public interface IOndaStickyStore
{
    /// <summary>
    /// Bütün notları okur. Arayüz beklemesin diye arka plan iş parçacığında çağrılır: kendi bağlantınızı açın, kontrole dokunmayın.
    /// </summary>
    IEnumerable<OndaStickyNote> Load();

    /// <summary>Notu ekler; aynı <see cref="OndaStickyNote.Id"/> varsa üstüne yazar. Hata atarsa kullanıcıya kaydedilemediği söylenir.</summary>
    void Save(OndaStickyNote note);

    /// <summary>Notu kaldırır; başkası kaldırmışsa hata vermez.</summary>
    void Remove(OndaStickyNote note);
}
