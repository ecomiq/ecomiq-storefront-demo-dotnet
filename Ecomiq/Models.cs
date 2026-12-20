namespace Storefront.Ecomiq;

public sealed record Settings(Store Store);

public sealed record Store(string Name, string Currency, string CountryCode, string TimeZone);

public sealed record ProductPage
{
    public IReadOnlyList<ProductSummary> Products { get; init; } = [];

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }
}

public sealed record ProductSummary(
    string Name,
    string Slug,
    string? Brand,
    string? ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    bool IsAvailable);

public sealed record Product
{
    public required string Name { get; init; }

    public required string Slug { get; init; }

    public string? Brand { get; init; }

    public string? Description { get; init; }

    public decimal Price { get; init; }

    public decimal? CompareAtPrice { get; init; }

    public string? ImageUrl { get; init; }

    public IReadOnlyList<ProductImage> Images { get; init; } = [];

    public IReadOnlyList<Variant> Variants { get; init; } = [];
}

public sealed record ProductImage(string Url);

public sealed record Variant
{
    public required string Id { get; init; }

    public string? Sku { get; init; }

    public bool IsAvailable { get; init; }

    public IReadOnlyList<VariantOption> Options { get; init; } = [];
}

public sealed record VariantOption(string? Value);

public static class CartStatuses
{
    public const string InProgress = "inProgress";
    public const string Abandoned = "abandoned";
}

public sealed record Cart
{
    public required string Token { get; init; }

    public required string Status { get; init; }

    public required string CurrencyCode { get; init; }

    public string? Email { get; init; }

    public string? Phone { get; init; }

    public string? FirstName { get; init; }

    public string? LastName { get; init; }

    public Address? ShippingAddress { get; init; }

    public IReadOnlyList<CartItem> Items { get; init; } = [];

    public IReadOnlyList<CartShippingMethod> ShippingMethods { get; init; } = [];

    public IReadOnlyList<CartPromotion> Promotions { get; init; } = [];

    public required CartTotals Totals { get; init; }

    public bool IsOpen => Status is CartStatuses.InProgress or CartStatuses.Abandoned;

    public bool NeedsShipping => Items.Any(item => item.RequiresShipping);
}

public sealed record CartItem(
    string Id,
    string Title,
    string? VariantLabel,
    string? ProductHandle,
    string? Thumbnail,
    int Quantity,
    decimal UnitPrice,
    bool RequiresShipping);

public sealed record CartTotals(decimal Subtotal, decimal DiscountTotal, decimal ShippingOriginalTotal, decimal ShippingTotal, decimal TaxTotal, decimal Total);

public sealed record CartPromotion(string Name, decimal Amount, string Target);

public sealed record Address
{
    public string? Name { get; init; }

    public string? Address1 { get; init; }

    public string? Address2 { get; init; }

    public string? Province { get; init; }

    public string? District { get; init; }

    public string? DepartmentCode { get; init; }

    public string? ProvinceCode { get; init; }

    public string? DistrictCode { get; init; }
}

public sealed record CartShippingMethod(
    string? Name,
    string? SellerId,
    string? ShippingProfileId,
    string ShippingMethodId,
    string? RateId,
    string Target,
    string? TargetId,
    string? ServiceCode)
{
    public string Key => RateKey.Of(ShippingMethodId, RateId, Target, TargetId, ServiceCode);
}

public sealed record ShippingOptions
{
    public IReadOnlyList<ShippingGroup> Groups { get; init; } = [];
}

public sealed record ShippingGroup
{
    public string? SellerId { get; init; }

    public string? ShippingProfileId { get; init; }

    public string? SellerName { get; init; }

    public IReadOnlyList<ShippingRate> Rates { get; init; } = [];
}

public sealed record ShippingRate(
    string ShippingMethodId,
    string? RateId,
    string Name,
    string? DisplayName,
    string? Description,
    string Target,
    string? TargetId,
    string? ServiceCode,
    decimal Price,
    decimal? DiscountedPrice,
    int? EstimatedDeliveryDays)
{
    public string Key => RateKey.Of(ShippingMethodId, RateId, Target, TargetId, ServiceCode);
}

public static class RateKey
{
    public static string Of(string shippingMethodId, string? rateId, string target, string? targetId, string? serviceCode) =>
        string.Join('|', shippingMethodId, rateId ?? "", target, targetId ?? "", serviceCode ?? "");
}

public sealed record CartCheckout(Cart Cart, PaymentMethods PaymentMethods);

public sealed record PaymentMethods
{
    public IReadOnlyList<PaymentMethod> Methods { get; init; } = [];
}

public static class CheckoutModes
{
    public const string Embedded = "embedded";
}

public sealed record PaymentMethod
{
    public required string Code { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public bool IsActive { get; init; }

    public string? CheckoutMode { get; init; }

    public string? PhoneNumber { get; init; }

    public string? AccountHolder { get; init; }

    public string? QrImageUrl { get; init; }

    public IReadOnlyList<BankAccount> BankAccounts { get; init; } = [];

    public bool IsSupported => IsActive && CheckoutMode != CheckoutModes.Embedded;
}

public static class BankAccountTypes
{
    public const string Savings = "savings";
    public const string Checking = "checking";
}

public sealed record BankAccount(
    string BankName,
    string AccountType,
    string AccountNumber,
    string? InterbankAccountNumber,
    string AccountHolder);

public static class PaymentActionKinds
{
    public const string Redirect = "redirect";
}

public sealed record PlacedOrder(string OrderNumber, string StatusToken, Payment? Payment)
{
    public string? RedirectUrl
    {
        get
        {
            if (Payment is null || Payment.ActionKind != PaymentActionKinds.Redirect)
            {
                return null;
            }
            return Payment.Action?.Url;
        }
    }
}

public sealed record Payment(string ActionKind, PaymentAction? Action);

public sealed record PaymentAction(string? Url);

public static class OrderSteps
{
    public const string Pending = "pending";
    public const string Confirmed = "confirmed";
    public const string Shipped = "shipped";
    public const string OutForDelivery = "outForDelivery";
    public const string Delivered = "delivered";
    public const string Cancelled = "cancelled";
}

public static class PaymentStatuses
{
    public const string Pending = "pending";
}

public sealed record OrderStatus
{
    public required Order Order { get; init; }

    public required string Step { get; init; }

    public decimal BalanceDue { get; init; }

    public IReadOnlyList<PaymentMethod> PaymentMethods { get; init; } = [];

    public PendingPayment? PendingPayment { get; init; }
}

public sealed record Order
{
    public required string OrderNumber { get; init; }

    public DateTimeOffset? OrderDate { get; init; }

    public required string CurrencyCode { get; init; }

    public decimal SubTotal { get; init; }

    public decimal Discount { get; init; }

    public decimal Shipping { get; init; }

    public decimal Tax { get; init; }

    public decimal Total { get; init; }

    public Address? ShippingAddress { get; init; }

    public string? ShippingAddressSummary { get; init; }

    public IReadOnlyList<OrderItem> Items { get; init; } = [];

    public IReadOnlyList<OrderPayment> Payments { get; init; } = [];
}

public sealed record OrderItem(string Title, string? VariantTitle, string? Thumbnail, string? ProductHandle, decimal Quantity, decimal SubTotal);

public sealed record OrderPayment(string? PaymentCode, string PaymentStatus);

public sealed record PendingPayment(
    string? PaymentMethodCode,
    string? ActionUrl,
    string? QrImageUrl,
    string? VoucherCode,
    DateTimeOffset? ExpiresAt);

public sealed record Area(string Code, string Name);
