namespace Noir.Domain.Entities;

public class Product
{
    public int Id { get; set; }

    // The design number printed on the storefront ("Style 15"). Stable, unlike the database id.
    public int DesignNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProductCategory Category { get; set; }
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}
