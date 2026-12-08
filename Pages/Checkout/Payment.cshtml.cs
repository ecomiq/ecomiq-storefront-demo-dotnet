using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages.Checkout;

public sealed class PaymentModel(ShopContext shop, StorefrontClient api, ILogger<PaymentModel> logger) : PageModel
{
    public Summary Summary { get; private set; } = Summary.Empty;

    public string Contact { get; private set; } = "";

    public string Address { get; private set; } = "";

    public string? Shipping { get; private set; }

    public IReadOnlyList<MethodChoice> Methods { get; private set; } = [];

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
        if (cart.NeedsShipping && cart.ShippingMethods.Count == 0)
        {
            return Redirect("/checkout/shipping");
        }
        var checkout = await api.GetCheckoutAsync(cart.Token, cancellationToken);
        return Show(store, checkout, null);
    }

    public async Task<IActionResult> OnPostAsync(string? paymentMethodCode, CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Redirect("/cart");
        }
        PlacedOrder order;
        try
        {
            order = await api.PlaceOrderAsync(cart.Token, paymentMethodCode ?? "", cancellationToken);
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            var checkout = await api.GetCheckoutAsync(cart.Token, cancellationToken);
            return Show(store, checkout, BuyerMessages.For(error));
        }
        CartCookie.Delete(Response);
        logger.LogInformation("Pedido {OrderNumber} creado", order.OrderNumber);
        if (order.RedirectUrl is not null)
        {
            return Redirect(order.RedirectUrl);
        }
        return Redirect($"/orders/{order.StatusToken}");
    }

    private PageResult Show(Store store, CartCheckout checkout, string? error)
    {
        var money = new Money(checkout.Cart.CurrencyCode, store.CountryCode);
        Methods = checkout.PaymentMethods.Methods
            .Where(method => method.IsSupported)
            .Select(method => new MethodChoice(method.Code, method.Name, method.Description))
            .ToList();
        Summary = Summary.For(checkout.Cart, money);
        Contact = Addresses.Contact(checkout.Cart);
        Address = Addresses.Line(checkout.Cart.ShippingAddress);
        Shipping = ShippingLine(checkout.Cart, money);
        Error = error;
        if (error is not null)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        return Page();
    }

    private static string? ShippingLine(Cart cart, Money money)
    {
        if (cart.ShippingMethods.Count == 0)
        {
            return null;
        }
        var price = money.OrFree(cart.Totals.ShippingTotal);
        var names = cart.ShippingMethods
            .Select(method => method.Name)
            .Where(name => !string.IsNullOrEmpty(name))
            .ToList();
        if (names.Count == 0)
        {
            return price;
        }
        return $"{string.Join(", ", names)} · {price}";
    }
}
