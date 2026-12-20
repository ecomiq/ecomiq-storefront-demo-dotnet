using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages;

public sealed class CartModel(ShopContext shop, StorefrontClient api) : PageModel
{
    public int Count { get; private set; }

    public IReadOnlyList<CartLine> Lines { get; private set; } = [];

    public string Subtotal { get; private set; } = "";

    public string? Discount { get; private set; }

    public string? Shipping { get; private set; }

    public IReadOnlyList<PromotionLine> ShippingPromotions { get; private set; } = [];

    public string? Tax { get; private set; }

    public string Total { get; private set; } = "";

    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        Show(store, null);
    }

    public async Task<IActionResult> OnPostUpdateAsync(string itemId, int quantity, CancellationToken cancellationToken)
    {
        var token = CartCookie.Read(Request);
        if (token is null)
        {
            return Redirect("/cart");
        }
        try
        {
            await api.UpdateItemAsync(token, itemId, quantity, cancellationToken);
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            var store = await shop.LoadAsync(token, cancellationToken);
            return Show(store, BuyerMessages.For(error));
        }
        return Redirect("/cart");
    }

    public async Task<IActionResult> OnPostRemoveAsync(string itemId, CancellationToken cancellationToken)
    {
        var token = CartCookie.Read(Request);
        if (token is null)
        {
            return Redirect("/cart");
        }
        try
        {
            await api.RemoveItemAsync(token, itemId, cancellationToken);
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            var store = await shop.LoadAsync(token, cancellationToken);
            return Show(store, BuyerMessages.For(error));
        }
        return Redirect("/cart");
    }

    private PageResult Show(Store store, string? error)
    {
        Error = error;
        if (error is not null)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Page();
        }
        var money = new Money(cart.CurrencyCode, store.CountryCode);
        Count = cart.Items.Sum(item => item.Quantity);
        Lines = cart.Items
            .Select(item => new CartLine(
                item.Id,
                ProductUrl(item.ProductHandle),
                item.Title,
                Variants.Of(item.Title, item.VariantLabel),
                item.Thumbnail,
                money.Format(item.UnitPrice),
                item.Quantity,
                Math.Max(item.Quantity - 1, 0),
                item.Quantity + 1,
                money.Format(item.UnitPrice * item.Quantity)))
            .ToList();
        Subtotal = money.Format(cart.Totals.Subtotal);
        Discount = money.Discount(Summary.ItemsDiscount(cart.Totals));
        if (cart.ShippingMethods.Count > 0)
        {
            Shipping = money.OrFree(cart.Totals.ShippingTotal);
        }
        ShippingPromotions = Summary.ShippingPromotionsOf(cart, money);
        Tax = money.Tax(cart.Totals.TaxTotal);
        Total = money.Format(cart.Totals.Total);
        return Page();
    }

    private static string ProductUrl(string? handle)
    {
        if (handle is null)
        {
            return "/";
        }
        return $"/products/{Uri.EscapeDataString(handle)}";
    }
}
