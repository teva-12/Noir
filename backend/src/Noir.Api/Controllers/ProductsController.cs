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

    // GET /api/products/{design}/images/{id}: one uploaded photo. The id never changes content, so it can be cached for a year.
    [HttpGet("{design:int}/images/{imageId:int}")]
    public async Task<IActionResult> Image(int design, int imageId, CancellationToken cancellationToken)
    {
        var image = await _catalog.GetImageAsync(design, imageId, cancellationToken);
        if (image == null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(image.Data, image.ContentType);
    }
}
