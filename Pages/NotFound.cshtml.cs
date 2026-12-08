using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Shop;

namespace Storefront.Pages;

[IgnoreAntiforgeryToken]
public sealed class NotFoundModel(ShopContext shop) : PageModel
{
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        Response.StatusCode = StatusCodes.Status404NotFound;
    }

    public Task OnPostAsync(CancellationToken cancellationToken) => OnGetAsync(cancellationToken);
}
