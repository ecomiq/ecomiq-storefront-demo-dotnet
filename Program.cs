using System.Text.Encodings.Web;
using System.Text.Unicode;
using Ganss.Xss;
using Microsoft.Extensions.WebEncoders;
using Storefront.Ecomiq;
using Storefront.Shop;

var builder = WebApplication.CreateBuilder(args);

var options = builder.Configuration.GetSection("Ecomiq").Get<EcomiqOptions>();
if (options is null || string.IsNullOrWhiteSpace(options.Store))
{
    Console.Error.WriteLine("Falta Ecomiq:Store. Escribe el slug de tu tienda en appsettings.json o en la variable Ecomiq__Store.");
    return 1;
}

builder.Services.AddHttpClient<StorefrontClient>(client =>
{
    client.BaseAddress = new Uri(options.ApiUrl.TrimEnd('/') + "/");
    client.DefaultRequestHeaders.Add("x-Store-Domain", options.Store);
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.Configure<WebEncoderOptions>(encoder => encoder.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IHtmlSanitizer, HtmlSanitizer>();
builder.Services.AddScoped<ShopContext>();
builder.Services.AddRazorPages();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/error",
    StatusCodeSelector = ErrorStatus,
});
app.UseStatusCodePagesWithReExecute("/not-found");

app.MapGet("/geo/provinces", async (string departmentCode, ShopContext shop, StorefrontClient api, CancellationToken cancellationToken) =>
{
    var store = await shop.GetStoreAsync(cancellationToken);
    return await api.ListProvincesAsync(store.CountryCode, departmentCode, cancellationToken);
});

app.MapGet("/geo/districts", async (string provinceCode, ShopContext shop, StorefrontClient api, CancellationToken cancellationToken) =>
{
    var store = await shop.GetStoreAsync(cancellationToken);
    return await api.ListDistrictsAsync(store.CountryCode, provinceCode, cancellationToken);
});

app.MapMethods("/orders/{token}/payment-return", [HttpMethods.Get, HttpMethods.Post], (string token, HttpResponse response) =>
{
    var target = "/";
    if (Tokens.IsValid(token))
    {
        target = $"/orders/{token}";
    }
    response.Headers.CacheControl = "private, no-store";
    response.Headers.Location = target;
    return Results.StatusCode(StatusCodes.Status303SeeOther);
});

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
return 0;

static int ErrorStatus(Exception exception)
{
    if (exception is StorefrontApiException or HttpRequestException or TaskCanceledException)
    {
        return StatusCodes.Status502BadGateway;
    }
    return StatusCodes.Status500InternalServerError;
}
