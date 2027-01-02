using System.Security.Claims;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Noir.Api.Security;
using Noir.Application;
using Noir.Application.Account;

namespace Noir.Api.Controllers;

public class RegisterRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Persona { get; set; }
}

public class PersonaRequest
{
    public string? Persona { get; set; }
}

public class CustomerLoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class GoogleSignInRequest
{
    public string Credential { get; set; } = string.Empty;
}

[ApiController]
[Route("api/account")]
public class AccountController : ControllerBase
{
    public const string Scheme = "Noir.Customer";
    public const string RateLimitPolicy = "account";
    public const string ResetRateLimitPolicy = "account-reset";

    private readonly AccountService _accounts;
    private readonly LoginAttemptTracker _attempts;
    private readonly IConfiguration _config;

    public AccountController(AccountService accounts, LoginAttemptTracker attempts, IConfiguration config)
    {
        _accounts = accounts;
        _attempts = attempts;
        _config = config;
    }

    // GET /api/account/config: tells the storefront whether to show the Google button.
    [HttpGet("config")]
    public IActionResult Config() => Ok(new { googleClientId = _config["Google:ClientId"] });

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var profile = await _accounts.RegisterAsync(request.Name, request.Email, request.Password, request.Persona, cancellationToken);
            await SignInAsync(profile);
            return Ok(profile);
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Login(CustomerLoginRequest request, CancellationToken cancellationToken)
    {
        string key = "customer:" + request.Email;
        if (_attempts.IsLocked(key, out var retryAfter))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new { error = $"Too many failed attempts. Try again in {Math.Ceiling(retryAfter.TotalMinutes)} minutes, or reset your password." });
        }

        var profile = await _accounts.LoginAsync(request.Email, request.Password, cancellationToken);
        if (profile == null)
        {
            _attempts.RecordFailure(key);
            return Unauthorized(new { error = "Incorrect email or password." });
        }

        _attempts.Reset(key);
        await SignInAsync(profile);
        return Ok(profile);
    }

    [HttpPost("google")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Google(GoogleSignInRequest request, CancellationToken cancellationToken)
    {
        string? clientId = _config["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return BadRequest(new { error = "Google sign-in is not available right now." });
        }

        try
        {
            // Checks the signature, the audience (our client id), the issuer and the expiry.
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                request.Credential,
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { clientId } });

            if (!payload.EmailVerified)
            {
                return BadRequest(new { error = "Your Google email is not verified." });
            }

            var profile = await _accounts.GoogleSignInAsync(payload.Subject, payload.Email, payload.Name, cancellationToken);
            await SignInAsync(profile);
            return Ok(profile);
        }
        catch (InvalidJwtException)
        {
            return BadRequest(new { error = "Google sign-in failed. Please try again." });
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(ResetRateLimitPolicy)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        // Built from the request's own host, so the emailed link points at whichever site the customer is on.
        string siteUrl = $"{Request.Scheme}://{Request.Host}";
        await _accounts.RequestPasswordResetAsync(request.Email, siteUrl, cancellationToken);

        // Same answer whether or not the email has an account.
        return Ok(new { message = "If that email has an account, we have sent a link to reset the password." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var profile = await _accounts.ResetPasswordAsync(request.Token, request.Password, cancellationToken);
            await SignInAsync(profile);
            return Ok(profile);
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(Scheme);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = Scheme)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var profile = await _accounts.GetAsync(CurrentId(), cancellationToken);
        return profile == null ? Unauthorized() : Ok(profile);
    }

    [HttpPut("persona")]
    [Authorize(AuthenticationSchemes = Scheme)]
    public async Task<IActionResult> SetPersona(PersonaRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _accounts.SetPersonaAsync(CurrentId(), request.Persona, cancellationToken));
        }
        catch (StoreException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("orders")]
    [Authorize(AuthenticationSchemes = Scheme)]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        return Ok(await _accounts.ListOrdersAsync(CurrentId(), cancellationToken));
    }

    private int CurrentId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Task SignInAsync(CustomerProfile profile)
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, profile.Id.ToString()),
                new Claim(ClaimTypes.Email, profile.Email)
            },
            Scheme);

        return HttpContext.SignInAsync(Scheme, new ClaimsPrincipal(identity));
    }
}
