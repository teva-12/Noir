using System.Text.RegularExpressions;

namespace Noir.Application.Orders;

public static partial class EgyptianPhone
{
    [GeneratedRegex(@"^01[0125]\d{8}$")]
    private static partial Regex MobilePattern();

    // Accepts 010 1234 5678, +20 10 1234 5678, 0020..., and Arabic-Indic digits. Returns the local 01XXXXXXXXX form.
    public static bool TryNormalize(string? input, out string phone)
    {
        phone = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var digits = new System.Text.StringBuilder();
        foreach (char c in input)
        {
            if (c >= '٠' && c <= '٩')
            {
                digits.Append((char)('0' + (c - '٠')));
            }
            else if (c >= '۰' && c <= '۹')
            {
                digits.Append((char)('0' + (c - '۰')));
            }
            else if (char.IsAsciiDigit(c) || c == '+')
            {
                digits.Append(c);
            }
            else if (!(char.IsWhiteSpace(c) || c is '-' or '(' or ')'))
            {
                return false;
            }
        }

        string value = digits.ToString();
        foreach (string prefix in new[] { "+201", "00201", "201" })
        {
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                value = "01" + value[prefix.Length..];
                break;
            }
        }

        if (!MobilePattern().IsMatch(value))
        {
            return false;
        }

        phone = value;
        return true;
    }
}
