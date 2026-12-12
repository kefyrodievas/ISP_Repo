using PCBuilder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class CartController(CartService cart) : CartControllerBase(cart)
{
    [Authorize(Roles = "Pirkėjas")]
    [HttpGet("cart")]
    public Task<IActionResult> GetCart(CancellationToken token) =>
        RunCart(async buyer => Ok(await Cart.ReadAsync(buyer, token)));

    [Authorize(Roles = "Pirkėjas")]
    [HttpGet("cart/quantities")]
    public Task<IActionResult> Quantities(CancellationToken token) =>
        RunCart(async buyer => Ok(await Cart.QuantitiesAsync(buyer, token)));

    [Authorize(Roles = "Pirkėjas")]
    [HttpGet("cart/configurations")]
    public Task<IActionResult> Configurations(CancellationToken token) =>
        RunCart(async buyer => Ok(await Cart.ConfigurationOptionsAsync(buyer, token)));

    [AllowAnonymous]
    [HttpGet("parts/{partId:int}")]
    [EndpointSummary("Get the current database price and stock for a cart part")]
    [ProducesResponseType<CartItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartItemResponse>> GetCartPart(
        int partId,
        [FromQuery] int quantity,
        CancellationToken cancellationToken)
    {
        if (quantity is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisingas kiekis",
                Detail = "Kiekis turi būti nuo 1 iki 100."
            });
        }

        var part = await Cart.GetCartPartAsync(partId, quantity, cancellationToken);
        return part is null
            ? NotFound(new ProblemDetails
            {
                Title = "Prekė nerasta",
                Detail = "Pasirinkta prekė šiuo metu nepasiekiama. Pasirinkite kitą prekę arba bandykite vėliau."
            })
            : Ok(part);
    }

    [AllowAnonymous]
    [HttpGet("configurations/{configurationId:int}")]
    [EndpointSummary("Get the current database price for a cart configuration")]
    [ProducesResponseType<CartItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartItemResponse>> GetCartConfiguration(
        int configurationId,
        [FromQuery] int quantity,
        CancellationToken cancellationToken)
    {
        if (quantity is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisingas kiekis",
                Detail = "Kiekis turi būti nuo 1 iki 100."
            });
        }

        var storedConfiguration = await Cart.GetCartConfigurationAsync(
            configurationId,
            quantity,
            cancellationToken);
        return storedConfiguration is null ? NotFound() : Ok(storedConfiguration);
    }
}
