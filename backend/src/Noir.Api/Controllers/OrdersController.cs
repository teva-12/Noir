using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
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

    // GET /api/orders/track?number=RZ-XXXX&phone=010...: the customer's own order, proven by the phone used at checkout.
    [HttpGet("track")]
    [EnableRateLimiting(AccountController.RateLimitPolicy)]
    public async Task<IActionResult> Track([FromQuery] string? number, [FromQuery] string? phone, CancellationToken cancellationToken)
    {
        var tracking = await _orders.TrackAsync(number, phone, cancellationToken);
        return tracking == null
            ? NotFound(new { error = "We could not find an order with that number and phone." })
            : Ok(tracking);
    }

    // POST /api/orders: guest checkout. Prices, discounts and stock are decided here, never by the browser.
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    [RequestSizeLimit(32_768)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // A signed-in shopper's orders are added to their history; guests order exactly as before.
            int? customerId = null;
            var session = await HttpContext.AuthenticateAsync(AccountController.Scheme);
            if (session.Succeeded && int.TryParse(session.Principal!.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
            {
                customerId = id;
            }

            var confirmation = await _orders.CreateAsync(request, cancellationToken, customerId);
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
