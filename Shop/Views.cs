using Storefront.Ecomiq;

namespace Storefront.Shop;

public sealed record ProductCard(string Url, string Name, string? Brand, string? Image, string Price, string? CompareAt, bool SoldOut, bool Eager);

public sealed record PageLink(string Label, string? Url, bool Current);

public sealed record GalleryImage(string Url, bool First);

public sealed record VariantChoice(string Id, string Label, bool Available, bool Selected);

public sealed record CartLine(
    string Id,
    string Url,
    string Title,
    string? Variant,
    string? Image,
    string UnitPrice,
    int Quantity,
    int Less,
    int More,
    string Total);

public sealed record SummaryLine(string? Image, int Quantity, string Title, string? Variant, string Total);

public sealed record Summary(
    IReadOnlyList<SummaryLine> Lines,
    string Subtotal,
    string Shipping,
    IReadOnlyList<PromotionLine> ShippingPromotions,
    string? Discount,
    string? Tax,
    string Total,
    string Currency)
{
    public static readonly Summary Empty = new([], "", "", [], null, null, "", "");

    public static Summary For(Cart cart, Money money)
    {
        var shipping = "Por calcular";
        if (cart.ShippingMethods.Count > 0)
        {
            shipping = money.OrFree(cart.Totals.ShippingTotal);
        }
        var lines = cart.Items
            .Select(item => new SummaryLine(
                item.Thumbnail,
                item.Quantity,
                item.Title,
                Variants.Of(item.Title, item.VariantLabel),
                money.Format(item.UnitPrice * item.Quantity)))
            .ToList();
        return new Summary(
            lines,
            money.Format(cart.Totals.Subtotal),
            shipping,
            ShippingPromotionsOf(cart, money),
            money.Discount(ItemsDiscount(cart.Totals)),
            money.Tax(cart.Totals.TaxTotal),
            money.Format(cart.Totals.Total),
            cart.CurrencyCode);
    }

    public static decimal ItemsDiscount(CartTotals totals) =>
        totals.DiscountTotal - (totals.ShippingOriginalTotal - totals.ShippingTotal);

    public static IReadOnlyList<PromotionLine> ShippingPromotionsOf(Cart cart, Money money) =>
        cart.Promotions
            .Where(promotion => promotion.Target == "shipping" && promotion.Amount > 0)
            .Select(promotion => new PromotionLine(promotion.Name, money.Format(-promotion.Amount)))
            .ToList();
}

public sealed record PromotionLine(string Name, string Amount);

public static class Variants
{
    public static string? Of(string title, string? label)
    {
        if (string.IsNullOrEmpty(label) || label == title)
        {
            return null;
        }
        return label;
    }
}

public static class Addresses
{
    public static string Line(Address? address)
    {
        if (address is null)
        {
            return "";
        }
        string?[] parts = [address.Address1, address.District, address.Province];
        return string.Join(", ", parts.Where(part => !string.IsNullOrEmpty(part)));
    }

    public static string Contact(Cart cart)
    {
        string?[] parts = [cart.Email, cart.Phone];
        return string.Join(" · ", parts.Where(part => !string.IsNullOrEmpty(part)));
    }
}

public sealed record AreaChoice(string Code, string Name, bool Selected);

public sealed record AreaLabels(string Level1, string Level2, string Level3)
{
    public static AreaLabels For(string country) => country switch
    {
        "PE" => new("Departamento", "Provincia", "Distrito"),
        "CO" => new("Departamento", "Municipio", "Localidad"),
        _ => new("Región", "Ciudad", "Distrito"),
    };
}

public sealed record ShippingGroupChoice(string Legend, string Field, IReadOnlyList<RateChoice> Rates);

public sealed record RateChoice(string Key, string Name, string? Detail, string Price, string? Original, bool Checked);

public sealed record MethodChoice(string Code, string Name, string? Description);

public sealed record ProgressStep(string Label, bool Done, bool Current);

public sealed record OrderLine(string? Url, string? Image, string Title, string? Variant, string Quantity, string Total);

public sealed record ShipTo(string? Name, string Address);

public sealed record Instructions(
    string Method,
    string? Description,
    IReadOnlyList<string> Accounts,
    string? Phone,
    string? Holder,
    string? Code,
    string? Qr,
    string? Link,
    string? Expires);

public sealed record Message(string Heading, string Text);
