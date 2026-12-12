using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class ShipmentsController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IServiceProvider serviceProvider,
    ILogger<ShipmentsController> logger) : ControllerBase
{
    private const string ApiKey = "mock-shipping-secret";

    internal async Task<CreateShipmentResponse?> OrderShipmentAsync(
        int orderId,
        DeliveryAddress address,
        CancellationToken cancellationToken)
    {
        var shippingBaseUrl =
            configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5001";
        try
        {
            // Siuntų valdyklis -> Siuntų tarnybos sąsaja (POST /api/shipments)
            using var shipmentResponse = await httpClientFactory.CreateClient().PostAsJsonAsync(
                $"{shippingBaseUrl}/api/shipments",
                new CreateShipmentRequest(
                    orderId.ToString(CultureInfo.InvariantCulture),
                    address),
                cancellationToken);
            var shipment = await shipmentResponse.Content
                .ReadFromJsonAsync<CreateShipmentResponse>(cancellationToken);
            if (!shipmentResponse.IsSuccessStatusCode ||
                shipment is not { Success: true, ShipmentCode: not null })
            {
                logger.LogWarning(
                    "Payment succeeded but shipment ordering failed for order {OrderId}: {Message}",
                    orderId,
                    shipment?.Message);
                return shipment;
            }

            return shipment;
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException)
        {
            logger.LogError(
                exception,
                "Payment succeeded but shipment ordering failed for order {OrderId}.",
                orderId);
            return null;
        }
    }

    internal async Task<CancelShipmentResponse?> CancelShipmentAsync(
        int orderId,
        string shipmentCode,
        CancellationToken cancellationToken)
    {
        var shippingBaseUrl =
            configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5001";
        try
        {
            // Siuntų valdyklis -> Siuntų tarnybos sąsaja (POST /api/shipments/cancel)
            using var shippingResponse = await httpClientFactory.CreateClient().PostAsJsonAsync(
                $"{shippingBaseUrl}/api/shipments/cancel",
                new CancelShipmentRequest(shipmentCode),
                cancellationToken);
            var shipmentCancellation = await shippingResponse.Content
                .ReadFromJsonAsync<CancelShipmentResponse>(cancellationToken);
            if (!shippingResponse.IsSuccessStatusCode || shipmentCancellation?.Success != true)
            {
                return shipmentCancellation;
            }

            return shipmentCancellation;
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException)
        {
            logger.LogError(
                exception,
                "Could not cancel shipment {ShipmentCode} for order {OrderId}.",
                shipmentCode,
                orderId);
            return null;
        }
    }

    // Siuntų tarnybos sąsaja -> Siuntų valdyklis (POST /api/orders/shipping/status)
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

        // Siuntų valdyklis -> Užsakymų valdyklis (atnaujinti užsakymo būseną)
        var result = await serviceProvider
            .GetRequiredService<OrdersController>()
            .UpdateOrderStatusAsync(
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
}
