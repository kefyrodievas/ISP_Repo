using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Authorize(Roles = "Pirkėjas")]
[Route("api/orders/cart/items")]
public sealed class CartAddController(CartService cart) : CartControllerBase(cart)
{
    [HttpPost]
    public Task<IActionResult> Add([FromBody] CreateOrderItemRequest item, CancellationToken token) =>
        RunCart(async buyer => Ok(await Cart.AddAsync(buyer, item, token)));
}
