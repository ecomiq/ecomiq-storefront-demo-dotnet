using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages.Checkout;

public sealed class ShippingModel(ShopContext shop, StorefrontClient api) : PageModel
{
    public Summary Summary { get; private set; } = Summary.Empty;

    public string Contact { get; private set; } = "";

    public string Address { get; private set; } = "";

    public IReadOnlyList<ShippingGroupChoice> Groups { get; private set; } = [];

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Redirect("/cart");
        }
        if (cart.ShippingAddress is null)
        {
            return Redirect("/checkout");
        }
        var options = await api.ListShippingOptionsAsync(cart.Token, cancellationToken);
        if (options.Groups.Count == 0)
        {
            return Redirect("/checkout/payment");
        }
        return Show(store, cart, options, null);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Redirect("/cart");
        }
        var options = await api.ListShippingOptionsAsync(cart.Token, cancellationToken);
        var form = await Request.ReadFormAsync(cancellationToken);
        var selections = new List<ShippingMethodRequest>();
        for (var index = 0; index < options.Groups.Count; index++)
        {
            var group = options.Groups[index];
            var key = form[$"rate_{index}"].ToString();
            var rate = group.Rates.FirstOrDefault(candidate => candidate.Key == key);
            if (rate is null)
            {
                return Show(store, cart, options, "Elige un envío.");
            }
            selections.Add(ShippingMethodRequest.For(group, rate));
        }
        try
        {
            foreach (var selection in selections)
            {
                await api.SetShippingMethodAsync(cart.Token, selection, cancellationToken);
            }
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            return Show(store, cart, options, BuyerMessages.For(error));
        }
        return Redirect("/checkout/payment");
    }

    private PageResult Show(Store store, Cart cart, ShippingOptions options, string? error)
    {
        var money = new Money(cart.CurrencyCode, store.CountryCode);
        var count = options.Groups.Count;
        Groups = options.Groups
            .Select((group, index) => new ShippingGroupChoice(Legend(index, count, group.SellerName), $"rate_{index}", Rates(group, cart, money)))
            .ToList();
        Summary = Summary.For(cart, money);
        Contact = Addresses.Contact(cart);
        Address = Addresses.Line(cart.ShippingAddress);
        Error = error;
        if (error is not null)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        return Page();
    }

    private static List<RateChoice> Rates(ShippingGroup group, Cart cart, Money money)
    {
        var chosen = cart.ShippingMethods.FirstOrDefault(method =>
            method.SellerId == group.SellerId && method.ShippingProfileId == group.ShippingProfileId);
        return group.Rates
            .Select((rate, position) =>
            {
                var (price, original) = money.Rate(rate.Price, rate.DiscountedPrice);
                return new RateChoice(
                    rate.Key,
                    rate.DisplayName ?? rate.Name,
                    Detail(rate),
                    price,
                    original,
                    IsChecked(rate, position, chosen));
            })
            .ToList();
    }

    private static bool IsChecked(ShippingRate rate, int position, CartShippingMethod? chosen)
    {
        if (chosen is null)
        {
            return position == 0;
        }
        return chosen.Key == rate.Key;
    }

    private static string? Detail(ShippingRate rate)
    {
        if (!string.IsNullOrEmpty(rate.Description))
        {
            return rate.Description;
        }
        if (rate.EstimatedDeliveryDays == 1)
        {
            return "Entrega en 1 día";
        }
        if (rate.EstimatedDeliveryDays is int days)
        {
            return $"Entrega en {days} días";
        }
        return null;
    }

    private static string Legend(int index, int count, string? seller)
    {
        if (count == 1)
        {
            return "Envío";
        }
        var legend = $"Envío {index + 1} de {count}";
        if (!string.IsNullOrEmpty(seller))
        {
            legend += $" · {seller}";
        }
        return legend;
    }
}
