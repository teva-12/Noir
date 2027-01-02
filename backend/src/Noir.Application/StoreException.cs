namespace Noir.Application;

// A rule of the shop was broken (item out of stock, unknown design...). The message is safe to show to the customer.
public class StoreException : Exception
{
    public StoreException(string message) : base(message)
    {
    }
}
