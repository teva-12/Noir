namespace Noir.Domain.Entities;

// Photos uploaded from the admin page. Kept in the database so they survive every redeploy of the site files.
public class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
