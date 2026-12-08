namespace Storefront.Shop;

public static class CartCookie
{
    private const string Name = "ecomiq_cart";

    public static string? Read(HttpRequest request)
    {
        var token = request.Cookies[Name];
        if (Tokens.IsValid(token))
        {
            return token;
        }
        return null;
    }

    public static void Write(HttpContext context, string token)
    {
        context.Response.Cookies.Append(Name, token, new CookieOptions
        {
            Path = "/",
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromDays(30),
        });
    }

    public static void Delete(HttpResponse response)
    {
        response.Cookies.Delete(Name, new CookieOptions { Path = "/" });
    }
}
