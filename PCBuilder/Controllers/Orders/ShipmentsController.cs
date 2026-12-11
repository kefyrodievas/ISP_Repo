using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class ShipmentsController(PcBuilderContext db) : ControllerBase
{
    private const string ApiKey = "mock-shipping-secret";

    [HttpPost("shipping/status")]
    [AllowAnonymous]
    [EndpointSummary("Apply a shipment status notification")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateShippingStatus(
        [FromHeader(Name = "X-Api-Key")] string? apiKey,
        [FromBody] ShippingStatusNotification notification,
        CancellationToken cancellationToken)
    {
        if (apiKey != ApiKey)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Nepavyko patvirtinti užklausos",
                Detail = "Siuntos pranešimas nebuvo priimtas."
            });
        }

        if (string.IsNullOrWhiteSpace(notification.EventId) ||
            string.IsNullOrWhiteSpace(notification.ShipmentCode))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisingas siuntos pranešimas",
                Detail = "Trūksta reikiamos siuntos informacijos."
            });
        }

        if (notification.Status != "Delivered" && notification.Status != "Cancelled")
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisinga siuntos būsena",
                Detail = "Pateikta siuntos būsena negalima."
            });
        }

        var result = await UpdateShippingStatusAsync(
            notification.ShipmentCode,
            notification.Status,
            notification.Timestamp == default
                ? DateTime.UtcNow
                : notification.Timestamp.UtcDateTime,
            cancellationToken);
        return result switch
        {
            OrderMutationResult.Success => Ok(new
            {
                success = true,
                shipmentCode = notification.ShipmentCode,
                status = notification.Status == "Delivered" ? "Pristatytas" : "Atšauktas"
            }),
            OrderMutationResult.NotFound => NotFound(new ProblemDetails
            {
                Title = "Siunta nerasta",
                Detail = "Užsakymas su nurodytu siuntos kodu nerastas."
            }),
            _ => Conflict(new ProblemDetails
            {
                Title = "Siuntos būsenos pakeisti negalima",
                Detail = "Šio užsakymo būsena nebegali būti keičiama."
            })
        };
    }

    private async Task<OrderMutationResult> UpdateShippingStatusAsync(
        string shipmentCode,
        string status,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var delivered = status == "Delivered";
        var deliveryDate = timestamp.ToUniversalTime();
        var updated = await db.Orders
            .Where(x => x.ShipmentCode == shipmentCode && x.Status == "Sumokėtas")
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, delivered ? "Pristatytas" : "Atšauktas")
                    .SetProperty(
                        x => x.DeliveredAt,
                        x => delivered ? deliveryDate : x.DeliveredAt),
                cancellationToken);
        if (updated == 1)
        {
            return OrderMutationResult.Success;
        }

        return await db.Orders.AnyAsync(
            x => x.ShipmentCode == shipmentCode,
            cancellationToken)
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }
}
