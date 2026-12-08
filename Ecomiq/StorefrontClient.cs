using System.Net.Http.Json;
using System.Text.Json;

namespace Storefront.Ecomiq;

public sealed class StorefrontClient(HttpClient http)
{
    public Task<Settings> GetSettingsAsync(CancellationToken cancellationToken) =>
        SendAsync<Settings>(HttpMethod.Get, "v1/settings", null, cancellationToken);

    public Task<ProductPage> ListProductsAsync(int page, int pageSize, string search, CancellationToken cancellationToken)
    {
        var path = $"v1/products?page={page}&pageSize={pageSize}";
        if (search.Length > 0)
        {
            path += $"&search={Uri.EscapeDataString(search)}";
        }
        return SendAsync<ProductPage>(HttpMethod.Get, path, null, cancellationToken);
    }

    public Task<Product> GetProductAsync(string slug, CancellationToken cancellationToken) =>
        SendAsync<Product>(HttpMethod.Get, $"v1/products/{Segment(slug)}", null, cancellationToken);

    public Task<Cart> CreateCartAsync(CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Post, "v1/carts", new NewCartRequest(), cancellationToken);

    public Task<Cart> GetCartAsync(string token, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Get, $"v1/carts/{Segment(token)}", null, cancellationToken);

    public Task<Cart> AddItemAsync(string token, string variantId, int quantity, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Post, $"v1/carts/{Segment(token)}/items", new AddItemRequest(variantId, quantity), cancellationToken);

    public Task<Cart> UpdateItemAsync(string token, string itemId, int quantity, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Patch, $"v1/carts/{Segment(token)}/items/{Segment(itemId)}", new ItemQuantityRequest(quantity), cancellationToken);

    public async Task RemoveItemAsync(string token, string itemId, CancellationToken cancellationToken)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"v1/carts/{Segment(token)}/items/{Segment(itemId)}", null, cancellationToken);
    }

    public Task<Cart> UpdateBuyerAsync(string token, BuyerRequest buyer, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Patch, $"v1/carts/{Segment(token)}/buyer", buyer, cancellationToken);

    public Task<Cart> UpdateShippingAddressAsync(string token, AddressRequest address, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Patch, $"v1/carts/{Segment(token)}/addresses", new AddressesRequest(address), cancellationToken);

    public Task<ShippingOptions> ListShippingOptionsAsync(string token, CancellationToken cancellationToken) =>
        SendAsync<ShippingOptions>(HttpMethod.Get, $"v1/carts/{Segment(token)}/shipping-options", null, cancellationToken);

    public Task<Cart> SetShippingMethodAsync(string token, ShippingMethodRequest method, CancellationToken cancellationToken) =>
        SendAsync<Cart>(HttpMethod.Put, $"v1/carts/{Segment(token)}/shipping-method", method, cancellationToken);

    public Task<CartCheckout> GetCheckoutAsync(string token, CancellationToken cancellationToken) =>
        SendAsync<CartCheckout>(HttpMethod.Get, $"v1/carts/{Segment(token)}/checkout", null, cancellationToken);

    public Task<PlacedOrder> PlaceOrderAsync(string token, string paymentMethodCode, CancellationToken cancellationToken) =>
        SendAsync<PlacedOrder>(HttpMethod.Post, $"v1/carts/{Segment(token)}/checkout", new PlaceOrderRequest(paymentMethodCode), cancellationToken);

    public Task<OrderStatus> GetOrderStatusAsync(string statusToken, CancellationToken cancellationToken) =>
        SendAsync<OrderStatus>(HttpMethod.Get, $"v1/orders/status/{Segment(statusToken)}", null, cancellationToken);

    public Task<IReadOnlyList<Area>> ListDepartmentsAsync(string country, CancellationToken cancellationToken) =>
        SendAsync<IReadOnlyList<Area>>(HttpMethod.Get, $"v1/geo/departments?countryCode={Uri.EscapeDataString(country)}", null, cancellationToken);

    public Task<IReadOnlyList<Area>> ListProvincesAsync(string country, string departmentCode, CancellationToken cancellationToken) =>
        SendAsync<IReadOnlyList<Area>>(HttpMethod.Get, $"v1/geo/provinces?countryCode={Uri.EscapeDataString(country)}&departmentCode={Uri.EscapeDataString(departmentCode)}", null, cancellationToken);

    public Task<IReadOnlyList<Area>> ListDistrictsAsync(string country, string provinceCode, CancellationToken cancellationToken) =>
        SendAsync<IReadOnlyList<Area>>(HttpMethod.Get, $"v1/geo/districts?countryCode={Uri.EscapeDataString(country)}&provinceCode={Uri.EscapeDataString(provinceCode)}", null, cancellationToken);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendRawAsync(method, path, body, cancellationToken);
        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        if (value is null)
        {
            throw new InvalidOperationException($"Storefront API respondió sin cuerpo en {method} {path}.");
        }
        return value;
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }
        var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return response;
        }
        using (response)
        {
            var problem = await ReadProblemAsync(response, cancellationToken);
            throw new StorefrontApiException((int)response.StatusCode, problem);
        }
    }

    private static async Task<Problem> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
            if (problem is null)
            {
                return new Problem();
            }
            return problem;
        }
        catch (JsonException)
        {
            return new Problem();
        }
    }

    private static string Segment(string value) => Uri.EscapeDataString(value);
}
