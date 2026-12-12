using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

public abstract class CartControllerBase(CartService cart) : ControllerBase
{
    protected CartService Cart => cart;

    protected async Task<IActionResult> RunCart(Func<int, Task<IActionResult>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var buyer) || buyer <= 0)
            return Unauthorized();
        try
        {
            return await action(buyer);
        }
        catch (CartConflict ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
