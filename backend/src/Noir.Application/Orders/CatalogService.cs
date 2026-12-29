using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;

namespace Noir.Application.Orders;

public class CatalogService
{
    private readonly INoirDbContext _db;

    public CatalogService(INoirDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProductDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var products = await _db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.DesignNumber)
            .ToListAsync(cancellationToken);

        return products
            .Select(p => new ProductDto(p.DesignNumber, p.Name, p.Category.ToString(), p.UnitPrice, p.StockQuantity, p.StockQuantity > 0))
            .ToList();
    }
}
