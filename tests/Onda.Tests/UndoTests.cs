using Xunit;

namespace Onda.Tests;

[Collection("Motion")]
public class UndoTests
{
    sealed class Clock
    {
        public DateTime Now = new(2026, 12, 3, 14, 0, 0);
        public void Add(int ms) => Now = Now.AddMilliseconds(ms);
    }

    static (OndaUndoStack Stack, Clock Clock) Make()
    {
        var c = new Clock();
        return (new OndaUndoStack { Clock = () => c.Now }, c);
    }

    // Değeri değiştirip komutu kaydeden küçük yardımcı
    sealed class Box { public string Value = ""; }

    static void Set(OndaUndoStack s, Box b, string v, object? key = null, string name = "Değer")
    {
        var old = b.Value;
        b.Value = v;
        s.Record(new OndaUndoCommand(name, () => b.Value = old, () => b.Value = v, key));
    }

    // ---- Yığın ----

    [Fact]
    public void Do_uygular_geri_alir_ve_yineler()
    {
        var (s, _) = Make();
        var b = new Box();
        s.Do(new OndaUndoCommand("Ad", () => b.Value = "", () => b.Value = "x"));
        Assert.Equal("x", b.Value);
        Assert.True(s.CanUndo); Assert.False(s.CanRedo);
        Assert.True(s.Undo());
        Assert.Equal("", b.Value);
        Assert.True(s.CanRedo);
        Assert.True(s.Redo());
        Assert.Equal("x", b.Value);
    }

    [Fact]
    public void Bos_yigin_geri_alma_false_doner()
    {
        var (s, _) = Make();
        Assert.False(s.Undo());
        Assert.False(s.Redo());
    }

    [Fact]
    public void Yeni_degisiklik_yinele_listesini_siler()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a"); Set(s, b, "b", name: "ikinci");
        s.Undo();
        Assert.True(s.CanRedo);
        Set(s, b, "c", name: "üçüncü");
        Assert.False(s.CanRedo);
    }

    [Fact]
    public void Undo_ve_redo_metinleri_adi_icerir()
    {
        var (s, _) = Make();
        var b = new Box();
        Assert.Equal("Geri al", s.UndoText);
        Set(s, b, "a", name: "Ünvan değişikliği");
        Assert.Equal("Geri al: Ünvan değişikliği", s.UndoText);
        s.Undo();
        Assert.Equal("Yinele: Ünvan değişikliği", s.RedoText);
        Assert.Equal("Geri al", s.UndoText);
    }

    [Fact]
    public void Changed_her_degisiklikte_tetiklenir()
    {
        var (s, _) = Make();
        int n = 0;
        s.Changed += (_, _) => n++;
        var b = new Box();
        Set(s, b, "a");
        s.Undo(); s.Redo(); s.MarkSaved(); s.Clear();
        Assert.Equal(5, n);
    }

    // ---- Birleştirme ----

    [Fact]
    public void Ayni_anahtar_pencere_icinde_tek_adim_olur()
    {
        var (s, c) = Make();
        var b = new Box();
        Set(s, b, "A", "alan"); c.Add(200);
        Set(s, b, "Al", "alan"); c.Add(200);
        Set(s, b, "Ali", "alan");
        Assert.Equal(1, s.UndoCount);
        s.Undo();
        Assert.Equal("", b.Value);
        s.Redo();
        Assert.Equal("Ali", b.Value);
    }

    [Fact]
    public void Pencere_dolunca_yeni_adim_acilir()
    {
        var (s, c) = Make();
        var b = new Box();
        Set(s, b, "A", "alan"); c.Add(900);
        Set(s, b, "AB", "alan");
        Assert.Equal(2, s.UndoCount);
        s.Undo();
        Assert.Equal("A", b.Value);
    }

    [Fact]
    public void Farkli_anahtar_birlesmez()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "A", "bir"); Set(s, b, "B", "iki");
        Assert.Equal(2, s.UndoCount);
    }

    [Fact]
    public void MergeWindow_sifir_birlestirmeyi_kapatir()
    {
        var (s, _) = Make();
        s.MergeWindow = TimeSpan.Zero;
        var b = new Box();
        Set(s, b, "A", "alan"); Set(s, b, "AB", "alan");
        Assert.Equal(2, s.UndoCount);
    }

    [Fact]
    public void Geri_aldiktan_sonra_gelen_yazi_eskisiyle_birlesmez()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "A", "alan");
        s.Undo(); s.Redo();
        Set(s, b, "AB", "alan");
        Assert.Equal(2, s.UndoCount);
    }

    // ---- Grup ----

    [Fact]
    public void Grup_tek_adimda_geri_alinir()
    {
        var (s, _) = Make();
        var b = new Box(); var d = new Box();
        using (s.BeginGroup("Toplu"))
        {
            Set(s, b, "1"); Set(s, d, "2");
        }
        Assert.Equal(1, s.UndoCount);
        Assert.Equal("Geri al: Toplu", s.UndoText);
        s.Undo();
        Assert.Equal("", b.Value); Assert.Equal("", d.Value);
        s.Redo();
        Assert.Equal("1", b.Value); Assert.Equal("2", d.Value);
    }

    [Fact]
    public void Bos_grup_gecmise_eklenmez()
    {
        var (s, _) = Make();
        using (s.BeginGroup("Hiçbir şey")) { }
        Assert.False(s.CanUndo);
    }

    [Fact]
    public void Ic_ice_gruplar_en_disa_katilir()
    {
        var (s, _) = Make();
        var b = new Box();
        s.BeginGroup("Dış");
        Set(s, b, "1");
        s.BeginGroup("İç");
        Set(s, b, "2");
        s.EndGroup();
        s.EndGroup();
        Assert.Equal(1, s.UndoCount);
        s.Undo();
        Assert.Equal("", b.Value);
    }

    [Fact]
    public void Grup_aciksa_geri_alma_pasif()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "1");
        using (s.BeginGroup("G"))
        {
            Assert.False(s.CanUndo);
            Set(s, b, "2");
        }
        Assert.True(s.CanUndo);
    }

    // ---- Sınır ----

    [Fact]
    public void Limit_en_eski_adimi_atar()
    {
        var (s, _) = Make();
        s.Limit = 3;
        var b = new Box();
        for (int i = 1; i <= 5; i++) Set(s, b, i.ToString(), name: "adım " + i);
        Assert.Equal(3, s.UndoCount);
        s.Undo(); s.Undo(); s.Undo();
        Assert.Equal("2", b.Value);
        Assert.False(s.CanUndo);
    }

    [Fact]
    public void Limit_kuculunce_hemen_uygulanir()
    {
        var (s, _) = Make();
        var b = new Box();
        for (int i = 0; i < 10; i++) Set(s, b, "v" + i);
        s.Limit = 4;
        Assert.Equal(4, s.UndoCount);
        s.Limit = 0;
        Assert.Equal(1, s.Limit);
    }

    // ---- Kirli işareti ----

    [Fact]
    public void Kirli_isareti_kayit_noktasina_donunce_kalkar()
    {
        var (s, _) = Make();
        var b = new Box();
        Assert.False(s.IsDirty);
        Set(s, b, "a");
        Assert.True(s.IsDirty);
        s.MarkSaved();
        Assert.False(s.IsDirty);
        Set(s, b, "ab", name: "ikinci");
        Assert.True(s.IsDirty);
        s.Undo();
        Assert.False(s.IsDirty);
        s.Undo();
        Assert.True(s.IsDirty);
        s.Redo();
        Assert.False(s.IsDirty);
    }

    [Fact]
    public void Kayittan_sonra_ayni_alana_yazmak_kayitla_birlesmez()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a", "alan");
        s.MarkSaved();
        Set(s, b, "ab", "alan");
        Assert.True(s.IsDirty);
        Assert.Equal(2, s.UndoCount);
    }

    [Fact]
    public void Kayit_noktasinin_ilerisi_silinirse_kirli_kalir()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a", name: "1"); Set(s, b, "b", name: "2");
        s.MarkSaved();
        s.Undo();
        Set(s, b, "c", name: "3");     // kayıtlı durum artık ulaşılamaz
        Assert.True(s.IsDirty);
        s.Undo();
        Assert.True(s.IsDirty);
    }

    [Fact]
    public void Limit_kayit_noktasini_atarsa_kirli_olur()
    {
        var (s, _) = Make();
        s.Limit = 2;
        var b = new Box();
        Set(s, b, "a", name: "1");
        s.MarkSaved();
        Set(s, b, "b", name: "2"); Set(s, b, "c", name: "3"); Set(s, b, "d", name: "4");
        s.Undo(); s.Undo();
        Assert.True(s.IsDirty);
    }

    [Fact]
    public void Clear_kirli_durumu_korur()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a");
        s.Clear();
        Assert.False(s.CanUndo);
        Assert.True(s.IsDirty);
        s.MarkSaved();
        s.Clear();
        Assert.False(s.IsDirty);
    }

    [Fact]
    public void Geri_alma_sirasinda_kayit_yapilmaz()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a");
        var extra = new OndaUndoCommand("fazla", () => { }, () => { });
        var inner = new OndaUndoCommand("dış", () => s.Record(extra), () => { });
        s.Do(inner);
        s.Undo();                       // Undo içinde Record çağrısı yok sayılır
        Assert.Equal(1, s.UndoCount);
        Assert.Equal(1, s.RedoCount);
    }

    [Fact]
    public void Gecmis_listesi_geri_alinanlari_isaretler()
    {
        var (s, _) = Make();
        var b = new Box();
        Set(s, b, "a", name: "bir"); Set(s, b, "b", name: "iki");
        s.Undo();
        var h = s.History;
        Assert.Equal(2, h.Count);
        Assert.Equal("bir", h[0].Name); Assert.False(h[0].IsUndone);
        Assert.Equal("iki", h[1].Name); Assert.True(h[1].IsUndone);
    }

    // ---- Kontrol entegrasyonu ----

    [Fact]
    public void Yazi_kutusu_degisikligi_kaydedilir_ve_geri_alinir()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ünvan", Text = "Eski" };
        root.Controls.Add(t);
        var (stack, clock) = Make();
        using var session = OndaUndo.Attach(root, stack);
        t.Text = "Yeni";
        Assert.Equal(1, stack.UndoCount);
        Assert.Equal("Geri al: Ünvan değişikliği", stack.UndoText);
        stack.Undo();
        Assert.Equal("Eski", t.Text);
        Assert.Equal(0, stack.UndoCount);       // geri yükleme yeniden kaydedilmedi
        Assert.Equal(1, stack.RedoCount);
        stack.Redo();
        Assert.Equal("Yeni", t.Text);
        Assert.Equal(1, stack.UndoCount);
        _ = clock;
    }

    [Fact]
    public void Ardisik_harfler_tek_adim_olur()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ad" };
        root.Controls.Add(t);
        var (stack, clock) = Make();
        using var session = OndaUndo.Attach(root, stack);
        t.Text = "A"; clock.Add(100);
        t.Text = "Al"; clock.Add(100);
        t.Text = "Ali";
        Assert.Equal(1, stack.UndoCount);
        stack.Undo();
        Assert.Equal("", t.Text);
    }

    [Fact]
    public void Onay_kutusu_anahtar_ve_secim_kutusu_izlenir()
    {
        var root = new Panel();
        var sw = new OndaSwitch { Text = "Aktif" };
        var cb = new OndaCheckBox { Text = "E-fatura" };
        var seg = new OndaSegmented { Items = new[] { "A", "B", "C" }, SelectedIndex = 0 };
        var combo = new OndaComboBox { Label = "Şehir" };
        combo.Items.Add("İzmir"); combo.Items.Add("Ankara");
        var rating = new OndaRating { Value = 2 };
        root.Controls.AddRange(new Control[] { sw, cb, seg, combo, rating });
        var (stack, _) = Make();
        stack.MergeWindow = TimeSpan.Zero;
        using var session = OndaUndo.Attach(root, stack);
        Assert.Equal(5, session.TrackedCount);

        sw.Checked = true; cb.Checked = true; seg.SelectedIndex = 2; combo.SelectedItem = "Ankara"; rating.Value = 4;
        Assert.Equal(5, stack.UndoCount);
        while (stack.CanUndo) stack.Undo();
        Assert.False(sw.Checked); Assert.False(cb.Checked);
        Assert.Equal(0, seg.SelectedIndex);
        Assert.Null(combo.SelectedItem);
        Assert.Equal(2f, rating.Value);
        while (stack.CanRedo) stack.Redo();
        Assert.True(sw.Checked); Assert.Equal(2, seg.SelectedIndex); Assert.Equal("Ankara", combo.SelectedItem);
    }

    [Fact]
    public void Sayi_tarih_ve_etiket_kutulari_izlenir()
    {
        var root = new Panel();
        var num = new OndaNumericUpDown { Label = "Limit", Minimum = 0, Maximum = 1000, DecimalPlaces = 0 };
        var date = new OndaDatePicker { Label = "Vade" };
        var tags = new OndaTagBox();
        root.Controls.AddRange(new Control[] { num, date, tags });
        var (stack, _) = Make();
        stack.MergeWindow = TimeSpan.Zero;
        using var session = OndaUndo.Attach(root, stack);
        num.Value = 250;
        date.Value = new DateTime(2026, 12, 31);
        tags.SetTags(new[] { "VIP", "İzmir" });
        Assert.True(stack.UndoCount >= 3);
        while (stack.CanUndo) stack.Undo();
        Assert.Equal(0m, num.Value); Assert.Null(date.Value); Assert.Empty(tags.Tags);
        while (stack.CanRedo) stack.Redo();
        Assert.Equal(250m, num.Value);
        Assert.Equal(new DateTime(2026, 12, 31), date.Value);
        Assert.Equal(new[] { "VIP", "İzmir" }, tags.Tags.ToArray());
    }

    [Fact]
    public void Suppress_icindeki_degisiklikler_kaydedilmez()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ad" };
        root.Controls.Add(t);
        var (stack, _) = Make();
        using var session = OndaUndo.Attach(root, stack);
        using (session.Suppress()) t.Text = "Koddan";
        Assert.False(stack.CanUndo);
        t.Text = "Kullanıcı";
        stack.Undo();
        Assert.Equal("Koddan", t.Text);       // başlangıç değeri Suppress sonrası güncellendi
    }

    [Fact]
    public void Enabled_false_iken_kayit_yapilmaz()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ad" };
        root.Controls.Add(t);
        var (stack, _) = Make();
        using var session = OndaUndo.Attach(root, stack);
        session.Enabled = false;
        t.Text = "x";
        Assert.False(stack.CanUndo);
        session.Enabled = true;
        t.Text = "y";
        stack.Undo();
        Assert.Equal("x", t.Text);
    }

    [Fact]
    public void Sonradan_eklenen_kontrol_de_izlenir()
    {
        var root = new Panel();
        var (stack, _) = Make();
        using var session = OndaUndo.Attach(root, stack);
        var t = new OndaTextBox { Label = "Geç" };
        root.Controls.Add(t);
        Assert.Equal(1, session.TrackedCount);
        t.Text = "a";
        Assert.True(stack.CanUndo);
        root.Controls.Remove(t);
        Assert.Equal(0, session.TrackedCount);
    }

    [Fact]
    public void Kisayollar_geri_al_ve_yinele()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ad" };
        root.Controls.Add(t);
        var (stack, _) = Make();
        using var session = OndaUndo.Attach(root, stack);
        t.Text = "a";
        Assert.True(session.HandleShortcut(Keys.Control | Keys.Z));
        Assert.Equal("", t.Text);
        Assert.True(session.HandleShortcut(Keys.Control | Keys.Y));
        Assert.Equal("a", t.Text);
        session.HandleShortcut(Keys.Control | Keys.Z);
        Assert.True(session.HandleShortcut(Keys.Control | Keys.Shift | Keys.Z));
        Assert.Equal("a", t.Text);
        Assert.False(session.HandleShortcut(Keys.Z));
        Assert.False(session.HandleShortcut(Keys.Control | Keys.A));
    }

    [Fact]
    public void Onda_disi_duz_metin_kutusu_kendi_geri_almasini_korur()
    {
        var root = new Panel();
        var plain = new TextBox();
        root.Controls.Add(plain);
        var (stack, _) = Make();
        using var session = OndaUndo.Attach(root, stack);
        Assert.False(session.HandleShortcut(Keys.Control | Keys.Z, plain));
    }

    [Fact]
    public void Dispose_sonrasi_izleme_durur()
    {
        var root = new Panel();
        var t = new OndaTextBox { Label = "Ad" };
        root.Controls.Add(t);
        var (stack, _) = Make();
        var session = OndaUndo.Attach(root, stack);
        session.Dispose();
        t.Text = "x";
        Assert.False(stack.CanUndo);
        Assert.False(session.HandleShortcut(Keys.Control | Keys.Z));
    }

    // ---- Düğmeler ----

    [Fact]
    public void BindButtons_etkinligi_yigina_gore_ayarlar()
    {
        var undo = new OndaButton(); var redo = new OndaButton();
        var (s, _) = Make();
        using var bind = OndaUndo.BindButtons(undo, redo, s);
        Assert.False(undo.Enabled); Assert.False(redo.Enabled);
        var b = new Box();
        Set(s, b, "a");
        Assert.True(undo.Enabled); Assert.False(redo.Enabled);
        undo.PerformClick();
        Assert.Equal("", b.Value);
        Assert.False(undo.Enabled); Assert.True(redo.Enabled);
    }

    [Fact]
    public void BindButtons_arac_cubugu_ipucunu_gunceller()
    {
        var undo = new OndaToolbarButton { Action = OndaAction.Undo };
        var redo = new OndaToolbarButton { Action = OndaAction.Redo };
        var (s, _) = Make();
        using var bind = OndaUndo.BindButtons(undo, redo, s);
        Assert.False(undo.Enabled);
        var b = new Box();
        Set(s, b, "a", name: "Ünvan değişikliği");
        Assert.True(undo.Enabled);
        Assert.Equal("Geri al: Ünvan değişikliği", undo.Hint);
        bind.Dispose();
        s.Undo();
        Assert.True(undo.Enabled);       // bağ kalktı: artık güncellenmez
    }

    [Fact]
    public void Undo_ve_Redo_eylemlerinin_metni_ve_ikonu_var()
    {
        var u = OndaActions.Get(OndaAction.Undo);
        var r = OndaActions.Get(OndaAction.Redo);
        Assert.Equal("Geri al", u.Text); Assert.Equal("Yinele", r.Text);
        Assert.NotEqual("", u.Icon); Assert.NotEqual("", r.Icon);
    }

    // ---- Düzenleme formu ----

    sealed class Person { public string Name { get; set; } = "Ali"; }

    sealed class TestForm(Person p) : OndaEditForm<Person>(p)
    {
        public bool Dirty => IsDirty;
    }

    [Fact]
    public void EditForm_geri_alinca_kirli_isareti_kalkar()
    {
        var p = new Person();
        using var f = new TestForm(p);
        var box = f.Bind(new OndaTextBox { Label = "Ad" }, x => x.Name, (x, v) => x.Name = v ?? "");
        f.AddRow(box);
        Assert.False(f.Dirty);
        box.Text = "Veli";
        Assert.True(f.Dirty);
        Assert.True(f.UndoStack.CanUndo);
        f.UndoStack.Undo();
        Assert.Equal("Ali", box.Text);
        Assert.False(f.Dirty);
        Assert.False(f.UndoStack.IsDirty);
    }

    [Fact]
    public void EditForm_yukleme_geri_alinabilir_adim_olmaz()
    {
        var p = new Person();
        using var f = new TestForm(p);
        var box = f.Bind(new OndaTextBox { Label = "Ad" }, x => x.Name, (x, v) => x.Name = v ?? "");
        f.AddRow(box);
        p.Name = "Başka";
        f.Reload();
        Assert.False(f.UndoStack.CanUndo);
        Assert.Equal("Başka", box.Text);
    }

    [Fact]
    public void EditForm_EnableUndo_kapaliyken_kayit_yapilmaz()
    {
        var p = new Person();
        using var f = new TestForm(p) { EnableUndo = false };
        var box = f.Bind(new OndaTextBox { Label = "Ad" }, x => x.Name, (x, v) => x.Name = v ?? "");
        f.AddRow(box);
        box.Text = "Veli";
        Assert.False(f.UndoStack.CanUndo);
        f.EnableUndo = true;
        box.Text = "Selim";
        Assert.True(f.UndoStack.CanUndo);
    }
}
