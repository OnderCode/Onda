using System.ComponentModel;
using System.Globalization;
using Xunit;

namespace Onda.Tests;

public sealed class Musteri
{
    public string Ad { get; set; } = "";
    public string Sehir { get; set; } = "";
    public decimal? Limit { get; set; }
    public DateTime? Tarih { get; set; }
    public bool Aktif { get; set; }
}

/// <summary>Hazır CRUD iskeletleri: bağlama, değişiklik takibi, kaydet/iptal, liste düğmeleri. Pencere gösterilmez.</summary>
public class CrudTests
{
    public CrudTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    sealed class TestForm(Musteri m) : OndaEditForm<Musteri>(m)
    {
        public bool Save() => TrySave();
    }

    static (TestForm f, OndaTextBox ad, OndaTextBox limit, OndaDatePicker tarih, OndaSwitch aktif, OndaComboBox sehir) Make(Musteri m)
    {
        var f = new TestForm(m) { Title = "Müşteri" };
        var ad = new OndaTextBox { Label = "Ad", Required = true };
        var limit = new OndaTextBox { Label = "Limit", Kind = OndaInputKind.Money };
        var tarih = new OndaDatePicker { Label = "Tarih" };
        var aktif = new OndaSwitch { Text = "Aktif" };
        var sehir = new OndaComboBox { Label = "Şehir" };
        sehir.Items.Add("İzmir");
        sehir.Items.Add("Ankara");
        f.AddRow(f.Bind(ad, x => x.Ad, (x, v) => x.Ad = v ?? ""));
        f.AddRow(f.Bind(limit, x => x.Limit, (x, v) => x.Limit = v), f.Bind(tarih, x => x.Tarih, (x, v) => x.Tarih = v));
        f.AddRow(f.Bind(aktif, x => x.Aktif, (x, v) => x.Aktif = v), f.Bind(sehir, x => x.Sehir, (x, v) => x.Sehir = v ?? ""));
        return (f, ad, limit, tarih, aktif, sehir);
    }

    static Musteri Sample() => new() { Ad = "Aksoy Ltd.", Sehir = "İzmir", Limit = 1500m, Tarih = new DateTime(2025, 3, 5), Aktif = true };

    [Fact]
    public void Bind_FillsControls()
    {
        var (f, ad, limit, tarih, aktif, sehir) = Make(Sample());
        Assert.Equal("Aksoy Ltd.", ad.Text);
        Assert.Equal(1500m, limit.Number);
        Assert.Equal(new DateTime(2025, 3, 5), tarih.Value);
        Assert.True(aktif.Checked);
        Assert.Equal("İzmir", sehir.SelectedItem);
        Assert.False(f.IsDirty);
        Assert.Equal("Müşteri", f.Text);
    }

    [Fact]
    public void ChangingAField_MakesFormDirty_AndMarksTitle()
    {
        var (f, ad, _, _, _, _) = Make(Sample());
        ad.Text = "Yeni ad";
        Assert.True(f.IsDirty);
        Assert.Contains("•", f.Text);
        ad.Text = "Aksoy Ltd.";
        Assert.False(f.IsDirty);
        Assert.DoesNotContain("•", f.Text);
    }

    [Fact]
    public void EachControlType_TriggersDirty()
    {
        var (f, _, limit, tarih, aktif, sehir) = Make(Sample());
        limit.Number = 99m; Assert.True(f.IsDirty); f.Reload(); Assert.False(f.IsDirty);
        tarih.Value = new DateTime(2026, 1, 1); Assert.True(f.IsDirty); f.Reload(); Assert.False(f.IsDirty);
        aktif.Checked = false; Assert.True(f.IsDirty); f.Reload(); Assert.False(f.IsDirty);
        sehir.SelectedItem = "Ankara"; Assert.True(f.IsDirty);
    }

    [Fact]
    public void TrySave_WritesValuesToItem()
    {
        var m = Sample();
        var (f, ad, limit, tarih, aktif, sehir) = Make(m);
        ad.Text = "  Kaya A.Ş. ";
        limit.Number = 2500.5m;
        tarih.Value = new DateTime(2026, 2, 3);
        aktif.Checked = false;
        sehir.SelectedItem = "Ankara";

        Assert.True(f.Save());
        Assert.Equal("Kaya A.Ş.", m.Ad);
        Assert.Equal(2500.5m, m.Limit);
        Assert.Equal(new DateTime(2026, 2, 3), m.Tarih);
        Assert.False(m.Aktif);
        Assert.Equal("Ankara", m.Sehir);
    }

    [Fact]
    public void NothingIsWritten_UntilSave()
    {
        var m = Sample();
        var (f, ad, _, _, aktif, _) = Make(m);
        ad.Text = "Başka";
        aktif.Checked = false;
        Assert.Equal("Aksoy Ltd.", m.Ad);
        Assert.True(m.Aktif);
        Assert.True(f.IsDirty);
    }

    [Fact]
    public void TrySave_FailsValidation_WhenRequiredIsEmpty()
    {
        var m = Sample();
        var (f, ad, _, _, _, _) = Make(m);
        ad.Text = "";
        Assert.False(f.Save());
        Assert.Equal("Aksoy Ltd.", m.Ad);
    }

    [Fact]
    public void Saving_CanBeCancelled()
    {
        var m = Sample();
        var (f, ad, _, _, _, _) = Make(m);
        int calls = 0;
        f.Saving += (_, e) => { calls++; e.Cancel = true; };
        ad.Text = "Değişti";
        Assert.False(f.Save());
        Assert.Equal(1, calls);
        Assert.Equal("Aksoy Ltd.", m.Ad);
    }

    // ---------------- OndaListView ----------------

    sealed class TestList : OndaListView
    {
        public bool Answer = true;
        protected override bool AskDelete() => Answer;
    }

    static TestList MakeList(out List<Musteri> data)
    {
        data = [Sample(), new Musteri { Ad = "Beta" }];
        var l = new TestList();
        l.Grid.Columns.Add(new OndaGridColumn("Ad", "Ad"));
        l.DataSource = data;
        return l;
    }

    [Fact]
    public void ListView_ButtonsDisabled_WithoutSelection()
    {
        var l = MakeList(out var data);
        l.SelectedItem = null;
        Assert.False(l.EditButton.Enabled);
        Assert.False(l.DeleteButton.Enabled);
        l.SelectedItem = data[0];
        Assert.True(l.EditButton.Enabled);
        Assert.True(l.DeleteButton.Enabled);
    }

    [Fact]
    public void ListView_RaisesEditRequested_ForSelection()
    {
        var l = MakeList(out var data);
        Musteri? got = null;
        l.EditRequested += (_, e) => got = (Musteri)e.Item;
        l.SelectedItem = null;
        l.PerformEdit();
        Assert.Null(got);
        l.SelectedItem = data[1];
        l.PerformEdit();
        Assert.Same(data[1], got);
    }

    [Fact]
    public void ListView_Delete_AsksFirst()
    {
        var l = MakeList(out var data);
        var deleted = new List<object>();
        l.DeleteRequested += (_, e) => { deleted.Add(e.Item); data.Remove((Musteri)e.Item); };
        l.SelectedItem = data[0];
        l.Answer = false;
        l.PerformDelete();
        Assert.Empty(deleted);
        l.Answer = true;
        l.PerformDelete();
        Assert.Single(deleted);
        Assert.Single(data);

        l.ConfirmDelete = false;
        l.Answer = false;
        l.SelectedItem = data[0];
        l.PerformDelete();
        Assert.Equal(2, deleted.Count);
    }

    [Fact]
    public void ListView_NewRequested_Fires()
    {
        var l = MakeList(out _);
        int n = 0;
        l.NewRequested += (_, _) => n++;
        l.PerformNew();
        Assert.Equal(1, n);
    }
}
