using Onda;

namespace OndaNamespace;

/// <summary>
/// Liste ekranı. Kolonları tasarımcıda grid'in akıllı etiketinden (sağ üstteki ok) "Sınıftan kolonları üret" ile ekleyin;
/// grid tasarımcıda örnek satırlarla görünür. Veriyi aşağıdaki gibi async yükleyin.
/// </summary>
public partial class OndaListForm1 : OndaForm
{
    public OndaListForm1()
    {
        InitializeComponent();
        OndaPersist.Attach(this, nameof(OndaListForm1));
        OndaPersist.Attach(grid, nameof(OndaListForm1) + ".grid");
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await YukleAsync();
    }

    private async Task YukleAsync()
    {
        // Örnek: kendi veri katmanınızdan (EF Core, Dapper, servis) kayıtları getirin.
        // Yükleme sürerken grid iskelet satırları gösterir; yeni çağrı öncekini iptal eder.
        await grid.LoadAsync(async ct =>
        {
            await Task.Delay(300, ct);
            return Array.Empty<object>();
        });
    }

    private async void btnYenile_Click(object? sender, EventArgs e) => await YukleAsync();
}
