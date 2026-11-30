using Xunit;

namespace Onda.Tests;

/// <summary>Türkiye il/ilçe verisi, posta kodu kuralları, adres biçimi ve OndaAddressPicker mantığı.</summary>
[Collection("Motion")]
public class AddressTests
{
    // ---- Veri ----

    [Fact]
    public void Toplam_81_il_ve_973_ilce_vardir()
    {
        Assert.Equal(81, OndaTurkey.Provinces.Count);
        Assert.Equal(973, OndaTurkey.DistrictCount);
        Assert.Equal(973, OndaTurkey.Provinces.Sum(p => OndaTurkey.Districts(p.Code).Count));
    }

    [Fact]
    public void Iller_plaka_sirasiyla_gelir()
    {
        for (int i = 0; i < 81; i++) Assert.Equal(i + 1, OndaTurkey.Provinces[i].Code);
        Assert.Equal("Adana", OndaTurkey.Provinces[0].Name);
        Assert.Equal("Ankara", OndaTurkey.Provinces[5].Name);
        Assert.Equal("İstanbul", OndaTurkey.Provinces[33].Name);
        Assert.Equal("İzmir", OndaTurkey.Provinces[34].Name);
        Assert.Equal("Düzce", OndaTurkey.Provinces[80].Name);
    }

    [Theory]
    [InlineData("İstanbul", 39)]
    [InlineData("Ankara", 25)]
    [InlineData("İzmir", 30)]
    [InlineData("Konya", 31)]
    [InlineData("Bursa", 17)]
    [InlineData("Antalya", 19)]
    [InlineData("Sakarya", 16)]
    [InlineData("Kocaeli", 12)]
    [InlineData("Bayburt", 3)]
    [InlineData("Tunceli", 8)]
    [InlineData("Hakkari", 5)]
    [InlineData("Yalova", 6)]
    [InlineData("Ardahan", 6)]
    [InlineData("Kilis", 4)]
    [InlineData("Rize", 12)]
    [InlineData("Trabzon", 18)]
    [InlineData("Samsun", 17)]
    [InlineData("Erzurum", 20)]
    [InlineData("Aksaray", 8)]
    [InlineData("Mardin", 10)]
    [InlineData("Hatay", 15)]
    [InlineData("Kastamonu", 20)]
    public void Il_basina_ilce_sayisi(string province, int count)
        => Assert.Equal(count, OndaTurkey.Districts(province).Count);

    [Fact]
    public void Ilce_adlari_bos_degil_ve_ilde_tekrar_etmez()
    {
        foreach (var p in OndaTurkey.Provinces)
        {
            var d = OndaTurkey.Districts(p.Code);
            Assert.NotEmpty(d);
            Assert.All(d, x => Assert.False(string.IsNullOrWhiteSpace(x), p.Name));
            Assert.Equal(d.Count, d.Select(OndaText.Fold).Distinct().Count());
            Assert.False(string.IsNullOrWhiteSpace(p.Name));
        }
        Assert.Equal(81, OndaTurkey.Provinces.Select(p => OndaText.Fold(p.Name)).Distinct().Count());
    }

    [Fact]
    public void Ilceler_turkce_alfabe_sirasindadir()
    {
        var ank = OndaTurkey.Districts(6);
        Assert.Contains("Çankaya", ank);
        Assert.Contains("Keçiören", ank);
        Assert.Equal("Akyurt", ank[0]);
        Assert.True(ank.ToList().IndexOf("Çankaya") > ank.ToList().IndexOf("Beypazarı"));
        Assert.True(ank.ToList().IndexOf("Çankaya") < ank.ToList().IndexOf("Elmadağ"));
        Assert.True(ank.ToList().IndexOf("Gölbaşı") < ank.ToList().IndexOf("Güdül"));

        var ist = OndaTurkey.Districts("İstanbul");
        Assert.Equal("Adalar", ist[0]);
        Assert.Equal("Zeytinburnu", ist[ist.Count - 1]);

        var kon = OndaTurkey.Districts(42).ToList();
        Assert.Equal(kon.IndexOf("Hüyük") + 1, kon.IndexOf("Ilgın")); // ı, i'den önce gelir
        Assert.Equal("19 Mayıs", OndaTurkey.Districts("Samsun")[0]); // rakamlar harflerden önce
    }

    [Fact]
    public void Merkez_ilceler_ve_buyuksehir_ilceleri_vardir()
    {
        Assert.Contains("Merkez", OndaTurkey.Districts("Bayburt"));
        Assert.Contains("Merkez", OndaTurkey.Districts("Bolu"));
        Assert.DoesNotContain("Merkez", OndaTurkey.Districts("Ankara"));
        Assert.Contains("Mezitli", OndaTurkey.Districts("Mersin"));
        Assert.Contains("Merkezefendi", OndaTurkey.Districts("Denizli"));
        Assert.Contains("Sultanhanı", OndaTurkey.Districts("Aksaray"));
    }

    [Fact]
    public void Gecersiz_il_icin_bos_liste_doner()
    {
        Assert.Empty(OndaTurkey.Districts(0));
        Assert.Empty(OndaTurkey.Districts(82));
        Assert.Empty(OndaTurkey.Districts("Atlantis"));
        Assert.Empty(OndaTurkey.Districts(""));
    }

    [Fact]
    public void Ilce_adina_gore_il_ismi_harf_duyarsiz_aranir()
    {
        Assert.Equal(25, OndaTurkey.Districts("ankara").Count);
        Assert.Equal(39, OndaTurkey.Districts("ISTANBUL").Count);
        Assert.Equal("Çankaya", OndaTurkey.FindDistrict(6, "cankaya"));
        Assert.Equal("Çankaya", OndaTurkey.FindDistrict(6, "  ÇANKAYA "));
        Assert.Null(OndaTurkey.FindDistrict(6, "Konak"));
        Assert.Null(OndaTurkey.FindDistrict(6, ""));
    }

    // ---- FindProvince ----

    [Theory]
    [InlineData("istanbul", 34), InlineData("İSTANBUL", 34), InlineData("Istanbul", 34), InlineData("  İstanbul ", 34),
     InlineData("izmir", 35), InlineData("IZMIR", 35), InlineData("ızmir", 35),
     InlineData("Iğdır", 76), InlineData("IĞDIR", 76), InlineData("igdir", 76),
     InlineData("sanliurfa", 63), InlineData("ŞANLIURFA", 63), InlineData("urfa", 63),
     InlineData("Hakkâri", 30), InlineData("hakkari", 30), InlineData("afyon", 3), InlineData("Maraş", 46),
     InlineData("düzce", 81), InlineData("DUZCE", 81), InlineData("Çanakkale", 17), InlineData("CANAKKALE", 17)]
    public void FindProvince_turkce_katlar(string text, int code)
        => Assert.Equal(code, OndaTurkey.FindProvince(text)!.Code);

    [Theory]
    [InlineData(null), InlineData(""), InlineData("   "), InlineData("Atlantis"), InlineData("Ista")]
    public void FindProvince_bulamazsa_null(string? text) => Assert.Null(OndaTurkey.FindProvince(text));

    // ---- Posta kodu ----

    [Theory]
    [InlineData("06420", 6), InlineData("34000", 34), InlineData("35220", 35), InlineData("81000", 81),
     InlineData("01010", 1), InlineData("06 420", 6), InlineData("0", null)]
    public void ProvinceFromPostalCode_ilk_iki_hane_plakadir(string code, int? plate)
    {
        var p = OndaTurkey.ProvinceFromPostalCode(code);
        if (plate == null) Assert.Null(p); else Assert.Equal(plate, p!.Code);
    }

    [Theory]
    [InlineData("82000"), InlineData("00100"), InlineData("99999"), InlineData(""), InlineData(null), InlineData("1")]
    public void ProvinceFromPostalCode_gecersiz_plaka_null(string? code) => Assert.Null(OndaTurkey.ProvinceFromPostalCode(code));

    [Theory]
    [InlineData("06420", true), InlineData("34000", true), InlineData("81999", true), InlineData("01000", true),
     InlineData("6420", false), InlineData("064200", false), InlineData("abcde", false), InlineData("06-20", false),
     InlineData("82000", false), InlineData("00000", false), InlineData("", false), InlineData(null, false), InlineData("0642 ", false)]
    public void IsValidPostalCode_bicim_kurali(string? code, bool valid) => Assert.Equal(valid, OndaTurkey.IsValidPostalCode(code));

    [Fact]
    public void IsValidPostalCode_il_ile_tutarli_olmali()
    {
        Assert.True(OndaTurkey.IsValidPostalCode("06420", 6));
        Assert.False(OndaTurkey.IsValidPostalCode("06420", 34));
        Assert.True(OndaTurkey.IsValidPostalCode("34000", 34));
        Assert.True(OndaTurkey.IsValidPostalCode(" 34000 ", 34));
        Assert.False(OndaTurkey.IsValidPostalCode("abcde", 6));
    }

    // ---- OndaAddress.ToString ----

    static string Fmt(OndaAddress a)
    {
        var old = OndaStrings.Current;
        try { OndaStrings.Current = OndaStrings.Turkish(); return a.ToString(); }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void ToString_tam_adres()
    {
        var a = new OndaAddress { Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay", AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420" };
        Assert.Equal("Atatürk Bulvarı No: 12, Kızılay Mah., Çankaya / Ankara 06420", Fmt(a));
    }

    [Fact]
    public void ToString_bos_parcalari_atlar()
    {
        Assert.Equal("", Fmt(new OndaAddress()));
        Assert.Equal("Ankara", Fmt(new OndaAddress { Province = "Ankara" }));
        Assert.Equal("Çankaya", Fmt(new OndaAddress { District = "Çankaya" }));
        Assert.Equal("Çankaya / Ankara", Fmt(new OndaAddress { Province = "Ankara", District = "Çankaya" }));
        Assert.Equal("06420", Fmt(new OndaAddress { PostalCode = "06420" }));
        Assert.Equal("Ankara 06420", Fmt(new OndaAddress { Province = "Ankara", PostalCode = "06420" }));
        Assert.Equal("Kızılay Mah.", Fmt(new OndaAddress { Neighborhood = "Kızılay" }));
        Assert.Equal("Atatürk Cd. 5, Çankaya / Ankara", Fmt(new OndaAddress { AddressLine = " Atatürk Cd. 5 ", Province = "Ankara", District = "Çankaya" }));
    }

    [Fact]
    public void ToString_mahalle_eki_iki_kez_eklenmez()
    {
        Assert.Equal("Kızılay Mah.", Fmt(new OndaAddress { Neighborhood = "Kızılay Mah." }));
        Assert.Equal("Kızılay Mahallesi", Fmt(new OndaAddress { Neighborhood = "Kızılay Mahallesi" }));
        Assert.Equal("Kızılay MAH", Fmt(new OndaAddress { Neighborhood = "Kızılay MAH" }));
    }

    [Fact]
    public void IsEmpty_bosluklari_bos_sayar()
    {
        Assert.True(new OndaAddress().IsEmpty);
        Assert.True(new OndaAddress { Province = "  " }.IsEmpty);
        Assert.False(new OndaAddress { PostalCode = "1" }.IsEmpty);
        Assert.Equal(34, new OndaAddress { Province = "istanbul" }.ProvinceCode);
    }

    // ---- Yerleşim hesabı ----

    static OndaAddressPicker.Slot S(OndaAddressPicker.Slot[] slots, OndaAddressPicker.Field f) => slots.Single(s => s.Field == f);

    [Fact]
    public void Stacked_her_alan_ayri_satir_tam_genislik()
    {
        var (slots, h) = OndaAddressPicker.Arrange(OndaAddressLayout.Stacked, 400, 80, 14, 12, 170, true, true);
        Assert.Equal(5, slots.Length);
        Assert.Equal(5 * 80 + 4 * 12, h);
        Assert.All(slots, s => Assert.Equal(400, s.Bounds.Width));
        Assert.Equal(new[] { 0, 92, 184, 276, 368 }, slots.Select(s => s.Bounds.Y).ToArray());
        Assert.Equal(OndaAddressPicker.Field.Line, slots[3].Field);
    }

    [Fact]
    public void Compact_iki_sutun_il_ilce_ve_mahalle_posta()
    {
        var (slots, h) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, 414, 80, 14, 12, 170, true, true);
        Assert.Equal(3 * 80 + 2 * 12, h);
        var il = S(slots, OndaAddressPicker.Field.Province).Bounds;
        var ilce = S(slots, OndaAddressPicker.Field.District).Bounds;
        Assert.Equal(new Rectangle(0, 0, 200, 80), il);
        Assert.Equal(new Rectangle(214, 0, 200, 80), ilce);
        Assert.Equal(414, ilce.Right);
        Assert.Equal(92, S(slots, OndaAddressPicker.Field.Neighborhood).Bounds.Y);
        Assert.Equal(92, S(slots, OndaAddressPicker.Field.Postal).Bounds.Y);
        Assert.Equal(new Rectangle(0, 184, 414, 80), S(slots, OndaAddressPicker.Field.Line).Bounds);
    }

    [Fact]
    public void Compact_tek_cift_alani_tam_satir_yapar()
    {
        var (a, ha) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, 414, 80, 14, 12, 170, false, true);
        Assert.Equal(414, S(a, OndaAddressPicker.Field.Postal).Bounds.Width);
        Assert.Equal(3 * 80 + 2 * 12, ha);
        var (b, hb) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, 414, 80, 14, 12, 170, false, false);
        Assert.Equal(3, b.Length);
        Assert.Equal(2 * 80 + 12, hb);
    }

    [Fact]
    public void Dar_alanda_iki_sutun_tek_sutuna_duser()
    {
        // 2 * 170 + 14 = 354: altı tek sütun
        var (slots, h) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, 353, 80, 14, 12, 170, true, true);
        Assert.Equal(5, slots.Length);
        Assert.All(slots, s => Assert.Equal(353, s.Bounds.Width));
        Assert.Equal(5 * 80 + 4 * 12, h);
        var (wide, _) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, 354, 80, 14, 12, 170, true, true);
        Assert.Equal(170, S(wide, OndaAddressPicker.Field.Province).Bounds.Width);
    }

    [Fact]
    public void Inline_il_ilce_yan_yana_digerleri_altta()
    {
        var (slots, h) = OndaAddressPicker.Arrange(OndaAddressLayout.Inline, 420, 80, 14, 12, 170, true, true);
        Assert.Equal(4 * 80 + 3 * 12, h);
        Assert.Equal(0, S(slots, OndaAddressPicker.Field.Province).Bounds.Y);
        Assert.Equal(0, S(slots, OndaAddressPicker.Field.District).Bounds.Y);
        Assert.Equal(420, S(slots, OndaAddressPicker.Field.Neighborhood).Bounds.Width);
        Assert.Equal(203, S(slots, OndaAddressPicker.Field.Postal).Bounds.Width); // tek sütun genişliği
        Assert.Equal(OndaAddressPicker.Field.Postal, slots[slots.Length - 1].Field);
    }

    [Fact]
    public void Gizli_alanlar_yerlesime_girmez()
    {
        var (slots, h) = OndaAddressPicker.Arrange(OndaAddressLayout.Stacked, 300, 80, 14, 12, 170, false, false);
        Assert.Equal(new[] { OndaAddressPicker.Field.Province, OndaAddressPicker.Field.District, OndaAddressPicker.Field.Line }, slots.Select(s => s.Field).ToArray());
        Assert.Equal(3 * 80 + 2 * 12, h);
    }

    [Fact]
    public void Sutunlar_arasi_bosluk_ve_genislik_toplami_tutar()
    {
        foreach (int w in new[] { 354, 355, 401, 500, 777 })
        {
            var (slots, _) = OndaAddressPicker.Arrange(OndaAddressLayout.Compact, w, 80, 14, 12, 170, true, true);
            var il = S(slots, OndaAddressPicker.Field.Province).Bounds;
            var ilce = S(slots, OndaAddressPicker.Field.District).Bounds;
            Assert.Equal(14, ilce.Left - il.Right);
            Assert.Equal(w, ilce.Right);
        }
    }

    // ---- Denetim davranışı ----

    static IEnumerable<OndaInputBase> Inputs(Control c) => OndaValidate.Descendants<OndaInputBase>(c);
    static OndaInputBase Field(Control c, string label) => Inputs(c).Single(i => i.Label == label);

    [Fact]
    public void Il_ve_ilce_degeri_okunur_katlama_ile_duzeltilir()
    {
        var p = new OndaAddressPicker();
        p.Province = "istanbul";
        Assert.Equal("İstanbul", p.Province);
        Assert.Equal(34, p.ProvinceCode);
        p.District = "kadikoy";
        Assert.Equal("Kadıköy", p.District);
        p.Province = "Atlantis";
        Assert.Equal("", p.Province);
        Assert.Null(p.ProvinceCode);
        Assert.Equal("", p.District);
    }

    [Fact]
    public void Il_degisince_ilce_temizlenir()
    {
        var p = new OndaAddressPicker { Province = "Ankara", District = "Çankaya" };
        Assert.Equal("Çankaya", p.District);
        p.Province = "İzmir";
        Assert.Equal("", p.District);
        p.District = "Çankaya"; // İzmir'in ilçesi değil: yok sayılır
        Assert.Equal("", p.District);
        p.District = "Konak";
        Assert.Equal("Konak", p.District);
        p.Province = "İzmir"; // aynı il: ilçe korunur (temizlik yalnız gerçek değişimde)
        Assert.Equal("Konak", p.District);
    }

    [Fact]
    public void Ilce_sirasi_ve_icerigi_secili_ile_gore_dolar()
    {
        var p = new OndaAddressPicker { Province = "Bayburt" };
        var d = (OndaLookup)Field(p, OndaStrings.Current.AddressDistrict);
        Assert.True(d.Enabled);
        Assert.Equal(new[] { "Aydıntepe", "Demirözü", "Merkez" }, ((IEnumerable<string>)d.DataSource!).ToArray());
        p.Province = "";
        Assert.False(d.Enabled);
    }

    [Fact]
    public void Ilk_acilista_ilce_kapali_il_secilince_acilir()
    {
        var p = new OndaAddressPicker();
        var d = Field(p, OndaStrings.Current.AddressDistrict);
        Assert.False(d.Enabled);
        Assert.Equal(OndaStrings.Current.AddressDistrictFirst, d.Placeholder);
        p.Province = "Rize";
        Assert.True(d.Enabled);
        Assert.Equal(OndaStrings.Current.AddressDistrictPlaceholder, d.Placeholder);
    }

    [Fact]
    public void AddressChanged_her_degisimde_bir_kez_gelir()
    {
        var p = new OndaAddressPicker();
        int n = 0;
        p.AddressChanged += (_, _) => n++;
        p.Province = "Ankara";
        Assert.Equal(1, n);
        p.District = "Çankaya";
        Assert.Equal(2, n);
        p.AddressLine = "Atatürk Bulvarı";
        Assert.Equal(3, n);
        p.Province = "Ankara"; // değişim yok
        Assert.Equal(3, n);
        p.District = "Çankaya"; // değişim yok
        Assert.Equal(3, n);
    }

    [Fact]
    public void Value_atamasi_tek_olay_uretir_ve_alanlari_doldurur()
    {
        var p = new OndaAddressPicker();
        int n = 0;
        p.AddressChanged += (_, _) => n++;
        p.Value = new OndaAddress { Province = "Ankara", District = "Çankaya", Neighborhood = "Kızılay", AddressLine = "Atatürk Bulvarı No: 12", PostalCode = "06420" };
        Assert.Equal(1, n);
        Assert.Equal("Ankara", p.Province);
        Assert.Equal("Çankaya", p.District);
        Assert.Equal("Kızılay", p.Neighborhood);
        Assert.Equal("Atatürk Bulvarı No: 12", p.AddressLine);
        Assert.Equal("06420", p.PostalCode);
        var v = p.Value;
        Assert.Equal("Çankaya", v.District);
        p.Value = null!;
        Assert.True(p.Value.IsEmpty);
        Assert.Equal(2, n);
    }

    [Fact]
    public void Posta_kodu_il_bossa_ili_otomatik_secer()
    {
        var p = new OndaAddressPicker();
        p.PostalCode = "06420";
        Assert.Equal("Ankara", p.Province);
        Assert.Equal("", p.District);
    }

    [Fact]
    public void Posta_kodu_il_doluysa_ili_degistirmez()
    {
        var p = new OndaAddressPicker { Province = "İzmir" };
        p.PostalCode = "06420";
        Assert.Equal("İzmir", p.Province);
    }

    [Fact]
    public void Yarim_posta_kodu_il_secmez()
    {
        var p = new OndaAddressPicker();
        p.PostalCode = "0642";
        Assert.Equal("", p.Province);
    }

    [Fact]
    public void Value_posta_kodundan_il_turetir()
    {
        var p = new OndaAddressPicker();
        p.Value = new OndaAddress { PostalCode = "34000" };
        Assert.Equal("İstanbul", p.Province);
    }

    [Fact]
    public void Posta_kodu_il_ile_uyusmazsa_hata_verir()
    {
        var p = new OndaAddressPicker { Province = "Ankara", District = "Çankaya", PostalCode = "34000" };
        var postal = Field(p, OndaStrings.Current.AddressPostalCode);
        Assert.False(postal.ValidateInput());
        Assert.Contains("Ankara", postal.ErrorText);
        p.PostalCode = "06420";
        Assert.True(postal.ValidateInput());
        Assert.Equal("", postal.ErrorText);
    }

    [Fact]
    public void Posta_kodu_bicim_hatasi_ve_bos_serbest()
    {
        var p = new OndaAddressPicker();
        var postal = Field(p, OndaStrings.Current.AddressPostalCode);
        Assert.True(postal.ValidateInput()); // zorunlu değil
        p.PostalCode = "123";
        Assert.False(postal.ValidateInput());
        Assert.Equal(OndaStrings.Current.AddressPostalInvalid, postal.ErrorText);
        p.PostalCode = "99999";
        Assert.False(postal.ValidateInput());
    }

    [Fact]
    public void Il_degisince_posta_kodu_yeniden_denetlenir()
    {
        var p = new OndaAddressPicker { Province = "Ankara", PostalCode = "06420" };
        var postal = Field(p, OndaStrings.Current.AddressPostalCode);
        Assert.True(postal.ValidateInput());
        p.Province = "İzmir";
        Assert.True(postal.HasError);
        p.Province = "Ankara";
        Assert.False(postal.HasError);
    }

    [Fact]
    public void Zorunluysa_il_ve_ilce_zorunludur_OndaValidate_All_denetler()
    {
        var p = new OndaAddressPicker { Required = true };
        Assert.False(OndaValidate.All(p));
        Assert.True(Field(p, OndaStrings.Current.AddressProvince).HasError);
        p.Province = "Ankara";
        Assert.False(OndaValidate.All(p, out var first));
        Assert.Equal(OndaStrings.Current.AddressDistrict, first!.Label);
        p.District = "Çankaya";
        Assert.True(OndaValidate.All(p));
        p.PostalCode = "34000";
        Assert.False(OndaValidate.All(p));
        p.PostalCode = "06420";
        Assert.True(OndaValidate.All(p));
    }

    [Fact]
    public void Zorunlu_degilse_bos_adres_gecerlidir()
    {
        var p = new OndaAddressPicker();
        Assert.True(OndaValidate.All(p));
    }

    [Fact]
    public void Gizlenen_alanlar_denetlenmez()
    {
        var p = new OndaAddressPicker { ShowPostalCode = false, ShowNeighborhood = false };
        p.PostalCode = "12";
        Assert.True(OndaValidate.All(p));
        Assert.False(Field(p, OndaStrings.Current.AddressPostalCode).Visible);
        Assert.False(Field(p, OndaStrings.Current.AddressNeighborhood).Visible);
    }

    [Fact]
    public void ReadOnly_butun_alanlara_yayilir()
    {
        var p = new OndaAddressPicker { ReadOnly = true };
        Assert.All(Inputs(p), i => Assert.True(i.ReadOnly, i.Label));
        p.ReadOnly = false;
        Assert.All(Inputs(p), i => Assert.False(i.ReadOnly, i.Label));
    }

    [Fact]
    public void Yukseklik_yerlesime_gore_degisir()
    {
        var p = new OndaAddressPicker { Width = 1000, AddressLayout = OndaAddressLayout.Stacked };
        int stacked = p.Height;
        p.AddressLayout = OndaAddressLayout.Compact;
        int compact = p.Height;
        Assert.True(compact < stacked);
        p.ShowNeighborhood = false;
        p.ShowPostalCode = false;
        Assert.True(p.Height < compact);
        p.ShowNeighborhood = true;
        p.ShowPostalCode = true;
        p.Width = 200; // dar: tek sütuna düşer
        Assert.Equal(stacked, p.Height);
    }

    [Fact]
    public void Alanlar_yerlesimde_genislige_oturur_ve_tab_sirasi_gorsel_siradir()
    {
        var p = new OndaAddressPicker { Width = 1000, AddressLayout = OndaAddressLayout.Compact };
        var il = Field(p, OndaStrings.Current.AddressProvince);
        var ilce = Field(p, OndaStrings.Current.AddressDistrict);
        var mah = Field(p, OndaStrings.Current.AddressNeighborhood);
        var posta = Field(p, OndaStrings.Current.AddressPostalCode);
        var adres = Field(p, OndaStrings.Current.AddressLine);
        Assert.Equal(il.Top, ilce.Top);
        Assert.True(ilce.Left > il.Right);
        Assert.Equal(1000, ilce.Right);
        Assert.Equal(mah.Top, posta.Top);
        Assert.Equal(1000, adres.Width);
        Assert.True(il.TabIndex < ilce.TabIndex && ilce.TabIndex < mah.TabIndex && mah.TabIndex < posta.TabIndex && posta.TabIndex < adres.TabIndex);
    }

    [Fact]
    public void Mahalle_serbest_metindir()
    {
        var p = new OndaAddressPicker { Province = "Ankara", District = "Çankaya" };
        p.Neighborhood = "  Kızılay ";
        Assert.Equal("Kızılay", p.Neighborhood);
        p.Neighborhood = "";
        Assert.Equal("", p.Neighborhood);
    }

    [Fact]
    public void Ingilizce_metinler_cevrilir()
    {
        var en = OndaStrings.English();
        Assert.Equal("Province", en.AddressProvince);
        Assert.Equal("Postal code", en.AddressPostalCode);
        Assert.Contains("{0}", en.AddressPostalMismatchFormat);
        Assert.Contains("{0}", OndaStrings.Turkish().AddressPostalMismatchFormat);
    }
}
