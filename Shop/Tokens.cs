using System.Diagnostics.CodeAnalysis;

namespace Storefront.Shop;

public static class Tokens
{
    public static bool IsValid([NotNullWhen(true)] string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        return value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }
}
