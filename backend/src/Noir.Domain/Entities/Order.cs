namespace Noir.Domain.Entities;

public class Order
{
    public int Id { get; set; }

    // Public reference shown to the customer (RZ-XXXXXXXXXX). Random, so it reveals nothing about order volume.
    public string OrderNumber { get; set; } = string.Empty;

    // Chosen by the browser for one checkout. Lets the customer correct their details without creating a second order.
    public Guid RequestId { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public DateTime? PaidAt { get; set; }

    // Private note for the team. Never sent to the customer.
    public string? AdminNote { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DuoSaving { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
