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

    // Storefront content, editable from the admin page.
    public string? Description { get; set; }
    public string? Signature { get; set; }
    public string? Colour { get; set; }
    public ProductBadge Badge { get; set; } = ProductBadge.None;
    public int SortOrder { get; set; }

    public List<ProductImage> Images { get; set; } = new();
}
