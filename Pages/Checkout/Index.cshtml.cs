using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Storefront.Ecomiq;
using Storefront.Shop;

namespace Storefront.Pages.Checkout;

public sealed class IndexModel(ShopContext shop, StorefrontClient api) : PageModel
{
    private const string IncompleteLocation = "Elige la ubicación completa de la dirección.";

    public DetailsForm Form { get; private set; } = new();

    public Summary Summary { get; private set; } = Summary.Empty;

    public AreaLabels Labels { get; private set; } = AreaLabels.For("");

    public IReadOnlyList<AreaChoice> Departments { get; private set; } = [];

    public IReadOnlyList<AreaChoice> Provinces { get; private set; } = [];

    public IReadOnlyList<AreaChoice> Districts { get; private set; } = [];

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Redirect("/cart");
        }
        var address = cart.ShippingAddress ?? new Address();
        var form = new DetailsForm
        {
            Email = cart.Email,
            Phone = cart.Phone,
            FirstName = cart.FirstName,
            LastName = cart.LastName,
            Address1 = address.Address1,
            Address2 = address.Address2,
            DepartmentCode = address.DepartmentCode,
            ProvinceCode = address.ProvinceCode,
            DistrictCode = address.DistrictCode,
        };
        var areas = await LoadAreasAsync(store.CountryCode, form, cancellationToken);
        return Show(store, cart, form, areas, null);
    }

    public async Task<IActionResult> OnPostAsync(DetailsForm form, CancellationToken cancellationToken)
    {
        var store = await shop.LoadAsync(CartCookie.Read(Request), cancellationToken);
        var cart = shop.OpenCart;
        if (cart is null)
        {
            return Redirect("/cart");
        }
        form = form.Trimmed();
        var areas = await LoadAreasAsync(store.CountryCode, form, cancellationToken);
        var department = areas.Departments.FirstOrDefault(area => area.Code == form.DepartmentCode);
        var province = areas.Provinces.FirstOrDefault(area => area.Code == form.ProvinceCode);
        var district = areas.Districts.FirstOrDefault(area => area.Code == form.DistrictCode);
        if (department is null || province is null)
        {
            return Show(store, cart, form, areas, IncompleteLocation);
        }
        if (areas.Districts.Count > 0 && district is null)
        {
            return Show(store, cart, form, areas, IncompleteLocation);
        }
        var buyer = new BuyerRequest(form.Email ?? "", form.Phone ?? "", form.FirstName ?? "", form.LastName ?? "");
        var address = new AddressRequest(
            Name: $"{form.FirstName} {form.LastName}",
            Phone: form.Phone ?? "",
            Address1: form.Address1 ?? "",
            Address2: form.Address2,
            Department: department.Name,
            DepartmentCode: department.Code,
            Province: province.Name,
            ProvinceCode: province.Code,
            District: district?.Name,
            DistrictCode: district?.Code,
            City: province.Name,
            CountryCode: store.CountryCode);
        try
        {
            await api.UpdateBuyerAsync(cart.Token, buyer, cancellationToken);
            await api.UpdateShippingAddressAsync(cart.Token, address, cancellationToken);
        }
        catch (StorefrontApiException error) when (error.IsRejection)
        {
            return Show(store, cart, form, areas, BuyerMessages.For(error));
        }
        return Redirect("/checkout/shipping");
    }

    private async Task<AddressAreas> LoadAreasAsync(string country, DetailsForm form, CancellationToken cancellationToken)
    {
        var departments = await api.ListDepartmentsAsync(country, cancellationToken);
        IReadOnlyList<Area> provinces = [];
        if (form.DepartmentCode is not null && departments.Any(area => area.Code == form.DepartmentCode))
        {
            provinces = await api.ListProvincesAsync(country, form.DepartmentCode, cancellationToken);
        }
        IReadOnlyList<Area> districts = [];
        if (form.ProvinceCode is not null && provinces.Any(area => area.Code == form.ProvinceCode))
        {
            districts = await api.ListDistrictsAsync(country, form.ProvinceCode, cancellationToken);
        }
        return new AddressAreas(departments, provinces, districts);
    }

    private PageResult Show(Store store, Cart cart, DetailsForm form, AddressAreas areas, string? error)
    {
        Form = form;
        Summary = Summary.For(cart, new Money(cart.CurrencyCode, store.CountryCode));
        Labels = AreaLabels.For(store.CountryCode);
        Departments = Choices(areas.Departments, form.DepartmentCode);
        Provinces = Choices(areas.Provinces, form.ProvinceCode);
        Districts = Choices(areas.Districts, form.DistrictCode);
        Error = error;
        if (error is not null)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        }
        return Page();
    }

    private static List<AreaChoice> Choices(IReadOnlyList<Area> areas, string? selected) =>
        areas.Select(area => new AreaChoice(area.Code, area.Name, area.Code == selected)).ToList();

    private sealed record AddressAreas(IReadOnlyList<Area> Departments, IReadOnlyList<Area> Provinces, IReadOnlyList<Area> Districts);
}
