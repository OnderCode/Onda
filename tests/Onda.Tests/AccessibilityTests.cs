using Xunit;

namespace Onda.Tests;

/// <summary>Ekran okuyucu (UI Automation / MSAA) nesneleri: rol, ad, durum, çocuklar. Form gösterilmez.</summary>
public class AccessibilityTests
{
    static bool Has(AccessibleObject a, AccessibleStates s) => (a.State & s) == s;

    [Fact]
    public void Button_is_pushbutton_with_text_and_default_action()
    {
        var b = new OndaButton { Text = "Kaydet" };
        var a = b.AccessibilityObject;
        Assert.Equal(AccessibleRole.PushButton, a.Role);
        Assert.Equal("Kaydet", a.Name);
        Assert.False(string.IsNullOrEmpty(a.DefaultAction));
        Assert.True(Has(a, AccessibleStates.Focusable));
        b.Enabled = false;
        Assert.True(Has(a, AccessibleStates.Unavailable));
    }

    [Fact]
    public void Button_action_gives_name_and_explicit_AccessibleName_wins()
    {
        var b = new OndaButton { Action = OndaAction.Save };
        Assert.False(string.IsNullOrEmpty(b.AccessibilityObject.Name));
        b.AccessibleName = "Siparişi kaydet";
        Assert.Equal("Siparişi kaydet", b.AccessibilityObject.Name);
    }

    [Fact]
    public void Button_default_action_clicks()
    {
        var b = new OndaButton { Text = "Tamam" };
        int n = 0;
        b.Click += (_, _) => n++;
        b.AccessibilityObject.DoDefaultAction();
        Assert.Equal(1, n);
    }

    [Fact]
    public void CheckBox_exposes_checked_state_and_toggles()
    {
        var c = new OndaCheckBox { Text = "KDV dahil" };
        var a = c.AccessibilityObject;
        Assert.Equal(AccessibleRole.CheckButton, a.Role);
        Assert.Equal("KDV dahil", a.Name);
        Assert.False(Has(a, AccessibleStates.Checked));
        c.Checked = true;
        Assert.True(Has(a, AccessibleStates.Checked));
        a.DoDefaultAction();
        Assert.False(c.Checked);
    }

    [Fact]
    public void Switch_is_checkbutton_and_radio_is_radiobutton()
    {
        var s = new OndaSwitch { Text = "Aktif", Checked = true };
        Assert.Equal(AccessibleRole.CheckButton, s.AccessibilityObject.Role);
        Assert.True(Has(s.AccessibilityObject, AccessibleStates.Checked));

        var r = new OndaRadio { Text = "Nakit" };
        Assert.Equal(AccessibleRole.RadioButton, r.AccessibilityObject.Role);
        r.AccessibilityObject.DoDefaultAction();
        Assert.True(r.Checked);
    }

    [Fact]
    public void Segmented_is_tablist_with_selected_child()
    {
        var s = new OndaSegmented { Items = new[] { "Tümü", "Aktif", "Pasif" } };
        s.SelectedIndex = 1;
        var a = s.AccessibilityObject;
        Assert.Equal(AccessibleRole.PageTabList, a.Role);
        Assert.Equal(3, a.GetChildCount());
        Assert.Equal(AccessibleRole.PageTab, a.GetChild(0)!.Role);
        Assert.Equal("Aktif", a.GetChild(1)!.Name);
        Assert.True(Has(a.GetChild(1)!, AccessibleStates.Selected));
        Assert.False(Has(a.GetChild(0)!, AccessibleStates.Selected));
        a.GetChild(2)!.DoDefaultAction();
        Assert.Equal(2, s.SelectedIndex);
    }

    [Fact]
    public void Tabs_expose_pagetabs_and_selection()
    {
        var t = new OndaTabs { Size = new Size(400, 200) };
        t.TabPages.Add(new OndaTabPage("Genel"));
        t.TabPages.Add(new OndaTabPage("Fiyat") { Badge = "3" });
        var a = t.AccessibilityObject;
        Assert.Equal(AccessibleRole.PageTabList, a.Role);
        Assert.Equal(2, a.GetChildCount());
        Assert.Equal("Genel", a.GetChild(0)!.Name);
        Assert.Contains("3", a.GetChild(1)!.Name);
        Assert.True(Has(a.GetChild(0)!, AccessibleStates.Selected));
        t.SelectedIndex = 1;
        Assert.True(Has(a.GetChild(1)!, AccessibleStates.Selected));
        Assert.False(Has(a.GetChild(0)!, AccessibleStates.Selected));
        Assert.Equal("Fiyat", a.Value);
    }

    [Fact]
    public void Tree_exposes_outline_items_with_expanded_state_and_level()
    {
        var t = new OndaTreeView { Size = new Size(300, 400), CheckBoxes = true };
        var kasa = t.Nodes.Add("100 Kasa");
        kasa.Children.Add("100.01 TL Kasası");
        t.Nodes.Add("120 Alıcılar");
        var a = t.AccessibilityObject;
        Assert.Equal(AccessibleRole.Outline, a.Role);
        Assert.Equal(2, a.GetChildCount());
        var first = a.GetChild(0)!;
        Assert.Equal(AccessibleRole.OutlineItem, first.Role);
        Assert.Equal("100 Kasa", first.Name);
        Assert.True(Has(first, AccessibleStates.Collapsed));
        Assert.Equal("1", first.Value);

        kasa.Expanded = true;
        Assert.Equal(3, a.GetChildCount());
        Assert.True(Has(a.GetChild(0)!, AccessibleStates.Expanded));
        Assert.Equal("2", a.GetChild(1)!.Value);

        t.SelectedNode = kasa;
        Assert.True(Has(a.GetChild(0)!, AccessibleStates.Selected | AccessibleStates.Focused));
        kasa.Checked = true;
        Assert.True(Has(a.GetChild(0)!, AccessibleStates.Checked));
    }

    [Fact]
    public void Tree_child_default_action_toggles_expansion()
    {
        var t = new OndaTreeView { Size = new Size(300, 400) };
        var n = t.Nodes.Add("Hesaplar");
        n.Children.Add("Alt");
        var c = t.AccessibilityObject.GetChild(0)!;
        c.DoDefaultAction();
        Assert.True(n.Expanded);
    }

    [Fact]
    public void Grid_rows_are_named_by_visible_cell_texts()
    {
        var g = new OndaGrid { Size = new Size(600, 300) };
        g.Columns.Add(new OndaGridColumn("Ad", "Ürün"));
        g.Columns.Add(new OndaGridColumn("Stok", "Stok", 80, OndaColumnKind.Number));
        g.DataSource = new List<Urun>
        {
            new() { Ad = "Defter", Sehir = "İzmir", Fiyat = 45m, Stok = 12 },
            new() { Ad = "Silgi", Sehir = "Bursa", Fiyat = 3m, Stok = 120 },
        };
        var a = g.AccessibilityObject;
        Assert.Equal(AccessibleRole.Table, a.Role);
        Assert.Equal(2, a.GetChildCount());
        var r0 = a.GetChild(0)!;
        Assert.Equal(AccessibleRole.Row, r0.Role);
        Assert.Equal("Defter, 12", r0.Name);
        Assert.Equal("Silgi, 120", a.GetChild(1)!.Name);

        g.SelectedIndex = 1;
        Assert.True(Has(a.GetChild(1)!, AccessibleStates.Selected | AccessibleStates.Focused));
        Assert.False(Has(a.GetChild(0)!, AccessibleStates.Selected));
        a.GetChild(0)!.DoDefaultAction();
        Assert.Equal(0, g.SelectedIndex);
    }

    [Fact]
    public void Toolbar_exposes_buttons()
    {
        var tb = new OndaToolbar { Width = 600 };
        tb.AddButton("Yeni");
        tb.AddSeparator();
        var del = tb.AddButton("Sil");
        del.Enabled = false;
        int clicked = 0;
        tb.ItemClicked += (_, _) => clicked++;
        var a = tb.AccessibilityObject;
        Assert.Equal(AccessibleRole.ToolBar, a.Role);
        Assert.Equal(2, a.GetChildCount());
        Assert.Equal("Yeni", a.GetChild(0)!.Name);
        Assert.Equal(AccessibleRole.PushButton, a.GetChild(0)!.Role);
        Assert.True(Has(a.GetChild(1)!, AccessibleStates.Unavailable));
        a.GetChild(0)!.DoDefaultAction();
        Assert.Equal(1, clicked);
    }

    [Fact]
    public void SideMenu_exposes_items_and_skips_header_selection()
    {
        var m = new OndaSideMenu { Height = 600, Title = "Onda" };
        m.Items.Add(OndaMenuItem.Header("Satış"));
        m.Items.Add(new OndaMenuItem("Siparişler", "") { Badge = "4" });
        m.Items.Add(new OndaMenuItem("Faturalar", ""));
        m.SelectedItem = m.Items[2];
        var a = m.AccessibilityObject;
        Assert.Equal(3, a.GetChildCount());
        Assert.Equal(AccessibleRole.StaticText, a.GetChild(0)!.Role);
        Assert.Contains("4", a.GetChild(1)!.Name);
        Assert.Equal(AccessibleRole.ListItem, a.GetChild(2)!.Role);
        Assert.True(Has(a.GetChild(2)!, AccessibleStates.Selected));
        a.GetChild(1)!.DoDefaultAction();
        Assert.Same(m.Items[1], m.SelectedItem);
    }

    [Fact]
    public void TextBox_inner_edit_gets_label_and_helper_or_error()
    {
        var box = new OndaTextBox { Label = "Müşteri adı", HelperText = "Ticari unvan" };
        var inner = box.Controls.OfType<TextBox>().Single();
        Assert.Equal("Müşteri adı", inner.AccessibleName);
        Assert.Equal("Ticari unvan", inner.AccessibleDescription);
        box.SetError("Zorunlu alan");
        Assert.Equal("Zorunlu alan", inner.AccessibleDescription);
        box.SetError(null);
        Assert.Equal("Ticari unvan", inner.AccessibleDescription);
    }

    [Fact]
    public void DatePicker_and_Lookup_inner_edit_is_combobox_with_collapsed_state()
    {
        var d = new OndaDatePicker { Label = "Tarih" };
        var inner = d.Controls.OfType<TextBox>().Single();
        Assert.Equal(AccessibleRole.ComboBox, inner.AccessibleRole);
        Assert.Equal("Tarih", inner.AccessibleName);
        Assert.True(Has(inner.AccessibilityObject, AccessibleStates.Collapsed));

        var l = new OndaLookup { Label = "Cari" };
        var li = l.Controls.OfType<TextBox>().Single();
        Assert.Equal(AccessibleRole.ComboBox, li.AccessibleRole);
        Assert.True(Has(li.AccessibilityObject, AccessibleStates.Collapsed));
    }

    [Fact]
    public void Wizard_announces_step_position_and_title()
    {
        var w = new OndaWizard { Size = new Size(640, 460) };
        w.Steps.Add(new OndaWizardStep("Firma"));
        w.Steps.Add(new OndaWizardStep("İletişim"));
        w.Steps.Add(new OndaWizardStep("Özet"));
        Assert.Equal("Adım 1 / 3: Firma", w.AccessibilityObject.Name);
        w.CurrentIndex = 1;
        Assert.Equal("Adım 2 / 3: İletişim", w.AccessibilityObject.Name);
        Assert.Equal("İletişim", w.AccessibilityObject.Value);
    }

    [Fact]
    public void Wizard_step_format_is_overridable()
    {
        var w = new OndaWizard { StepAnnouncementFormat = "Step {0} of {1}: {2}" };
        w.Steps.Add(new OndaWizardStep("Company"));
        w.Steps.Add(new OndaWizardStep("Contact"));
        Assert.Equal("Step 1 of 2: Company", w.AccessibilityObject.Name);
    }
}
