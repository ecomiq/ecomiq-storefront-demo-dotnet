using Microsoft.Extensions.Caching.Memory;
using Storefront.Ecomiq;

namespace Storefront.Shop;

public sealed class ShopContext(StorefrontClient api, IMemoryCache cache)
{
    private const string StoreKey = "ecomiq:store";
    private static readonly TimeSpan StoreLifetime = TimeSpan.FromMinutes(5);

    public Store? Store { get; private set; }

    public Cart? Cart { get; private set; }

    public string StoreName => Store?.Name ?? "Tienda";

    public int CartCount => Cart?.Items.Sum(item => item.Quantity) ?? 0;

    public Cart? OpenCart
    {
        get
        {
            if (Cart is null || Cart.Items.Count == 0)
            {
                return null;
            }
            return Cart;
        }
    }

    public async Task<Store> GetStoreAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(StoreKey, out Store? cached) && cached is not null)
        {
            return cached;
        }
        var settings = await api.GetSettingsAsync(cancellationToken);
        cache.Set(StoreKey, settings.Store, StoreLifetime);
        return settings.Store;
    }

    public async Task<Store> LoadAsync(string? cartToken, CancellationToken cancellationToken)
    {
        var store = await GetStoreAsync(cancellationToken);
        Store = store;
        Cart = null;
        if (cartToken is not null)
        {
            Cart = await FindOpenCartAsync(cartToken, cancellationToken);
        }
        return store;
    }

    private async Task<Cart?> FindOpenCartAsync(string token, CancellationToken cancellationToken)
    {
        try
        {
            var cart = await api.GetCartAsync(token, cancellationToken);
            if (cart.IsOpen)
            {
                return cart;
            }
            return null;
        }
        catch (StorefrontApiException error) when (error.IsCartGone)
        {
            return null;
        }
    }
}
