namespace Storefront.Ecomiq;

public sealed class StorefrontApiException(int status, Problem problem)
    : Exception($"Storefront API respondió {status} {problem.Code} {problem.Detail}")
{
    public int Status { get; } = status;

    public string? Code { get; } = problem.Code;

    public IReadOnlyCollection<string> Fields { get; } = FieldNames(problem);

    public bool IsRejection => Status < 500;

    public bool IsCartGone => Code is "Carts.NotFound" or "Carts.NotActive";

    private static string[] FieldNames(Problem problem)
    {
        if (problem.FieldErrors is null)
        {
            return [];
        }
        return [.. problem.FieldErrors.Keys];
    }
}

public sealed record Problem
{
    public string? Code { get; init; }

    public string? Detail { get; init; }

    public Dictionary<string, string[]>? FieldErrors { get; init; }
}
