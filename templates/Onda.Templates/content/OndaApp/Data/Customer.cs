namespace SirketApp.Data;

/// <summary>Örnek kayıt. Kendi tablonuzun alanlarıyla değiştirin.</summary>
sealed class Customer
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string TaxNo { get; set; } = "";
    public string City { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Status { get; set; } = "Aktif";
    public decimal Balance { get; set; }
    public DateTime? LastOrder { get; set; }
    public bool Active { get; set; } = true;
}
