using Microsoft.AspNetCore.Mvc;
using Noir.Application.Orders;

namespace Noir.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly CatalogService _catalog;

    public ProductsController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    // GET /api/products: live prices and stock for the storefront.
    [HttpGet]
    [ResponseCache(Duration = 15, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        return Ok(await _catalog.ListAsync(cancellationToken));
    }
}
