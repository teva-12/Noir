using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Application.Pricing;
using Noir.Domain.Entities;

namespace Noir.Application.Orders;

public class OrderService
{
    // Upper bound for one line. Keeps a single request from reserving absurd amounts of stock.
    public const int MaxQuantityPerItem = 99;

    // Orders reserve stock before anyone confirms them, so one phone number may hold only a few at a time.
    public const int MaxOpenOrdersPerPhone = 3;

    private readonly INoirDbContext _db;

    public OrderService(INoirDbContext db)
    {
        _db = db;
    }

    public async Task<OrderConfirmation> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default, int? customerId = null)
    {
        var settings = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? new StoreSettings();
        if (!settings.OrdersOpen)
        {
            throw new StoreException(string.IsNullOrWhiteSpace(settings.ClosedMessage)
                ? "We are not taking new orders right now. Please check back soon."
                : settings.ClosedMessage);
        }

        if (request.RequestId == Guid.Empty)
        {
            throw new StoreException("The checkout reference is missing. Please reload the page.");
        }

        if (!EgyptianPhone.TryNormalize(request.Phone, out string phone))
        {
            throw new StoreException("Enter an Egyptian mobile number, e.g. 010 1234 5678.");
        }

        string governorate = Governorates.All.FirstOrDefault(
                g => string.Equals(g, request.Governorate.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new StoreException("Choose a governorate from the list.");

        if (request.Items.GroupBy(i => i.Design).Any(group => group.Count() > 1))
        {
            throw new StoreException("Each design can appear only once in an order.");
        }

        var since = DateTime.UtcNow.AddHours(-24);
        int openOrders = await _db.Orders.CountAsync(
            o => o.Phone == phone
                && o.Status == OrderStatus.Pending
                && o.CreatedAt >= since
                && o.RequestId != request.RequestId,
            cancellationToken);

        if (openOrders >= MaxOpenOrdersPerPhone)
        {
            throw new StoreException("You already have several orders waiting for confirmation. Please wait for RΛZZMN to confirm them on WhatsApp.");
        }

        var designs = request.Items.Select(i => i.Design).ToList();
        var products = await _db.Products
            .Where(p => designs.Contains(p.DesignNumber))
            .ToListAsync(cancellationToken);
        var productsByDesign = products.ToDictionary(p => p.DesignNumber);

        foreach (var item in request.Items)
        {
            if (!productsByDesign.TryGetValue(item.Design, out var product) || !product.IsActive)
            {
                throw new StoreException($"Style {item.Design:00} is not available.");
            }
        }

        var priced = request.Items
            .Select(i =>
            {
                var product = productsByDesign[i.Design];
                return new PricedLine(product.DesignNumber, product.Category, product.UnitPrice, i.Quantity);
            })
            .ToList();
        var price = PricingCalculator.Calculate(priced, settings.DeliveryFee);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // The customer went back and corrected their details: reuse the same order instead of creating a second one.
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.RequestId == request.RequestId, cancellationToken);

        if (order == null)
        {
            order = new Order
            {
                RequestId = request.RequestId,
                OrderNumber = OrderNumberGenerator.Next(),
                CreatedAt = DateTime.UtcNow
            };
            _db.Orders.Add(order);
        }
        else
        {
            if (order.Status != OrderStatus.Pending)
            {
                throw new StoreException("This order has already been processed. Please start a new checkout.");
            }

            await RestoreStockAsync(order.Items, cancellationToken);
            _db.OrderItems.RemoveRange(order.Items);
            order.Items.Clear();
            order.UpdatedAt = DateTime.UtcNow;
        }

        foreach (var item in request.Items)
        {
            var product = productsByDesign[item.Design];
            int quantity = item.Quantity;

            // One conditional UPDATE, so two customers buying the last piece cannot both succeed.
            int updated = await _db.Products
                .Where(p => p.Id == product.Id && p.StockQuantity >= quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity), cancellationToken);

            if (updated == 0)
            {
                throw new StoreException($"{product.Name} is out of stock or has fewer than {quantity} left.");
            }

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                DesignNumber = product.DesignNumber,
                ProductName = product.Name,
                UnitPrice = product.UnitPrice,
                Quantity = quantity,
                LineTotal = product.UnitPrice * quantity
            });
        }

        if (customerId.HasValue)
        {
            order.CustomerId = customerId;
        }

        order.CustomerName = Clean(request.Customer);
        order.Phone = phone;
        order.Governorate = governorate;
        order.Area = Clean(request.Area);
        order.Street = Clean(request.Street);
        order.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : Clean(request.Notes);
        order.PaymentMethod = request.Payment;
        order.Subtotal = price.Subtotal;
        order.DuoSaving = price.DuoSaving;
        order.DeliveryFee = price.DeliveryFee;
        order.Total = price.Total;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OrderConfirmation(order.OrderNumber, price.Subtotal, price.Pairs, price.DuoSaving, price.DeliveryFee, price.Total);
    }

    internal async Task RestoreStockAsync(IEnumerable<OrderItem> items, CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            int productId = item.ProductId;
            int quantity = item.Quantity;

            await _db.Products
                .Where(p => p.Id == productId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity), cancellationToken);
        }
    }

    private static string Clean(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // Lets a guest look up their own order with the number from the confirmation and the phone used at checkout.
    public async Task<OrderTracking?> TrackAsync(string? orderNumber, string? phoneInput, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) || !EgyptianPhone.TryNormalize(phoneInput, out string phone))
        {
            return null;
        }

        string number = orderNumber.Trim().ToUpperInvariant();
        var order = await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderNumber == number && o.Phone == phone)
            .Select(o => new
            {
                o.OrderNumber, o.CreatedAt, o.Status, o.PaymentStatus, o.Total,
                Items = o.Items.Select(i => new CustomerOrderLine(i.ProductName, i.Quantity)).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return order == null
            ? null
            : new OrderTracking(order.OrderNumber, order.CreatedAt, order.Status, order.PaymentStatus, order.Total, order.Items);
    }
}
