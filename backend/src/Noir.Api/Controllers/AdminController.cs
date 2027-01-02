using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Noir.Api.Security;
using Noir.Application;
using Noir.Application.Admin;
using Noir.Domain.Entities;

namespace Noir.Api.Controllers;

public class LoginRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(200)]
    public string Password { get; set; } = string.Empty;
}

public class UpdateStatusRequest
{
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(OrderStatus))]
    public OrderStatus Status { get; set; }
}

public class UpdatePaymentRequest
{
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(PaymentStatus))]
    public PaymentStatus Status { get; set; }
}

public class UpdateNoteRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Note { get; set; }
}

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    public const string LoginRateLimitPolicy = "login";

    private readonly AdminService _admin;
    private readonly SettingsService _settings;
    private readonly LoginAttemptTracker _loginAttempts;

    public AdminController(AdminService admin, SettingsService settings, LoginAttemptTracker loginAttempts)
    {
        _admin = admin;
        _settings = settings;
        _loginAttempts = loginAttempts;
    }

    [HttpPost("login")]
    [EnableRateLimiting(LoginRateLimitPolicy)]
    [RequestSizeLimit(2_048)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (_loginAttempts.IsLocked(request.Email, out var retryAfter))
        {
            int minutes = (int)Math.Ceiling(retryAfter.TotalMinutes);
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { error = $"Too many failed attempts. Try again in {minutes} minute(s)." });
        }

        var admin = await _admin.LoginAsync(request.Email, request.Password, cancellationToken);
        if (admin == null)
        {
            _loginAttempts.RecordFailure(request.Email);
            return Unauthorized(new { error = "Wrong email or password." });
        }

        _loginAttempts.Reset(request.Email);

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Email, admin.Email),
                new Claim(ClaimTypes.Role, "Admin")
            },
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return Ok(new { email = admin.Email });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize(Roles = "Admin")]
    public IActionResult Me() => Ok(new { email = User.FindFirstValue(ClaimTypes.Email) });

    [HttpGet("orders")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Orders(
        [FromQuery] OrderStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _admin.ListOrdersAsync(status, page, pageSize, cancellationToken));
    }

    [HttpGet("orders/{orderNumber}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Order(string orderNumber, CancellationToken cancellationToken)
    {
        var order = await _admin.GetOrderAsync(orderNumber, cancellationToken);
        return order == null ? NotFound(new { error = "Order not found." }) : Ok(order);
    }

    [HttpPost("orders/{orderNumber}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(string orderNumber, UpdateStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.UpdateStatusAsync(orderNumber, request.Status, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("orders/{orderNumber}/payment")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdatePayment(string orderNumber, UpdatePaymentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.UpdatePaymentAsync(orderNumber, request.Status, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("orders/{orderNumber}/note")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateNote(string orderNumber, UpdateNoteRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.UpdateNoteAsync(orderNumber, request.Note, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("settings")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetAsync(cancellationToken));
    }

    [HttpPut("settings")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSettings(UpdateSettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _settings.UpdateAsync(request, cancellationToken));
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("products")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Products(CancellationToken cancellationToken)
    {
        return Ok(await _admin.ListProductsAsync(cancellationToken));
    }

    [HttpGet("products/{design:int}/images/{imageId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetImage(int design, int imageId, CancellationToken cancellationToken)
    {
        var image = await _admin.GetImageAsync(design, imageId, cancellationToken);
        return image == null ? NotFound() : File(image.Data, image.ContentType);
    }

    [HttpPost("products")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateProduct(CreateProductRequest request, CancellationToken cancellationToken)
    {
        try
        {
            int design = await _admin.CreateProductAsync(request, cancellationToken);
            return Ok(new { design });
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("products/{design:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProduct(int design, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.DeleteProductAsync(design, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("products/{design:int}/images")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(AdminService.MaxImageBytes + 65_536)]
    public async Task<IActionResult> AddImage(int design, IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            if (file == null || file.Length == 0 || file.Length > AdminService.MaxImageBytes)
            {
                throw new StoreException("Upload a photo up to 3 MB.");
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            int id = await _admin.AddImageAsync(design, stream.ToArray(), cancellationToken);
            return Ok(new { id });
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("products/{design:int}/images/{imageId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteImage(int design, int imageId, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.DeleteImageAsync(design, imageId, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("products/{design:int}/images/{imageId:int}/primary")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MakePrimaryImage(int design, int imageId, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.MakePrimaryImageAsync(design, imageId, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("products/{design:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateProduct(int design, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _admin.UpdateProductAsync(design, request, cancellationToken);
            return NoContent();
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
