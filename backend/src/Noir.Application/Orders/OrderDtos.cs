using System.ComponentModel.DataAnnotations;
using Noir.Domain.Entities;

namespace Noir.Application.Orders;

public class OrderLineRequest
{
    [Range(1, 10_000, ErrorMessage = "Choose a valid design.")]
    public int Design { get; set; }

    [Range(1, OrderService.MaxQuantityPerItem, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; set; }
}

public class CreateOrderRequest
{
    public Guid RequestId { get; set; }

    [Required, StringLength(90)]
    public string Customer { get; set; } = string.Empty;

    [Required, StringLength(22)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Governorate { get; set; } = string.Empty;

    [Required, StringLength(90)]
    public string Area { get; set; } = string.Empty;

    [Required, StringLength(240)]
    public string Street { get; set; } = string.Empty;

    [StringLength(180)]
    public string? Notes { get; set; }

    [EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod Payment { get; set; }

    [Required, MinLength(1), MaxLength(20)]
    public List<OrderLineRequest> Items { get; set; } = new();
}

public record OrderConfirmation(
    string OrderNumber,
    decimal Subtotal,
    int Pairs,
    decimal DuoSaving,
    decimal DeliveryFee,
    decimal Total);

public record OrderTracking(
    string OrderNumber, DateTime CreatedAt, OrderStatus Status, PaymentStatus PaymentStatus, decimal Total,
    IReadOnlyList<CustomerOrderLine> Items);

public record CustomerOrderLine(string Name, int Quantity);

public record ProductDto(
    int Design, string Name, string Category, decimal Price, int Stock, bool InStock,
    string? Description = null, string? Signature = null, string? Colour = null, string Badge = "None",
    int SortOrder = 0, IReadOnlyList<int>? ImageIds = null);

public record AdminOrderSummary(
    string OrderNumber, string Customer, string Phone, string Governorate,
    PaymentMethod Payment, OrderStatus Status, decimal Total, int ItemCount, DateTime CreatedAt,
    PaymentStatus PaymentStatus = PaymentStatus.Unpaid);

public record AdminOrderItem(int Design, string Name, decimal UnitPrice, int Quantity, decimal LineTotal);

public record AdminOrderDetails(
    string OrderNumber, string Customer, string Phone, string Governorate, string Area, string Street,
    string? Notes, PaymentMethod Payment, OrderStatus Status, decimal Subtotal, decimal DuoSaving,
    decimal DeliveryFee, decimal Total, DateTime CreatedAt, DateTime? UpdatedAt,
    IReadOnlyList<AdminOrderItem> Items, PaymentStatus PaymentStatus, DateTime? PaidAt, string? AdminNote);
