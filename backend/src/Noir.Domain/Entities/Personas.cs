namespace Noir.Domain.Entities;

// The personalities from the storefront's "Find Your RΛZZMN" quiz. The keys are stored on the customer.
public static class Personas
{
    public static readonly IReadOnlyList<string> Keys = new[] { "rebel", "minimalist", "romantic", "night-owl" };

    public static bool IsValid(string? key) => key != null && Keys.Contains(key);
}
