namespace Storefront.Ecomiq;

public sealed record NewCartRequest;

public sealed record AddItemRequest(string VariantId, int Quantity);

public sealed record ItemQuantityRequest(int Quantity);

public sealed record BuyerRequest(string Email, string Phone, string FirstName, string LastName);

public sealed record AddressesRequest(AddressRequest ShippingAddress);

public sealed record AddressRequest(
    string Name,
    string Phone,
    string Address1,
    string? Address2,
    string Department,
    string DepartmentCode,
    string Province,
    string ProvinceCode,
    string? District,
    string? DistrictCode,
    string City,
    string CountryCode);

public sealed record ShippingMethodRequest(
    string? SellerId,
    string? ShippingProfileId,
    string ShippingMethodId,
    string? RateId,
    string Target,
    string? TargetId,
    string? ServiceCode)
{
    public static ShippingMethodRequest For(ShippingGroup group, ShippingRate rate) => new(
        group.SellerId,
        group.ShippingProfileId,
        rate.ShippingMethodId,
        rate.RateId,
        rate.Target,
        rate.TargetId,
        rate.ServiceCode);
}

public sealed record PlaceOrderRequest(string PaymentMethodCode);
