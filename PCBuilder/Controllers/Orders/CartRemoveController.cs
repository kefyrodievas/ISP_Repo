using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Authorize(Roles = "Pirkėjas")]
[Route("api/orders/cart/items")]
public sealed class CartRemoveController(CartService cart) : CartControllerBase(cart)
{
    [HttpDelete("{type}/{lineId:int}")]
    public Task<IActionResult> Remove(string type, int lineId, [FromQuery] string version, CancellationToken token) =>
        RunCart(async buyer => Ok(await Cart.RemoveAsync(buyer, type, lineId, version, token)));
}
