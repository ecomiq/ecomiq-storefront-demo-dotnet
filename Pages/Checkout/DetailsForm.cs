namespace Storefront.Pages.Checkout;

public sealed class DetailsForm
{
    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? Address1 { get; set; }

    public string? Address2 { get; set; }

    public string? DepartmentCode { get; set; }

    public string? ProvinceCode { get; set; }

    public string? DistrictCode { get; set; }

    public DetailsForm Trimmed() => new()
    {
        Email = Clean(Email),
        Phone = Clean(Phone),
        FirstName = Clean(FirstName),
        LastName = Clean(LastName),
        Address1 = Clean(Address1),
        Address2 = Clean(Address2),
        DepartmentCode = DepartmentCode,
        ProvinceCode = ProvinceCode,
        DistrictCode = DistrictCode,
    };

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }
        return trimmed;
    }
}
