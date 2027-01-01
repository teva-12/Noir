using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Application.Orders;
using Noir.Domain.Entities;

namespace Noir.Application.Admin;

public record AdminProduct(int Design, string Name, string Category, decimal Price, int Stock, bool IsActive);

public class UpdateProductRequest
{
    public decimal? Price { get; set; }
    public int? Stock { get; set; }
    public string? Name { get; set; }
    public bool? IsActive { get; set; }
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
        var products = await _db.Products.AsNoTracking().OrderBy(p => p.DesignNumber).ToListAsync(cancellationToken);
        return products
            .Select(p => new AdminProduct(p.DesignNumber, p.Name, p.Category.ToString(), p.UnitPrice, p.StockQuantity, p.IsActive))
            .ToList();
    }

    public async Task UpdateProductAsync(int design, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.DesignNumber == design, cancellationToken)
            ?? throw new StoreException("Design not found.");

        if (request.Price.HasValue)
        {
            if (request.Price.Value <= 0 || request.Price.Value > 100_000)
            {
                throw new StoreException("The price must be between 1 and 100,000.");
            }

            product.UnitPrice = decimal.Round(request.Price.Value, 2);
        }

        if (request.Name != null)
        {
            string name = request.Name.Trim();
            if (name.Length is < 2 or > 80)
            {
                throw new StoreException("The name must be 2 to 80 characters.");
            }

            product.Name = name;
        }

        if (request.Stock.HasValue)
        {
            if (request.Stock.Value < 0 || request.Stock.Value > 100_000)
            {
                throw new StoreException("The stock must be between 0 and 100,000.");
            }

            product.StockQuantity = request.Stock.Value;
        }

        if (request.IsActive.HasValue)
        {
            product.IsActive = request.IsActive.Value;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
