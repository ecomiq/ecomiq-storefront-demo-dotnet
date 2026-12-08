using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages;

public sealed class IndexModel(ShopContext shop, StorefrontClient api) : PageModel
{
    private const int PageSize = 24;

    public string Heading { get; private set; } = "Productos";

    public string Search { get; private set; } = "";

    public int Count { get; private set; }

    public IReadOnlyList<ProductCard> Products { get; private set; } = [];

    public IReadOnlyList<PageLink> Pages { get; private set; } = [];

    public string? PreviousUrl { get; private set; }

    public string? NextUrl { get; private set; }

    public async Task OnGetAsync(
        [FromQuery(Name = "page")] int? pageNumber,
        [FromQuery(Name = "q")] string? search,
        CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        Search = search?.Trim() ?? "";
        var page = Math.Max(pageNumber ?? 1, 1);
        var result = await api.ListProductsAsync(page, PageSize, Search, cancellationToken);
        var money = new Money(store.Currency, store.CountryCode);
        Products = result.Products
            .Select((product, index) => new ProductCard(
                $"/products/{Uri.EscapeDataString(product.Slug)}",
                product.Name,
                string.IsNullOrEmpty(product.Brand) ? null : product.Brand,
                product.ImageUrl,
                money.Format(product.Price),
                money.CompareAt(product.Price, product.CompareAtPrice),
                !product.IsAvailable,
                index < 4))
            .ToList();
        Count = result.TotalCount;
        if (Search.Length > 0)
        {
            Heading = $"Resultados para «{Search}»";
        }
        if (result.TotalPages <= 1)
        {
            return;
        }
        var current = Math.Min(page, result.TotalPages);
        if (current > 1)
        {
            PreviousUrl = CatalogUrl(current - 1);
        }
        if (current < result.TotalPages)
        {
            NextUrl = CatalogUrl(current + 1);
        }
        Pages = PageLinks(current, result.TotalPages);
    }

    private List<PageLink> PageLinks(int current, int total)
    {
        var numbers = Enumerable.Range(1, total).ToList();
        if (total > 7)
        {
            numbers = new SortedSet<int> { 1, Math.Max(current - 1, 1), current, Math.Min(current + 1, total), total }.ToList();
        }
        var links = new List<PageLink>();
        var previous = 0;
        foreach (var number in numbers)
        {
            if (previous != 0 && number > previous + 1)
            {
                links.Add(new PageLink("…", null, false));
            }
            links.Add(new PageLink(number.ToString(), CatalogUrl(number), number == current));
            previous = number;
        }
        return links;
    }

    private string CatalogUrl(int page)
    {
        var query = new List<string>();
        if (Search.Length > 0)
        {
            query.Add($"q={Uri.EscapeDataString(Search)}");
        }
        if (page > 1)
        {
            query.Add($"page={page}");
        }
        if (query.Count == 0)
        {
            return "/";
        }
        return "/?" + string.Join('&', query);
    }
}
