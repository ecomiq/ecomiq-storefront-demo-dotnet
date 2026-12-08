using Ganss.Xss;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages.Products;

public sealed class ShowModel(ShopContext shop, StorefrontClient api, IHtmlSanitizer sanitizer) : PageModel
{
    public string Name { get; private set; } = "";

    public string? Brand { get; private set; }

    public IReadOnlyList<GalleryImage> Images { get; private set; } = [];

    public string Price { get; private set; } = "";

    public string? CompareAt { get; private set; }

    public IReadOnlyList<VariantChoice> Variants { get; private set; } = [];

    public bool CanBuy { get; private set; }

    public string Description { get; private set; } = "";

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        return await ShowAsync(store, slug, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(string slug, string? variantId, int quantity, string? buy, CancellationToken cancellationToken)
    {
        var token = CartCookie.Read(Request);
        if (token is null)
        {
            var created = await api.CreateCartAsync(cancellationToken);
            token = created.Token;
        }
        var rejection = await TryAddItemAsync(token, variantId ?? "", quantity, cancellationToken);
        if (rejection is { IsCartGone: true })
        {
            var replacement = await api.CreateCartAsync(cancellationToken);
            token = replacement.Token;
            rejection = await TryAddItemAsync(token, variantId ?? "", quantity, cancellationToken);
        }
        CartCookie.Write(HttpContext, token);
        if (rejection is null)
        {
            return Redirect(buy is null ? "/cart" : "/checkout");
        }
        var store = await shop.LoadAsync(token, cancellationToken);
        Error = BuyerMessages.For(rejection);
        return await ShowAsync(store, slug, cancellationToken);
    }

    private async Task<StorefrontApiException?> TryAddItemAsync(string token, string variantId, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            await api.AddItemAsync(token, variantId, quantity, cancellationToken);
            return null;
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            return error;
        }
    }

    private async Task<IActionResult> ShowAsync(Store store, string slug, CancellationToken cancellationToken)
    {
        Product product;
        try
        {
            product = await api.GetProductAsync(slug, cancellationToken);
        }
        catch (StorefrontApiException error) when (error.Status == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        var money = new Money(store.Currency, store.CountryCode);
        var urls = product.Images.Select(image => image.Url).ToList();
        if (urls.Count == 0 && product.ImageUrl is not null)
        {
            urls.Add(product.ImageUrl);
        }
        var available = product.Variants.FirstOrDefault(variant => variant.IsAvailable);
        Name = product.Name;
        Brand = string.IsNullOrEmpty(product.Brand) ? null : product.Brand;
        Images = urls.Select((url, index) => new GalleryImage(url, index == 0)).ToList();
        Price = money.Format(product.Price);
        CompareAt = money.CompareAt(product.Price, product.CompareAtPrice);
        Variants = product.Variants
            .Select(variant => new VariantChoice(variant.Id, VariantLabel(variant), variant.IsAvailable, variant.Id == available?.Id))
            .ToList();
        CanBuy = available is not null;
        Description = sanitizer.Sanitize(product.Description ?? "");
        if (Error is not null)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        return Page();
    }

    private static string VariantLabel(Variant variant)
    {
        var values = variant.Options.Select(option => option.Value).OfType<string>().ToList();
        if (values.Count > 0)
        {
            return string.Join(" / ", values);
        }
        return variant.Sku ?? "Única";
    }
}
