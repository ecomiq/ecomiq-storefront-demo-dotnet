# Tienda de ejemplo en .NET

Tienda de ejemplo sobre la [Storefront API de Ecomiq](https://docs.ecomiq.pe/es/docs/storefront), hecha con ASP.NET Core Razor Pages. Las páginas se arman en el servidor; el JavaScript solo agrega los botones de cantidad y carga provincias y distritos al elegir la dirección.

Incluye catálogo con búsqueda, ficha de producto, carrito, checkout en tres pasos (datos, envío y pago) y la página del pedido con su estado y cómo pagarlo. El diseño es el del tema Básico de Ecomiq.

## Requisitos

- .NET SDK 10.
- Una tienda en Ecomiq.

## Cómo correrla

Pasa el slug de tu tienda en la variable `Ecomiq__Store`:

```bash
Ecomiq__Store=mi-tienda dotnet run
```

También puedes escribirlo en `Ecomiq:Store` de `appsettings.json`. La tienda queda en http://localhost:4000.

## Configuración

| Clave | Qué es | Por defecto |
| --- | --- | --- |
| `Ecomiq:Store` | Slug o dominio de la tienda. Va en el header `x-Store-Domain` de cada llamada. | Obligatoria |
| `Ecomiq:ApiUrl` | URL de la Storefront API. | `https://storefront.ecomiq.pe` |

Como variables de entorno se escriben `Ecomiq__Store` y `Ecomiq__ApiUrl`.

## Dónde está cada cosa

- `Ecomiq/StorefrontClient.cs`: cliente tipado de la Storefront API sobre `HttpClient`.
- `Ecomiq/Models.cs` y `Ecomiq/Requests.cs`: lo que devuelve y recibe la API.
- `Pages/`: una Razor Page por ruta.
- `Shop/`: datos de la tienda y del carrito, formato de precios, mensajes para el comprador e íconos.
- `wwwroot/`: CSS, JavaScript y fuentes.

El carrito vive en la API. La tienda solo guarda su token en la cookie `ecomiq_cart`.

## Lo que no hace

- Pagos con tarjeta dentro de la página (`checkoutMode: embedded`): la demo no los muestra.
- Cuentas de cliente, cupones y horarios de entrega.
- Las pasarelas que redirigen devuelven al comprador al dominio principal de la tienda (`/orders/{token}/payment-return`). Para que vuelva a esta demo, publícala en ese dominio.

## Créditos

- Fuente [Instrument Sans](https://github.com/Instrument/instrument-sans), con licencia SIL Open Font License 1.1 (`licenses/instrument-sans.txt`).
- Íconos de [Iconoir](https://iconoir.com), con licencia MIT (`licenses/iconoir.txt`).

## Licencia

Código con licencia [MIT](LICENSE).
