using Storefront.Ecomiq;

namespace Storefront.Shop;

public static class BuyerMessages
{
    public static string For(StorefrontApiException error)
    {
        if (error.Status == StatusCodes.Status429TooManyRequests)
        {
            return "Hiciste muchos intentos seguidos. Espera unos segundos y vuelve a probar.";
        }
        return error.Code switch
        {
            "Catalog.InsufficientStock" => "No hay stock para esa cantidad. Prueba con menos unidades.",
            "Catalog.VariantNotFound" => "Esa variante ya no está a la venta.",
            "Carts.NotFound" or "Carts.NotActive" => "Tu carrito ya no está disponible. Vuelve a agregar los productos.",
            "Checkout.InProgress" => "Ya estamos procesando tu pedido. Espera un momento.",
            "ShippingMethods.RateNotFound" => "Ese envío ya no está disponible. Elige otro.",
            "Payments.MethodNotAvailable" => "Ese método de pago ya no está disponible. Elige otro.",
            "Payments.Rejected" => "La pasarela rechazó el pago. Prueba con otro método.",
            "Promotions.CodeNoLongerApplies" or "Promotions.NoLongerApplies" => "Un descuento dejó de aplicar y cambió el total. Revísalo y confirma otra vez.",
            "Common.Validation" => Validation(error.Fields),
            null => "No pudimos completar este paso. Inténtalo de nuevo.",
            var code => $"No pudimos completar este paso ({code}). Inténtalo de nuevo.",
        };
    }

    private static string Validation(IEnumerable<string> fields)
    {
        var labels = new List<string>();
        foreach (var field in fields)
        {
            var label = Label(field[(field.LastIndexOf('.') + 1)..]);
            if (label is not null && !labels.Contains(label))
            {
                labels.Add(label);
            }
        }
        if (labels.Count == 0)
        {
            return "Revisa los datos e inténtalo de nuevo.";
        }
        return $"Revisa estos datos: {string.Join(", ", labels)}.";
    }

    private static string? Label(string field) => field switch
    {
        "email" => "correo",
        "phone" => "teléfono",
        "firstName" or "name" => "nombre",
        "lastName" => "apellido",
        "address1" => "dirección",
        "department" or "departmentCode" or "province" or "provinceCode" or "city" or "district" or "districtCode" => "ubicación",
        _ => null,
    };
}
