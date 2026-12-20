using System.Globalization;

namespace Storefront.Shop;

public sealed class Money
{
    private static readonly HashSet<string> WholeCurrencies = ["CLP", "COP", "PYG", "JPY", "KRW", "VND", "ISK", "UGX", "XAF", "XOF"];
    private static readonly HashSet<string> CommaDecimalCountries = ["AR", "BO", "BR", "CL", "CO", "EC", "ES", "PY", "UY"];

    private readonly string symbol;
    private readonly int digits = 2;
    private readonly NumberFormatInfo format = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();

    public Money(string currency, string country)
    {
        var code = currency.ToUpperInvariant();
        symbol = Symbol(code);
        if (WholeCurrencies.Contains(code))
        {
            digits = 0;
        }
        if (CommaDecimalCountries.Contains(country.ToUpperInvariant()))
        {
            format.NumberGroupSeparator = ".";
            format.NumberDecimalSeparator = ",";
        }
    }

    public string Format(decimal amount)
    {
        var rounded = Math.Round(Math.Abs(amount), digits, MidpointRounding.AwayFromZero);
        var sign = "";
        if (amount < 0 && rounded != 0)
        {
            sign = "-";
        }
        return $"{sign}{symbol} {rounded.ToString("N" + digits, format)}";
    }

    public string OrFree(decimal amount)
    {
        if (amount == 0)
        {
            return "Gratis";
        }
        return Format(amount);
    }

    public (string Price, string? Original) Rate(decimal price, decimal? discountedPrice)
    {
        if (discountedPrice is not decimal discounted || discounted >= price)
        {
            return (OrFree(price), null);
        }
        return (OrFree(discounted), Format(price));
    }

    public string? Discount(decimal amount)
    {
        if (amount == 0)
        {
            return null;
        }
        return Format(-Math.Abs(amount));
    }

    public string? Tax(decimal amount)
    {
        if (amount <= 0)
        {
            return null;
        }
        return Format(amount);
    }

    public string? CompareAt(decimal price, decimal? compareAtPrice)
    {
        if (compareAtPrice is not decimal value || value <= price)
        {
            return null;
        }
        return Format(value);
    }

    private static string Symbol(string currency) => currency switch
    {
        "PEN" => "S/",
        "BRL" => "R$",
        "EUR" => "€",
        "USD" or "COP" or "CLP" or "MXN" or "ARS" or "UYU" => "$",
        _ => currency,
    };
}
