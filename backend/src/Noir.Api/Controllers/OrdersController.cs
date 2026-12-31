using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Noir.Application;
using Noir.Application.Orders;

namespace Noir.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    public const string RateLimitPolicy = "orders";

    private readonly OrderService _orders;

    public OrdersController(OrderService orders)
    {
        _orders = orders;
    }

    // POST /api/orders: guest checkout. Prices, discounts and stock are decided here, never by the browser.
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    [RequestSizeLimit(32_768)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var confirmation = await _orders.CreateAsync(request, cancellationToken);
            return Ok(confirmation);
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateException)
        {
            // Two requests with the same checkout reference arrived together (a double tap). The first one won.
            return Conflict(new { error = "Your order is already being processed. Please wait a moment and try again." });
        }
    }
}
