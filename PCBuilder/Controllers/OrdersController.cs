
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;

namespace PCBuilder.Controllers;

[ApiController]
[Route("/api/orders")]
public class OrdersController : ControllerBase
{
    private const string ApiKey = "mock-shipping-secret";

    private static readonly ConcurrentDictionary<string, JsonElement> Orders = new();
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<OrdersController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("sync")]
    public IActionResult SyncOrders([FromBody] List<JsonElement> orders)
    {
        foreach (var order in orders)
        {
            if (!order.TryGetProperty("id", out var id))
            {
                continue;
            }

            string orderId = id.ToString();

            if (!string.IsNullOrWhiteSpace(orderId))
            {
                Orders[orderId] = order.Clone();
            }
        }

        return Ok(new
        {
            success = true,
            count = Orders.Count
        });
    }

    [HttpGet]
    public IActionResult GetOrders()
    {
        return Ok(Orders.Values);
    }

    [HttpPost("{orderId}/payment")]
    public async Task<IActionResult> ProcessPayment(
        string orderId,
        [FromBody] ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!Orders.TryGetValue(orderId, out var orderElement))
        {
            return NotFound(new ProcessPaymentResponse(
                false,
                "Order was not found.",
                null,
                false,
                false));
        }

        if (!orderElement.TryGetProperty("buyerAccountId", out var buyerAccountId) ||
            !buyerAccountId.TryGetInt32(out var buyerId) ||
            buyerId <= 0)
        {
            return Conflict(new ProcessPaymentResponse(
                false,
                "Order has no valid buyer account reference.",
                null,
                false,
                false));
        }

        if (!orderElement.TryGetProperty("status", out var orderStatus) ||
            orderStatus.GetString() != "Nesumokėtas")
        {
            return Conflict(new ProcessPaymentResponse(
                false,
                "Only unpaid orders can be paid.",
                null,
                false,
                false));
        }

        if (!orderElement.TryGetProperty("productSum", out var productSumElement) ||
            !productSumElement.TryGetDecimal(out var productSum) ||
            !orderElement.TryGetProperty("discount", out var discountElement) ||
            !discountElement.TryGetDecimal(out var discount) ||
            productSum <= discount)
        {
            return Conflict(new ProcessPaymentResponse(
                false,
                "Order total is invalid.",
                null,
                false,
                false));
        }

        var client = _httpClientFactory.CreateClient();
        string paymentBaseUrl =
            _configuration["MockServices:PaymentBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5220";
        string shippingBaseUrl =
            _configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5210";
        decimal amount = productSum - discount;
        var deliveryAddress = new DeliveryAddress(
            request.Country,
            request.City,
            request.Street,
            request.HouseNumber,
            request.ApartmentNumber,
            request.PostalCode);

        MockPaymentResponse? payment;
        try
        {
            using var paymentResponse = await client.PostAsJsonAsync(
                $"{paymentBaseUrl}/api/payments",
                new MockPaymentRequest(
                    orderId,
                    amount,
                    request.Bank,
                    request.FirstName,
                    request.LastName,
                    request.Email),
                cancellationToken);
            payment = await paymentResponse.Content
                .ReadFromJsonAsync<MockPaymentResponse>(cancellationToken);

            if (!paymentResponse.IsSuccessStatusCode || payment?.Success != true)
            {
                string message = payment?.Message ?? "Payment was declined.";
                int statusCode = paymentResponse.IsSuccessStatusCode
                    ? StatusCodes.Status402PaymentRequired
                    : StatusCodes.Status502BadGateway;
                return StatusCode(statusCode,
                    new ProcessPaymentResponse(false, message, null, false, false));
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException)
        {
            _logger.LogError(
                exception,
                "Could not process payment for order {OrderId}.",
                orderId);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ProcessPaymentResponse(
                    false,
                    "Could not contact the payment service.",
                    null,
                    false,
                    false));
        }

        if (!UpdateOrderAfterPayment(orderId, orderElement, request))
        {
            _logger.LogError(
                "Payment succeeded but order {OrderId} could not be updated.",
                orderId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ProcessPaymentResponse(
                    false,
                    "Payment was approved, but the order could not be updated.",
                    null,
                    true,
                    false));
        }

        CreateShipmentResponse? shipment;
        try
        {
            using var shipmentResponse = await client.PostAsJsonAsync(
                $"{shippingBaseUrl}/api/shipments",
                new CreateShipmentRequest(orderId, deliveryAddress),
                cancellationToken);
            shipment = await shipmentResponse.Content
                .ReadFromJsonAsync<CreateShipmentResponse>(cancellationToken);

            if (!shipmentResponse.IsSuccessStatusCode ||
                shipment is not { Success: true, ShipmentCode: not null })
            {
                string message = shipment?.Message ??
                    "Payment succeeded, but the shipment could not be ordered.";
                _logger.LogWarning(
                    "Payment succeeded but shipment ordering failed for order {OrderId}: {Message}",
                    orderId,
                    message);
                return Ok(new ProcessPaymentResponse(
                    true,
                    message,
                    null,
                    true,
                    false));
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException)
        {
            _logger.LogError(
                exception,
                "Payment succeeded but shipment ordering failed for order {OrderId}.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true,
                "Payment succeeded, but the shipment could not be ordered.",
                null,
                true,
                false));
        }

        if (!UpdateShipmentCode(orderId, shipment.ShipmentCode))
        {
            _logger.LogError(
                "Payment and shipment succeeded, but shipment code for order {OrderId} could not be saved.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true,
                "Payment succeeded, but the shipment code could not be saved.",
                null,
                true,
                false));
        }

        return Ok(new ProcessPaymentResponse(
            true,
            "Payment and shipment were successful.",
            shipment.ShipmentCode,
            true,
            true));
    }

    [HttpPost("shipping/status")]
    public IActionResult UpdateShippingStatus(
        [FromHeader(Name = "X-Api-Key")] string? apiKey,
        [FromBody] ShippingStatusNotification notification)
    {
        if (apiKey != ApiKey)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Invalid API key."
            });
        }

        if (string.IsNullOrWhiteSpace(notification.EventId) ||
            string.IsNullOrWhiteSpace(notification.ShipmentCode))
        {
            return BadRequest(new
            {
                success = false,
                message = "Invalid notification data."
            });
        }

        if (notification.Status != "Delivered" &&
            notification.Status != "Cancelled")
        {
            return BadRequest(new
            {
                success = false,
                message = "Unsupported shipping status."
            });
        }

        string? orderId = null;
        JsonElement orderElement = default;

        foreach (var entry in Orders)
        {
            if (entry.Value.TryGetProperty("shipmentCode", out var code) &&
                code.ValueKind == JsonValueKind.String &&
                code.GetString() == notification.ShipmentCode)
            {
                orderId = entry.Key;
                orderElement = entry.Value;
                break;
            }
        }

        if (orderId == null)
        {
            return NotFound(new
            {
                success = false,
                message = $"Shipment code '{notification.ShipmentCode}' was not found."
            });
        }

        var order = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            orderElement.GetRawText()
        );

        if (order == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Order data is invalid."
            });
        }

        string newStatus = notification.Status == "Delivered"
            ? "Pristatytas"
            : "Atšauktas";

        order["status"] = JsonSerializer.SerializeToElement(newStatus);

        if (notification.Status == "Delivered")
        {
            order["deliveryDate"] = JsonSerializer.SerializeToElement(
                DateTime.Now.ToString("yyyy-MM-dd")
            );
        }

        Orders[orderId] = JsonSerializer.SerializeToElement(order);

        return Ok(new
        {
            success = true,
            message = "Order status updated.",
            shipmentCode = notification.ShipmentCode,
            status = newStatus
        });
    }

    private bool UpdateOrderAfterPayment(
        string orderId,
        JsonElement orderElement,
        ProcessPaymentRequest request)
    {
        var updatedOrder = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            orderElement.GetRawText());
        if (updatedOrder == null)
        {
            return false;
        }

        updatedOrder["bank"] = JsonSerializer.SerializeToElement(request.Bank);
        updatedOrder["addressId"] = JsonSerializer.SerializeToElement(request.AddressId);
        updatedOrder["paymentDate"] = JsonSerializer.SerializeToElement(
            DateTimeOffset.UtcNow.ToString("yyyy-MM-dd"));
        updatedOrder["shipmentCode"] = JsonSerializer.SerializeToElement<string?>(null);
        updatedOrder["status"] = JsonSerializer.SerializeToElement("Sumokėtas");
        updatedOrder.Remove("address");
        Orders[orderId] = JsonSerializer.SerializeToElement(updatedOrder);
        return true;
    }

    private bool UpdateShipmentCode(string orderId, string shipmentCode)
    {
        if (!Orders.TryGetValue(orderId, out var orderElement))
        {
            return false;
        }

        var updatedOrder = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            orderElement.GetRawText());
        if (updatedOrder == null)
        {
            return false;
        }

        updatedOrder["shipmentCode"] = JsonSerializer.SerializeToElement(shipmentCode);
        Orders[orderId] = JsonSerializer.SerializeToElement(updatedOrder);
        return true;
    }
}
