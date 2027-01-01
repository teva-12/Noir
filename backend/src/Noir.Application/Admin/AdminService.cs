using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Application.Orders;
using Noir.Domain.Entities;

namespace Noir.Application.Admin;

public record AdminProduct(
    int Design, string Name, string Category, decimal Price, int Stock, bool IsActive,
    string? Description, string? Signature, string? Colour, string Badge, int SortOrder, IReadOnlyList<int> ImageIds);

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public ProductCategory Category { get; set; } = ProductCategory.MetalWallet;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string? Description { get; set; }
    public string? Signature { get; set; }
    public string? Colour { get; set; }
    public ProductBadge Badge { get; set; } = ProductBadge.None;
}

public class UpdateProductRequest
{
    public decimal? Price { get; set; }
    public int? Stock { get; set; }
    public string? Name { get; set; }
    public bool? IsActive { get; set; }
    public ProductCategory? Category { get; set; }
    public string? Description { get; set; }
    public string? Signature { get; set; }
    public string? Colour { get; set; }
    public ProductBadge? Badge { get; set; }
    public int? SortOrder { get; set; }
}

public class AdminService
{
    private const int MaxPageSize = 100;

    private readonly INoirDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly OrderService _orders;

    public AdminService(INoirDbContext db, IPasswordHasher hasher, OrderService orders)
    {
        _db = db;
        _hasher = hasher;
        _orders = orders;
    }

    public async Task<AdminUser?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        string normalized = email.Trim().ToLowerInvariant();
        var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == normalized, cancellationToken);

        // Verify runs even when the account does not exist, so the response time does not reveal which emails are admins.
        bool valid = _hasher.Verify(password, admin?.PasswordHash);
        return valid ? admin : null;
    }

    public async Task<IReadOnlyList<AdminOrderSummary>> ListOrdersAsync(
        OrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Orders.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.OrderNumber, o.CustomerName, o.Phone, o.Governorate, o.PaymentMethod,
                o.Status, o.PaymentStatus, o.Total, ItemCount = o.Items.Sum(i => i.Quantity), o.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return orders
            .Select(o => new AdminOrderSummary(o.OrderNumber, o.CustomerName, o.Phone, o.Governorate,
                o.PaymentMethod, o.Status, o.Total, o.ItemCount, o.CreatedAt, o.PaymentStatus))
            .ToList();
    }

    public async Task<AdminOrderDetails?> GetOrderAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

        if (order == null)
        {
            return null;
        }

        return new AdminOrderDetails(
            order.OrderNumber, order.CustomerName, order.Phone, order.Governorate, order.Area, order.Street,
            order.Notes, order.PaymentMethod, order.Status, order.Subtotal, order.DuoSaving,
            order.DeliveryFee, order.Total, order.CreatedAt, order.UpdatedAt,
            order.Items
                .OrderBy(i => i.DesignNumber)
                .Select(i => new AdminOrderItem(i.DesignNumber, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
                .ToList(),
            order.PaymentStatus, order.PaidAt, order.AdminNote);
    }

    public async Task UpdateStatusAsync(string orderNumber, OrderStatus status, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken)
            ?? throw new StoreException("Order not found.");

        if (order.Status == status)
        {
            throw new StoreException($"The order is already {status}.");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new StoreException("A cancelled order cannot be changed. Ask the customer to place a new one.");
        }

        if (status == OrderStatus.Cancelled)
        {
            await _orders.RestoreStockAsync(order.Items, cancellationToken);
        }

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdatePaymentAsync(string orderNumber, PaymentStatus status, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken)
            ?? throw new StoreException("Order not found.");

        if (order.Status == OrderStatus.Cancelled && status == PaymentStatus.Paid)
        {
            throw new StoreException("A cancelled order cannot be marked as paid.");
        }

        order.PaymentStatus = status;
        order.PaidAt = status == PaymentStatus.Paid ? DateTime.UtcNow : null;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateNoteAsync(string orderNumber, string? note, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken)
            ?? throw new StoreException("Order not found.");

        string? trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed != null && trimmed.Length > 500)
        {
            throw new StoreException("The note can be at most 500 characters.");
        }

        order.AdminNote = trimmed;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AdminProduct>> ListProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.DesignNumber)
            .Select(p => new
            {
                p.DesignNumber, p.Name, p.Category, p.UnitPrice, p.StockQuantity, p.IsActive, p.Description,
                p.Signature, p.Colour, p.Badge, p.SortOrder,
                ImageIds = p.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Id).ToList()
            })
            .ToListAsync(cancellationToken);

        return products
            .Select(p => new AdminProduct(
                p.DesignNumber, p.Name, p.Category.ToString(), p.UnitPrice, p.StockQuantity, p.IsActive,
                p.Description, p.Signature, p.Colour, p.Badge.ToString(), p.SortOrder, p.ImageIds))
            .ToList();
    }

    public async Task<int> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = new Product
        {
            Name = CleanName(request.Name),
            Category = request.Category,
            UnitPrice = CleanPrice(request.Price),
            StockQuantity = CleanStock(request.Stock),
            Description = CleanText(request.Description, 800, "The description"),
            Signature = CleanText(request.Signature, 240, "The signature line"),
            Colour = CleanText(request.Colour, 40, "The colour"),
            Badge = request.Badge
        };

        int lastDesign = await _db.Products.Select(p => (int?)p.DesignNumber).MaxAsync(cancellationToken) ?? 0;
        int lastOrder = await _db.Products.Select(p => (int?)p.SortOrder).MaxAsync(cancellationToken) ?? 0;
        product.DesignNumber = lastDesign + 1;
        product.SortOrder = lastOrder + 10;

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);
        return product.DesignNumber;
    }

    public async Task DeleteProductAsync(int design, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.DesignNumber == design, cancellationToken)
            ?? throw new StoreException("Design not found.");

        if (await _db.OrderItems.AnyAsync(i => i.ProductId == product.Id, cancellationToken))
        {
            throw new StoreException("This design has orders, so it cannot be deleted. Hide it instead.");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public const int MaxImagesPerProduct = 6;
    public const int MaxImageBytes = 3 * 1024 * 1024;

    // Admin preview of a photo, including designs that are hidden from the shop.
    public async Task<Noir.Application.Orders.ImageFile?> GetImageAsync(int design, int imageId, CancellationToken cancellationToken = default)
    {
        var image = await _db.ProductImages
            .AsNoTracking()
            .Where(i => i.Id == imageId && i.Product.DesignNumber == design)
            .Select(i => new { i.Data, i.ContentType })
            .FirstOrDefaultAsync(cancellationToken);

        return image == null ? null : new Noir.Application.Orders.ImageFile(image.Data, image.ContentType);
    }

    public async Task<int> AddImageAsync(int design, byte[] data, CancellationToken cancellationToken = default)
    {
        string contentType = DetectImageType(data)
            ?? throw new StoreException("Upload a JPG, PNG or WebP photo.");

        if (data.Length > MaxImageBytes)
        {
            throw new StoreException("The photo is larger than 3 MB.");
        }

        var product = await _db.Products.FirstOrDefaultAsync(p => p.DesignNumber == design, cancellationToken)
            ?? throw new StoreException("Design not found.");

        int existing = await _db.ProductImages.CountAsync(i => i.ProductId == product.Id, cancellationToken);
        if (existing >= MaxImagesPerProduct)
        {
            throw new StoreException($"A design can have at most {MaxImagesPerProduct} photos.");
        }

        int last = await _db.ProductImages.Where(i => i.ProductId == product.Id)
            .Select(i => (int?)i.SortOrder).MaxAsync(cancellationToken) ?? 0;

        var image = new ProductImage { ProductId = product.Id, Data = data, ContentType = contentType, SortOrder = last + 1 };
        _db.ProductImages.Add(image);
        await _db.SaveChangesAsync(cancellationToken);
        return image.Id;
    }

    public async Task DeleteImageAsync(int design, int imageId, CancellationToken cancellationToken = default)
    {
        var image = await _db.ProductImages
            .FirstOrDefaultAsync(i => i.Id == imageId && i.Product.DesignNumber == design, cancellationToken)
            ?? throw new StoreException("Photo not found.");

        _db.ProductImages.Remove(image);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task MakePrimaryImageAsync(int design, int imageId, CancellationToken cancellationToken = default)
    {
        var images = await _db.ProductImages
            .Where(i => i.Product.DesignNumber == design)
            .ToListAsync(cancellationToken);

        var chosen = images.FirstOrDefault(i => i.Id == imageId) ?? throw new StoreException("Photo not found.");
        int order = 1;
        chosen.SortOrder = 0;
        foreach (var image in images.Where(i => i.Id != imageId).OrderBy(i => i.SortOrder).ThenBy(i => i.Id))
        {
            image.SortOrder = order++;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    // The file's own bytes decide the type, not the name or the header the browser sent.
    internal static string? DetectImageType(byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
            && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "image/png";
        }

        if (data.Length >= 12 && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
            && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
        {
            return "image/webp";
        }

        return null;
    }

    private static string CleanName(string value)
    {
        string name = (value ?? string.Empty).Trim();
        if (name.Length is < 2 or > 80)
        {
            throw new StoreException("The name must be 2 to 80 characters.");
        }

        return name;
    }

    private static decimal CleanPrice(decimal value)
    {
        if (value <= 0 || value > 100_000)
        {
            throw new StoreException("The price must be between 1 and 100,000.");
        }

        return decimal.Round(value, 2);
    }

    private static int CleanStock(int value)
    {
        if (value < 0 || value > 100_000)
        {
            throw new StoreException("The stock must be between 0 and 100,000.");
        }

        return value;
    }

    private static string? CleanText(string? value, int max, string label)
    {
        string trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length > max)
        {
            throw new StoreException($"{label} can be at most {max} characters.");
        }

        return trimmed.Length == 0 ? null : trimmed;
    }

    public async Task UpdateProductAsync(int design, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.DesignNumber == design, cancellationToken)
            ?? throw new StoreException("Design not found.");

        if (request.Price.HasValue)
        {
            product.UnitPrice = CleanPrice(request.Price.Value);
        }

        if (request.Name != null)
        {
            product.Name = CleanName(request.Name);
        }

        if (request.Stock.HasValue)
        {
            product.StockQuantity = CleanStock(request.Stock.Value);
        }

        if (request.IsActive.HasValue)
        {
            product.IsActive = request.IsActive.Value;
        }

        if (request.Category.HasValue)
        {
            product.Category = request.Category.Value;
        }

        if (request.Description != null)
        {
            product.Description = CleanText(request.Description, 800, "The description");
        }

        if (request.Signature != null)
        {
            product.Signature = CleanText(request.Signature, 240, "The signature line");
        }

        if (request.Colour != null)
        {
            product.Colour = CleanText(request.Colour, 40, "The colour");
        }

        if (request.Badge.HasValue)
        {
            product.Badge = request.Badge.Value;
        }

        if (request.SortOrder.HasValue)
        {
            product.SortOrder = Math.Clamp(request.SortOrder.Value, 0, 100_000);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
