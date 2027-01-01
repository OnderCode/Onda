namespace Onda;

/// <summary>Bağlantının gösterdiği alan.</summary>
internal sealed class LinkField(string label, string? name = null, string? column = null)
{
    public readonly string Label = label;
    public readonly string? Name = name, Column = column;
    /// <summary>Kayda gitmek yeter, alan belirtilmemiş.</summary>
    public bool None => Label.Length == 0 && string.IsNullOrEmpty(Name) && string.IsNullOrEmpty(Column);
}

// OndaLink: imlecin bulunduğu kaydı ve alanı söyler; bağlantıdan gelen kayda ve alana gider. Tanınan kayıtlar OndaTrail ile ortaktır.
internal sealed partial class TrailEngine
{
    /// <summary>Kaydın bağlantıdaki tür adı. Aynı adlı iki tür tanıtılmışsa tam adı kullanılır.</summary>
    public string LinkName(TrailType type) =>
        _types.Any(t => t != type && t.Type.Name == type.Type.Name) ? type.Type.FullName ?? type.Type.Name : type.Type.Name;

    public TrailType? TypeByLinkName(string name) => _types.Find(t => LinkName(t) == name);

    /// <summary>Kontrolün içinde bulunduğu formun gösterdiği tanıtılmış kayıt ve formun kendisi. Kaydı anlatan metni hesaplamaz: çizim sırasında da sorulur.</summary>
    public (Control Root, TrailType Type, object Record)? OwnerObject(Control c)
    {
        for (Control? p = c; p != null; p = p.Parent)
            if (ObjectAt(p) is { } rec) return TypeOf(rec) is { } type ? (p, type, rec) : null;
        return null;
    }

    public object? ObjectAt(Control p) =>
        _records.TryGetValue(p, out var box) ? box.Value
        : p is IOndaTrailRecord { Record: { } rec } ? rec
        : p is OndaPage { Parameter: { } prm } && TypeOf(prm) != null ? prm : null;

    public TrailRecord RecordOf(object record) => Describe(record);

    /// <summary>İmlecin bulunduğu tanıtılmış kayıt ve alan; yoksa null. <paramref name="unsaved"/>: kayıt var ama daha kaydedilmemiş.</summary>
    public (TrailRecord Record, LinkField Field)? LinkSource(Control? focus, out bool unsaved)
    {
        unsaved = false;
        if (focus == null) return null;
        for (Control? p = focus; p != null; p = p.Parent)
            if (p is OndaGrid g && (g.CurrentCell()?.Item ?? g.SelectedItem) is { } item && TypeOf(item) != null)
            {
                var col = g.CurrentCell()?.Column;
                return (Describe(item), new LinkField(col?.Caption ?? "", null, col?.Field));
            }
        if (OwnerOf(focus) is not { Type: not null } owner) return null;
        for (Control? p = focus; p != null; p = p.Parent) if (p is IOndaTrailRecord { IsNewRecord: true }) { unsaved = true; return null; }
        var field = FieldOf(focus);
        return (owner, field == null ? new LinkField("") : new LinkField(LabelOf(field), field.Name));
    }

    /// <summary>
    /// Bağlantıdaki kayda gider: açık penceredeyse oraya, değilse <c>open</c> ile açarak, o da yoksa açık listedeki satırına.
    /// </summary>
    public void Follow(TrailType type, object? key, string text, LinkField field)
    {
        StopWaiting();
        var rec = new TrailRecord { Type = type, Key = key, Object = new WeakReference<object>(type), Text = text };
        var p = new OndaTrailPlace { Record = text, Field = field.Label, Owner = rec, Link = field, Target = new WeakReference<Control>(null!) };

        if (RecordRoots(rec) is { Count: > 0 } roots)
        {
            var c = FindIn(roots, field, rec);
            var form = (c ?? roots[0]).FindForm()!;
            if (form.IsHandleCreated && !IsWindowEnabled(form.Handle)) { OndaToast.Warning(OndaStrings.Current.TrailBlocked); return; }
            if (c == null) { ShowForm(form); if (!field.None) NoField(p); return; }
            p.Field = LabelOf(c) is { Length: > 0 } label ? label : field.Label;
            p.Target = new WeakReference<Control>(c);
            if (Arrive(p, c, rec) == Step.Wait) Wait(new Waiting { Place = p, Deadline = Clock.ElapsedMilliseconds + LoadWaitMs });
            return;
        }
        if (MyForms().Any(f => f.Modal && f.Visible)) { OndaToast.Warning(OndaStrings.Current.TrailBlocked); return; }
        if (type.Open != null) { Reopen(p, rec); return; }

        // Kaydı açan bir ekran yok: satırı açık bir listede göster
        if (MyForms().Reverse().Where(Searchable).SelectMany(All).OfType<OndaGrid>().FirstOrDefault(g => g.Visible && g.HasRow(rec.Is)) is not { } grid)
        {
            OndaToast.Info(string.Format(OndaStrings.Current.LinkNoScreenFormat, text));
            return;
        }
        p.Row = rec;
        p.Owner = OwnerOf(grid);
        p.Column = field.Column ?? grid.Columns.FirstOrDefault(c => SameText(c.Caption, field.Label))?.Field ?? "";
        p.Target = new WeakReference<Control>(grid);
        if (Arrive(p, grid, p.Owner) == Step.Wait) Wait(new Waiting { Place = p, Deadline = Clock.ElapsedMilliseconds + LoadWaitMs });
    }

    static void NoField(OndaTrailPlace p) => OndaToast.Info(string.Format(OndaStrings.Current.LinkNoFieldFormat, p.Field.Length > 0 ? p.Field : p.Link!.Name ?? p.Link.Column));

    static bool SameText(string a, string b) => b.Length > 0 && string.Equals(a.Trim().TrimEnd(':', '*', ' '), b, StringComparison.CurrentCultureIgnoreCase);

    static bool Searchable(Form f) => f.Visible && f is not (OndaPopup or OndaLayeredWindow);

    // Kabuğun açık olmayan sayfaları atlanır: oradaki kayıt open ile açılınca doğru sayfaya geçilir
    static IEnumerable<Control> All(Control root)
    {
        yield return root;
        foreach (Control c in root.Controls)
        {
            if (root is OndaShell shell && c is OndaPage && c != shell.CurrentPage) continue;
            foreach (var x in All(c)) yield return x;
        }
    }

    List<Control> RecordRoots(TrailRecord rec) =>
        MyForms().Reverse().Where(Searchable).SelectMany(All).Where(c => RecordAt(c) is { } r && r.Same(rec)).ToList();

    // Önce koddaki adıyla (iki tarafın dili farklı olabilir), sonra başlığıyla
    Control? FindIn(IEnumerable<Control> roots, LinkField field, TrailRecord? owner)
    {
        if (field.None) return null;
        var fields = roots.SelectMany(All).Where(c => FieldOf(c) == c && TrailRecord.Same(OwnerOf(c), owner)).ToList();
        return (string.IsNullOrEmpty(field.Name) ? null : fields.Find(c => c.Name == field.Name))
            ?? fields.Find(c => SameText(LabelOf(c), field.Label));
    }

    // Açılan pencerede alanı bekler. Beklenecek bir şey kalmadıysa true.
    bool FollowReopened(Waiting w, out Control? field)
    {
        var p = w.Place;
        var roots = RecordRoots(w.Reopened!);
        field = FindIn(roots, p.Link!, w.Reopened);
        // Form hangi kaydı gösterdiğini söylemiyorsa (SetRecord unutulmuş) yeni açılan pencerenin alanlarına bakılır
        if (field == null && roots.Count == 0 && w.SawWindow) field = FindIn(NewWindows(w), p.Link!, null);
        if (field != null)
        {
            if (LabelOf(field) is { Length: > 0 } label) p.Field = label;
            return false;
        }
        if (roots.Count == 0 && !w.SawWindow) return false;
        if (p.Link!.None) { StopWaiting(); return true; }
        // ShowDialog ile açılan kart kapanana kadar beklenmez
        if (w.Deadline == long.MaxValue) w.Deadline = Clock.ElapsedMilliseconds + ReopenWaitMs;
        if (Clock.ElapsedMilliseconds < w.Deadline) return false;
        StopWaiting();
        NoField(p);
        return true;
    }
}
