using System.Reflection;
using Microsoft.CodeAnalysis.CSharp;
using Onda.Generators;

namespace Onda.Generators.Tests;

public class FormGeneratorTests
{
    const string Musteri = """
        using System;
        using Onda;
        namespace Demo
        {
            public enum Durum { Aktif, Pasif, Riskli }

            [OndaForm(Title = "Müşteri", Columns = 2)]
            public class Musteri
            {
                [OndaField(Label = "Ünvan", Required = true, Span = true)] public string Unvan { get; set; } = "";
                [OndaField(Kind = OndaFieldKind.Vkn, Group = "Kimlik")] public string VergiNo { get; set; } = "";
                public string Iban { get; set; } = "";
                public string? Telefon { get; set; }
                public int VadeGun { get; set; }
                public decimal Bakiye { get; set; }
                public decimal Oran { get; set; }
                public double? Puan { get; set; }
                public DateTime KayitTarihi { get; set; }
                public DateTime? SonSiparis { get; set; }
                public bool EFatura { get; set; }
                public Durum Durum { get; set; }
                [OndaField(Kind = OndaFieldKind.Choice, Choices = new[] { "İstanbul", "Ankara" })] public string Sehir { get; set; } = "";
                public string Kod => "M-" + Unvan;
            }
        }
        """;

    // ---------------- temel üretim ----------------

    [Fact]
    public void Generates_Edit_Build_And_Configure_That_Compile()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("public static partial class MusteriOndaForm", run.Code);
        Assert.Contains("public static bool Edit(global::System.Windows.Forms.IWin32Window owner, global::Demo.Musteri item, bool isNew = false, string title = null)", run.Code);
        Assert.Contains("public static void Configure(global::Onda.OndaGrid grid)", run.Code);
        Assert.Contains("public static void Configure(global::Onda.OndaListView list)", run.Code);
        Assert.Contains("OndaEditForm<global::Demo.Musteri>.Edit(owner, item, title ?? FormTitle, Build, isNew)", run.Code);
    }

    [Fact]
    public void Generated_Code_Compiles_With_CSharp_7_3()
    {
        const string src = """
            using System;
            using Onda;
            namespace Eski
            {
                public enum Tip { A, B }
                [OndaForm]
                public class Kayit
                {
                    public string Ad { get; set; }
                    public int Adet { get; set; }
                    public int? Stok { get; set; }
                    public float Agirlik { get; set; }
                    public DateTime Tarih { get; set; }
                    public bool Aktif { get; set; }
                    public Tip Tip { get; set; }
                    public Tip? Tip2 { get; set; }
                }
            }
            """;
        var run = GeneratorHarness.RunClean(src, LanguageVersion.CSharp7_3);
        Assert.DoesNotContain("#nullable", run.Code);
    }

    [Fact]
    public void Nullable_Directive_Is_Emitted_On_Modern_Language_Versions()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("#nullable disable", run.Code);
    }

    [Fact]
    public void Nothing_Is_Generated_Without_OndaWinForms_And_ONDA010_Is_Reported()
    {
        var run = GeneratorHarness.Run(Musteri, winForms: false);
        Assert.Empty(run.Sources);
        Assert.Contains("ONDA010", run.Ids);
    }

    [Fact]
    public void Title_Comes_From_Attribute_Or_Class_Name()
    {
        Assert.Contains("FormTitle = \"Müşteri\"", GeneratorHarness.RunClean(Musteri).Code);
        var run = GeneratorHarness.RunClean("using Onda; [OndaForm] public class SatisFaturasi { public string No { get; set; } = \"\"; }");
        Assert.Contains("FormTitle = \"Satis faturasi\"", run.Code);
    }

    [Fact]
    public void Global_Namespace_Class_Is_Supported()
    {
        var run = GeneratorHarness.RunClean("using Onda; [OndaForm] public class Urun { public string Ad { get; set; } = \"\"; }");
        Assert.DoesNotContain("namespace ", run.Code);
        Assert.Contains("global::Urun", run.Code);
    }

    [Fact]
    public void Internal_Nested_Class_Gets_Internal_Prefixed_Generated_Class()
    {
        const string src = """
            using Onda;
            namespace N
            {
                public class Ekran
                {
                    [OndaForm] internal class Satir { public string Ad { get; set; } = ""; }
                }
            }
            """;
        var run = GeneratorHarness.RunClean(src);
        Assert.Contains("internal static partial class Ekran_SatirOndaForm", run.Code);
        Assert.Contains("global::N.Ekran.Satir", run.Code);
    }

    [Fact]
    public void GeneratedSource_Constant_Contains_The_Generated_Code()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        var constFile = run.Sources.Single(s => s.Key.EndsWith(".Source.g.cs")).Value;
        Assert.Contains("public const string GeneratedSource = @\"", constFile);
        Assert.Contains("public static void Configure(global::Onda.OndaGrid grid)", constFile);
        Assert.Contains("\"\"Ünvan\"\"", constFile);   // tırnaklar verbatim dizede ikilenir
    }

    // ---------------- form alanları ----------------

    [Fact]
    public void Label_Defaults_To_Humanized_Property_Name()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("Label = \"Kayit tarihi\"", run.Code);
        Assert.Contains("Label = \"Ünvan\"", run.Code);
    }

    [Fact]
    public void Required_ReadOnly_Suffix_Help_Are_Emitted()
    {
        const string src = """
            using Onda;
            [OndaForm]
            public class Urun
            {
                [OndaField(Required = true, Suffix = "kg", Help = "Net ağırlık", Kind = OndaFieldKind.Decimal)] public decimal Agirlik { get; set; }
                [OndaField(ReadOnly = true)] public string Kod { get; set; } = "";
            }
            """;
        var run = GeneratorHarness.RunClean(src);
        Assert.Contains("Required = true", run.Code);
        Assert.Contains("Suffix = \"kg\"", run.Code);
        Assert.Contains("HelperText = \"Net ağırlık\"", run.Code);
        Assert.Contains("ReadOnly = true", run.Code);
    }

    [Fact]
    public void Explicit_Kind_Maps_To_InputKind()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("Kind = global::Onda.OndaInputKind.Vkn", run.Code);
    }

    [Theory]
    [InlineData("Iban", "Iban")]
    [InlineData("Telefon", "Phone")]
    [InlineData("CepTelefonu", "Phone")]
    [InlineData("EPosta", "Email")]
    [InlineData("TcKimlikNo", "Tckn")]
    [InlineData("Sifre", "Password")]
    public void Text_Kind_Is_Guessed_From_Name(string prop, string kind)
    {
        var run = GeneratorHarness.RunClean("using Onda; [OndaForm] public class K { public string " + prop + " { get; set; } = \"\"; }");
        Assert.Contains("Kind = global::Onda.OndaInputKind." + kind, run.Code);
    }

    [Fact]
    public void Integer_Property_Uses_Integer_Box_And_Clamped_Conversion()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("Kind = global::Onda.OndaInputKind.Integer", run.Code);
        Assert.Contains("x.VadeGun = v.HasValue ? (int)Clamp(v.Value, int.MinValue, int.MaxValue) : default(int)", run.Code);
        Assert.Contains("private static decimal Clamp(", run.Code);
    }

    [Fact]
    public void Money_Is_Guessed_For_Money_Names_Only()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("Label = \"Bakiye\", Kind = global::Onda.OndaInputKind.Money", run.Code);
        Assert.Contains("Label = \"Oran\", Kind = global::Onda.OndaInputKind.Decimal", run.Code);
    }

    [Fact]
    public void Double_Uses_Safe_Conversion_Helper()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("x => FromDouble(x.Puan)", run.Code);
        Assert.Contains("x.Puan = v.HasValue ? (double?)(double)v.Value : null", run.Code);
    }

    [Fact]
    public void DateTime_Uses_DatePicker_And_NonNullable_Is_Required()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("new global::Onda.OndaDatePicker { Label = \"Kayit tarihi\", Required = true }", run.Code);
        Assert.Contains("new global::Onda.OndaDatePicker { Label = \"Son siparis\" }", run.Code);
        Assert.Contains("if (v.HasValue) x.KayitTarihi = v.Value;", run.Code);
        Assert.Contains("x.SonSiparis = v", run.Code);
    }

    [Fact]
    public void Bool_Uses_Switch()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("f.Bind<global::Onda.OndaSwitch>(new global::Onda.OndaSwitch { Text = \"E-fatura\" }", run.Code);
    }

    [Fact]
    public void Enum_Uses_ComboBox_With_Member_Names_And_Switch_Helpers()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("c_Durum.Items.AddRange(new object[] { \"Aktif\", \"Pasif\", \"Riskli\" });", run.Code);
        Assert.Contains("private static bool FromText_Durum(string text, out global::Demo.Durum value)", run.Code);
        Assert.Contains("case global::Demo.Durum.Riskli: return \"Riskli\";", run.Code);
        Assert.DoesNotContain("Enum.Parse", run.Code);
    }

    [Fact]
    public void Enum_Choices_Become_Display_Labels()
    {
        const string src = """
            using Onda;
            public enum Oncelik { Dusuk, Orta, Yuksek }
            [OndaForm] public class Is { [OndaField(Choices = new[] { "Düşük", "Orta", "Yüksek" })] public Oncelik Oncelik { get; set; } }
            """;
        var run = GeneratorHarness.RunClean(src);
        Assert.Contains("\"Düşük\", \"Orta\", \"Yüksek\"", run.Code);
        Assert.Contains("case \"Yüksek\": value = global::Oncelik.Yuksek; return true;", run.Code);
        Assert.Contains("Formatter = v => v is global::Oncelik ? ToText_Oncelik((global::Oncelik)v)", run.Code);
    }

    [Fact]
    public void String_Choice_Fills_Items()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("c_Sehir.Items.AddRange(new object[] { \"İstanbul\", \"Ankara\" });", run.Code);
        Assert.Contains("f.Bind<global::Onda.OndaComboBox, string>(c_Sehir", run.Code);
    }

    [Fact]
    public void Nullable_String_Stores_Null_For_Empty_Text()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("x.Telefon = string.IsNullOrEmpty(v) ? null : v", run.Code);
        Assert.Contains("x.Iban = v ?? \"\"", run.Code);
    }

    [Fact]
    public void Getter_Only_Property_Is_Not_In_Form_But_In_Grid()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.DoesNotContain("c_Kod", run.Code);
        Assert.Contains("new global::Onda.OndaGridColumn(\"Kod\"", run.Code);
    }

    [Fact]
    public void OndaIgnore_Excludes_From_Form_And_Grid()
    {
        var run = GeneratorHarness.RunClean("using Onda; [OndaForm] public class K { public string Ad { get; set; } = \"\"; [OndaIgnore] public string Gizli { get; set; } = \"\"; }");
        Assert.DoesNotContain("Gizli", run.Code);
    }

    [Fact]
    public void Group_Change_Adds_Header_Label_Row()
    {
        var run = GeneratorHarness.RunClean(Musteri);
        Assert.Contains("new global::Onda.OndaLabel { Text = \"Kimlik\", Style = global::Onda.OndaLabelStyle.Strong", run.Code);
        Assert.Contains("f.AddRow(g0);", run.Code);
    }

    [Fact]
    public void Rows_Follow_Columns_And_Span_Takes_Whole_Row()
    {
        const string src = """
            using Onda;
            [OndaForm(Columns = 3)]
            public class K
            {
                public string A { get; set; } = "";
                public string B { get; set; } = "";
                public string C { get; set; } = "";
                [OndaField(Span = true)] public string D { get; set; } = "";
                public string E { get; set; } = "";
                public string Aciklama { get; set; } = "";
            }
            """;
        var run = GeneratorHarness.RunClean(src);
        Assert.Contains("f.AddRow(c_A, c_B, c_C);", run.Code);
        Assert.Contains("f.AddRow(c_D);", run.Code);
        Assert.Contains("f.AddRow(c_E);", run.Code);
        Assert.Contains("f.AddRow(c_Aciklama);", run.Code);   // uzun metin (Multiline) satırı kaplar
        Assert.Contains("f.Width = f.DeviceDpi * 840 / 96;", run.Code);
    }

    [Fact]
    public void Order_Puts_Ordered_Fields_First()
    {
        const string src = """
            using Onda;
            [OndaForm(Columns = 1)]
            public class K
            {
                public string Son { get; set; } = "";
                [OndaField(Order = 2)] public string Ikinci { get; set; } = "";
                [OndaField(Order = 1)] public string Birinci { get; set; } = "";
            }
            """;
        var code = GeneratorHarness.RunClean(src).Code;
        int a = code.IndexOf("var c_Birinci", StringComparison.Ordinal);
        int b = code.IndexOf("var c_Ikinci", StringComparison.Ordinal);
        int c = code.IndexOf("var c_Son", StringComparison.Ordinal);
        Assert.True(a < b && b < c);
    }

    [Fact]
    public void Inherited_Properties_Come_First()
    {
        const string src = """
            using Onda;
            public class Kayit { public string Kod { get; set; } = ""; }
            [OndaForm(Columns = 1)] public class Cari : Kayit { public string Unvan { get; set; } = ""; }
            """;
        var code = GeneratorHarness.RunClean(src).Code;
        Assert.True(code.IndexOf("var c_Kod", StringComparison.Ordinal) < code.IndexOf("var c_Unvan", StringComparison.Ordinal));
    }

    [Fact]
    public void Keyword_Property_Names_Are_Escaped()
    {
        var run = GeneratorHarness.RunClean("using Onda; [OndaForm] public class K { public string @class { get; set; } = \"\"; }");
        Assert.Contains("x.@class", run.Code);
    }

    // ---------------- tablo kolonları ----------------

    [Fact]
    public void Column_Kinds_Are_Inferred_From_Type_And_Name()
    {
        var code = GeneratorHarness.RunClean(Musteri).Code;
        Assert.Contains("OndaGridColumn(\"Bakiye\", \"Bakiye\", 130, global::Onda.OndaColumnKind.Money)", code);
        Assert.Contains("OndaGridColumn(\"Oran\", \"Oran\", 100, global::Onda.OndaColumnKind.Number)", code);
        Assert.Contains("OndaGridColumn(\"KayitTarihi\", \"Kayit tarihi\", 110, global::Onda.OndaColumnKind.Date)", code);
        Assert.Contains("OndaGridColumn(\"EFatura\", \"E-fatura\", 80, global::Onda.OndaColumnKind.Check)", code);
        Assert.Contains("OndaGridColumn(\"Durum\", \"Durum\", 110, global::Onda.OndaColumnKind.Badge)", code);
        Assert.Contains("OndaGridColumn(\"VadeGun\", \"Vade gun\", 100, global::Onda.OndaColumnKind.Number)", code);
    }

    [Fact]
    public void First_Text_Column_Fills_When_None_Is_Marked()
    {
        var code = GeneratorHarness.RunClean(Musteri).Code;
        Assert.Contains("OndaGridColumn(\"Unvan\", \"Ünvan\", 160, global::Onda.OndaColumnKind.Text) { Fill = true }", code);
        Assert.Single(code.Split('\n'), l => l.Contains("Fill = true"));
    }

    [Fact]
    public void OndaColumn_Options_Are_Emitted()
    {
        const string src = """
            using Onda;
            [OndaForm]
            public class Satir
            {
                [OndaColumn("Açıklama", Fill = true, Order = 2)] public string Aciklama { get; set; } = "";
                [OndaColumn(Header = "Tutar", Width = 150, Total = true, Format = "N2", Order = 1)] public decimal Miktar { get; set; }
                [OndaColumn(Hidden = true)] public string Not2 { get; set; } = "";
                [OndaColumn(Kind = OndaCellKind.Progress)] public int Ilerleme { get; set; }
            }
            """;
        var code = GeneratorHarness.RunClean(src).Code;
        Assert.Contains("OndaGridColumn(\"Miktar\", \"Tutar\", 150, global::Onda.OndaColumnKind.Number) { ShowTotal = true, Format = \"N2\" }", code);
        Assert.Contains("OndaGridColumn(\"Aciklama\", \"Açıklama\", 160, global::Onda.OndaColumnKind.Text) { Fill = true }", code);
        Assert.Contains("{ Visible = false }", code);
        Assert.Contains("global::Onda.OndaColumnKind.Progress", code);
        Assert.True(code.IndexOf("\"Miktar\"", StringComparison.Ordinal) < code.IndexOf("OndaGridColumn(\"Aciklama\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Password_Is_Not_Shown_As_Column()
    {
        var code = GeneratorHarness.RunClean("using Onda; [OndaForm] public class Kullanici { public string Ad { get; set; } = \"\"; public string Parola { get; set; } = \"\"; }").Code;
        Assert.Contains("c_Parola", code);
        Assert.DoesNotContain("OndaGridColumn(\"Parola\"", code);
    }

    // ---------------- tanılar ----------------

    [Fact]
    public void ONDA001_Unsupported_Type_With_Field_Attribute()
    {
        var run = GeneratorHarness.Run("using Onda; using System.Collections.Generic; [OndaForm] public class K { public string Ad { get; set; } = \"\"; [OndaField] public List<string> Etiketler { get; set; } = new(); }");
        Assert.Contains("ONDA001", run.Ids);
        Assert.DoesNotContain("c_Etiketler", run.Code);
    }

    [Fact]
    public void Unsupported_Type_Without_Attribute_Is_Skipped_Silently()
    {
        var run = GeneratorHarness.RunClean("using Onda; using System.Collections.Generic; [OndaForm] public class K { public string Ad { get; set; } = \"\"; public List<string> Etiketler { get; set; } = new(); }");
        Assert.DoesNotContain("Etiketler", run.Code);
    }

    [Fact]
    public void ONDA002_Choice_Without_Choices()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { public string Ad { get; set; } = \"\"; [OndaField(Kind = OndaFieldKind.Choice)] public string Sehir { get; set; } = \"\"; }");
        Assert.Contains("ONDA002", run.Ids);
    }

    [Fact]
    public void ONDA003_Duplicate_Order()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { [OndaField(Order = 1)] public string A { get; set; } = \"\"; [OndaField(Order = 1)] public string B { get; set; } = \"\"; }");
        var d = Assert.Single(run.GeneratorDiagnostics, x => x.Id == "ONDA003");
        Assert.Contains("'A' and 'B'", d.GetMessage());
        Assert.DoesNotContain(run.CompileProblems, p => p.Id != "ONDA003");
    }

    [Fact]
    public void ONDA004_Field_Without_Setter_Is_ReadOnly()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { public string Ad { get; set; } = \"\"; [OndaField] public string Kod { get; } = \"\"; }");
        Assert.Contains("ONDA004", run.Ids);
        Assert.Contains("ReadOnly = true", run.Code);
        Assert.Contains("x => x.Kod, (x, v) => { }", run.Code);
        Assert.True(run.CompileProblems.All(p => p.Id == "ONDA004"), string.Join("\n", run.CompileProblems));
    }

    [Fact]
    public void ONDA004_Not_Reported_When_ReadOnly_Is_Explicit()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { public string Ad { get; set; } = \"\"; [OndaField(ReadOnly = true)] public string Kod { get; } = \"\"; }");
        Assert.DoesNotContain("ONDA004", run.Ids);
    }

    [Fact]
    public void ONDA005_Kind_Mismatch_For_Field_And_Column()
    {
        var run = GeneratorHarness.Run("""
            using Onda;
            [OndaForm] public class K
            {
                public string Ad { get; set; } = "";
                [OndaField(Kind = OndaFieldKind.Date)] public string Tarih { get; set; } = "";
                [OndaColumn(Kind = OndaCellKind.Check)] public int Adet { get; set; }
            }
            """);
        Assert.Equal(2, run.Ids.Count(i => i == "ONDA005"));
    }

    [Fact]
    public void ONDA006_Columns_Out_Of_Range_Is_Clamped()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm(Columns = 9)] public class K { public string Ad { get; set; } = \"\"; }");
        Assert.Contains("ONDA006", run.Ids);
        Assert.Contains("f.Width = f.DeviceDpi * 1040 / 96;", run.Code);
    }

    [Fact]
    public void ONDA007_Generic_Class_Is_Rejected()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K<T> { public string Ad { get; set; } = \"\"; }");
        Assert.Contains("ONDA007", run.Ids);
        Assert.Empty(run.Sources);
    }

    [Fact]
    public void ONDA007_Private_Nested_Class_Is_Rejected()
    {
        var run = GeneratorHarness.Run("using Onda; public class Dis { [OndaForm] private class K { public string Ad { get; set; } = \"\"; } }");
        Assert.Contains("ONDA007", run.Ids);
    }

    [Fact]
    public void ONDA008_Choices_On_Text_Field_Are_Ignored()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { [OndaField(Choices = new[] { \"a\" })] public string Ad { get; set; } = \"\"; }");
        Assert.Contains("ONDA008", run.Ids);
    }

    [Fact]
    public void ONDA009_Enum_Choices_Count_Mismatch_Uses_Member_Names()
    {
        var run = GeneratorHarness.Run("using Onda; public enum E { A, B } [OndaForm] public class K { [OndaField(Choices = new[] { \"x\" })] public E Deger { get; set; } }");
        Assert.Contains("ONDA009", run.Ids);
        Assert.Contains("new object[] { \"A\", \"B\" }", run.Code);
    }

    [Fact]
    public void ONDA011_No_Editable_Properties()
    {
        var run = GeneratorHarness.Run("using Onda; [OndaForm] public class K { public string Kod => \"x\"; }");
        Assert.Contains("ONDA011", run.Ids);
    }

    [Fact]
    public void Diagnostic_Descriptors_Have_Unique_Ids()
    {
        var ids = OndaDiagnostics.All.Select(d => d.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.StartsWith("ONDA0", id));
    }

    // ---------------- Core ile tutarlılık ----------------

    [Fact]
    public void Generator_Enums_Mirror_Core_Enums()
    {
        Assert.Equal(Enum.GetNames(typeof(OndaFieldKind)), Enum.GetNames(typeof(FieldKind)));
        Assert.Equal(Enum.GetNames(typeof(OndaCellKind)), Enum.GetNames(typeof(CellKind)));
    }

    [Theory]
    [InlineData("DogumTarihi", "Dogum tarihi")]
    [InlineData("IBAN", "IBAN")]
    [InlineData("TCKNNo", "TCKN no")]
    [InlineData("Adres2", "Adres 2")]
    [InlineData("vade_gun", "vade gun")]
    [InlineData("Ad", "Ad")]
    [InlineData("EPosta", "E-posta")]
    public void Humanize_Splits_Pascal_Case(string name, string expected) => Assert.Equal(expected, Naming.Humanize(name));

    [Theory]
    [InlineData("SatisTutari", true)]
    [InlineData("BirimFiyat", true)]
    [InlineData("Balance", true)]
    [InlineData("Oran", false)]
    [InlineData("Miktar", false)]
    public void Money_Name_Heuristic(string name, bool money) => Assert.Equal(money, Naming.IsMoneyName(name));

    // ---------------- çalışma anı ----------------

    [Fact]
    public void Runtime_Configure_Builds_Grid_Columns()
    {
        var asm = GeneratorHarness.RunClean(Musteri).Load();
        var form = asm.GetType("Demo.MusteriOndaForm")!;
        var grid = new OndaGrid();
        form.GetMethod("Configure", new[] { typeof(OndaGrid) })!.Invoke(null, new object[] { grid });
        Assert.Equal("Unvan", grid.Columns[0].Field);
        Assert.True(grid.Columns[0].Fill);
        var bakiye = grid.Columns.Single(c => c.Field == "Bakiye");
        Assert.Equal(OndaColumnKind.Money, bakiye.Kind);
        Assert.DoesNotContain(grid.Columns, c => c.Field == "Gizli");

        var list = new OndaListView();
        form.GetMethod("Configure", new[] { typeof(OndaListView) })!.Invoke(null, new object[] { list });
        Assert.Equal(grid.Columns.Count, list.Grid.Columns.Count);
    }

    [Fact]
    public void Runtime_Build_Loads_Values_And_Save_Converts_Back()
    {
        var asm = GeneratorHarness.RunClean(Musteri).Load();
        var type = asm.GetType("Demo.Musteri")!;
        var item = Activator.CreateInstance(type)!;
        type.GetProperty("Unvan")!.SetValue(item, "Önder Yazılım");
        type.GetProperty("VadeGun")!.SetValue(item, 30);
        type.GetProperty("KayitTarihi")!.SetValue(item, new DateTime(2026, 1, 15));
        type.GetProperty("Durum")!.SetValue(item, Enum.Parse(type.Assembly.GetType("Demo.Durum")!, "Pasif"));

        var formType = typeof(OndaEditForm<>).MakeGenericType(type);
        using var form = (Form)Activator.CreateInstance(formType, item, false)!;
        asm.GetType("Demo.MusteriOndaForm")!.GetMethod("Build")!.Invoke(null, new object[] { form });

        var boxes = Descendants(form).OfType<OndaTextBox>().ToList();
        var unvan = boxes.Single(b => b.Label == "Ünvan");
        Assert.Equal("Önder Yazılım", unvan.Text);
        var vade = boxes.Single(b => b.Label == "Vade gun");
        Assert.Equal("30", vade.Text);
        var durum = Descendants(form).OfType<OndaComboBox>().Single(c => c.Label == "Durum");
        Assert.Equal("Pasif", durum.SelectedItem);

        // değiştir ve kaydet: metin → int, seçim → enum
        vade.Text = "45";
        durum.SelectedItem = "Riskli";
        var trySave = formType.GetMethod("TrySave", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.True((bool)trySave.Invoke(form, null)!);
        Assert.Equal(45, type.GetProperty("VadeGun")!.GetValue(item));
        Assert.Equal("Riskli", type.GetProperty("Durum")!.GetValue(item)!.ToString());
        Assert.Equal("Önder Yazılım", type.GetProperty("Unvan")!.GetValue(item));
    }

    static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control c in root.Controls)
        {
            yield return c;
            foreach (var d in Descendants(c)) yield return d;
        }
    }
}
