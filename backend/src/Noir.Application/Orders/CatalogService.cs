using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;

namespace Noir.Application.Orders;

public record ImageFile(byte[] Data, string ContentType);

public class CatalogService
{
    private readonly INoirDbContext _db;

    public CatalogService(INoirDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        // Image ids only: the photo bytes are served one by one from /api/products/{design}/images/{id}.
        var products = await _db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.DesignNumber)
            .Select(p => new
            {
                p.DesignNumber, p.Name, p.Category, p.UnitPrice, p.StockQuantity, p.Description, p.Signature,
                p.Colour, p.Badge, p.SortOrder,
                ImageIds = p.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Id).ToList()
            })
            .ToListAsync(cancellationToken);

        return products
            .Select(p => new ProductDto(
                p.DesignNumber, p.Name, p.Category.ToString(), p.UnitPrice, p.StockQuantity, p.StockQuantity > 0,
                p.Description, p.Signature, p.Colour, p.Badge.ToString(), p.SortOrder, p.ImageIds))
            .ToList();
    }

    public async Task<ImageFile?> GetImageAsync(int design, int imageId, CancellationToken cancellationToken = default)
    {
        var image = await _db.ProductImages
            .AsNoTracking()
            .Where(i => i.Id == imageId && i.Product.DesignNumber == design && i.Product.IsActive)
            .Select(i => new { i.Data, i.ContentType })
            .FirstOrDefaultAsync(cancellationToken);

        return image == null ? null : new ImageFile(image.Data, image.ContentType);
    }
}
