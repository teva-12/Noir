namespace Noir.Domain.Entities;

// A shopper's account. Guest checkout still works; an account adds saved details and an order history.
public class Customer
{
    public int Id { get; set; }

    // Stored lower-case.
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    // Null for accounts that only ever signed in with Google.
    public string? PasswordHash { get; set; }
    public string? GoogleSubject { get; set; }

    // Only the SHA-256 of the emailed reset token is kept, so a database leak cannot be used to reset passwords.
    public string? ResetTokenHash { get; set; }
    public DateTime? ResetTokenExpiresAt { get; set; }
    public DateTime? ResetRequestedAt { get; set; }

    // Which of the storefront's personalities the shopper picked ("rebel", "minimalist", ...); see Personas.
    public string? Persona { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
