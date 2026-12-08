using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages.Orders;

public sealed class ShowModel(ShopContext shop, StorefrontClient api) : PageModel
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es");

    private static readonly (string Step, string Label)[] Progress =
    [
        (OrderSteps.Confirmed, "Confirmado"),
        (OrderSteps.Shipped, "Enviado"),
        (OrderSteps.OutForDelivery, "En reparto"),
        (OrderSteps.Delivered, "Entregado"),
    ];

    public bool Found { get; private set; }

    public string Token { get; private set; } = "";

    public string Number { get; private set; } = "";

    public string Title { get; private set; } = "";

    public string? Date { get; private set; }

    public IReadOnlyList<ProgressStep> Steps { get; private set; } = [];

    public string? Due { get; private set; }

    public Instructions? Instructions { get; private set; }

    public IReadOnlyList<OrderLine> Lines { get; private set; } = [];

    public ShipTo? ShipTo { get; private set; }

    public string Subtotal { get; private set; } = "";

    public string Shipping { get; private set; } = "";

    public string? Discount { get; private set; }

    public string? Tax { get; private set; }

    public string Total { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync(string token, CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        if (!Tokens.IsValid(token))
        {
            return Missing();
        }
        OrderStatus status;
        try
        {
            status = await api.GetOrderStatusAsync(token, cancellationToken);
        }
        catch (StorefrontApiException error) when (error.Status == StatusCodes.Status404NotFound)
        {
            return Missing();
        }
        var order = status.Order;
        var money = new Money(order.CurrencyCode, store.CountryCode);
        Found = true;
        Token = token;
        Number = order.OrderNumber;
        Title = OrderTitle(status.Step);
        if (order.OrderDate is DateTimeOffset orderDate)
        {
            Date = LongDate(orderDate, store.TimeZone);
        }
        Steps = OrderProgress(status.Step);
        if (status.BalanceDue > 0)
        {
            Due = money.Format(status.BalanceDue);
        }
        Instructions = PaymentInstructions(status, store.TimeZone);
        Lines = order.Items
            .Select(item => new OrderLine(
                ProductUrl(item.ProductHandle),
                item.Thumbnail,
                item.Title,
                Variants.Of(item.Title, item.VariantTitle),
                item.Quantity.ToString("0.####", CultureInfo.InvariantCulture),
                money.Format(item.UnitPrice * item.Quantity)))
            .ToList();
        ShipTo = ShipToOf(order);
        Subtotal = money.Format(order.SubTotal);
        Shipping = money.OrFree(order.Shipping);
        Discount = money.Discount(order.Discount);
        Tax = money.Tax(order.Tax);
        Total = money.Format(order.Total);
        return Page();
    }

    private PageResult Missing()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return Page();
    }

    private static string OrderTitle(string step) => step switch
    {
        OrderSteps.Confirmed => "Pedido confirmado",
        OrderSteps.Shipped => "Pedido enviado",
        OrderSteps.OutForDelivery => "En reparto",
        OrderSteps.Delivered => "Pedido entregado",
        OrderSteps.Cancelled => "Pedido cancelado",
        _ => "Pedido recibido",
    };

    private static List<ProgressStep> OrderProgress(string step)
    {
        if (step == OrderSteps.Cancelled)
        {
            return [];
        }
        var reached = Array.FindIndex(Progress, candidate => candidate.Step == step);
        return Progress
            .Select((candidate, index) => new ProgressStep(candidate.Label, reached >= 0 && index <= reached, index == reached))
            .ToList();
    }

    private static string? ProductUrl(string? handle)
    {
        if (string.IsNullOrEmpty(handle))
        {
            return null;
        }
        return $"/products/{Uri.EscapeDataString(handle)}";
    }

    private static ShipTo? ShipToOf(Order order)
    {
        if (order.ShippingAddress is null)
        {
            return null;
        }
        var line = order.ShippingAddressSummary;
        if (string.IsNullOrEmpty(line))
        {
            line = Addresses.Line(order.ShippingAddress);
        }
        return new ShipTo(order.ShippingAddress.Name, line);
    }

    private static Instructions? PaymentInstructions(OrderStatus status, string timeZone)
    {
        if (status.BalanceDue <= 0)
        {
            return null;
        }
        if (status.PendingPayment is not null)
        {
            return GatewayInstructions(status.PendingPayment, status.PaymentMethods, timeZone);
        }
        return ManualInstructions(status);
    }

    private static Instructions GatewayInstructions(PendingPayment pending, IReadOnlyList<PaymentMethod> methods, string timeZone)
    {
        var method = methods.FirstOrDefault(candidate => candidate.Code == pending.PaymentMethodCode);
        string? expires = null;
        if (pending.ExpiresAt is DateTimeOffset expiresAt)
        {
            expires = LongDate(expiresAt, timeZone);
        }
        return new Instructions(
            Method: method?.Name ?? "Pago pendiente",
            Description: string.IsNullOrEmpty(method?.Description) ? null : method.Description,
            Accounts: [],
            Phone: null,
            Holder: null,
            Code: pending.VoucherCode,
            Qr: pending.QrImageUrl,
            Link: pending.ActionUrl,
            Expires: expires);
    }

    private static Instructions? ManualInstructions(OrderStatus status)
    {
        var payment = status.Order.Payments.LastOrDefault(candidate => candidate.PaymentStatus == PaymentStatuses.Pending);
        if (payment?.PaymentCode is null)
        {
            return null;
        }
        var method = status.PaymentMethods.FirstOrDefault(candidate => candidate.Code == payment.PaymentCode);
        if (method is null)
        {
            return null;
        }
        return new Instructions(
            Method: method.Name,
            Description: string.IsNullOrEmpty(method.Description) ? null : method.Description,
            Accounts: method.BankAccounts.Select(AccountLine).ToList(),
            Phone: method.PhoneNumber,
            Holder: method.AccountHolder,
            Code: null,
            Qr: method.QrImageUrl,
            Link: null,
            Expires: null);
    }

    private static string AccountLine(BankAccount account)
    {
        var kind = account.AccountType switch
        {
            BankAccountTypes.Savings => "Cuenta de ahorros",
            BankAccountTypes.Checking => "Cuenta corriente",
            _ => "Cuenta",
        };
        var line = $"{account.BankName} · {kind} {account.AccountNumber} · {account.AccountHolder}";
        if (account.InterbankAccountNumber is not null)
        {
            line += $" · CCI {account.InterbankAccountNumber}";
        }
        return line;
    }

    private static string LongDate(DateTimeOffset value, string timeZone)
    {
        var local = value;
        if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone))
        {
            local = TimeZoneInfo.ConvertTime(value, zone);
        }
        return local.ToString("d 'de' MMMM 'de' yyyy, HH:mm", Spanish);
    }
}
