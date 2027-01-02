namespace Noir.Domain.Entities;

public enum ProductCategory
{
    MetalWallet = 0,
    CardHolder = 1,
    JewelleryCase = 2
}

public enum PaymentMethod
{
    CashOnDelivery = 0,
    InstaPay = 1,
    VodafoneCash = 2
}

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4
}

public enum PaymentStatus
{
    Unpaid = 0,
    Paid = 1,
    Refunded = 2
}

public enum ProductBadge
{
    None = 0,
    New = 1,
    BestSeller = 2
}
