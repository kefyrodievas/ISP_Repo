using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Pirkėjas")]
public sealed class OrdersController : ControllerBase
{
    private const string ApiKey = "mock-shipping-secret";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IOrdersService _ordersService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IOrdersService ordersService,
        ILogger<OrdersController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _ordersService = ordersService;
        _logger = logger;
    }

    [HttpGet]
    [EndpointSummary("List orders belonging to the signed-in buyer")]
    [ProducesResponseType<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await _ordersService.GetOrdersAsync(
            BuyerAccountId,
            cancellationToken);
        return Ok(orders);
    }

    [HttpGet("{orderId:int}")]
    [EndpointSummary("Get an order and its stored details")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOrder(
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await _ordersService.GetOrderAsync(
            BuyerAccountId,
            orderId,
            cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet("parts/{partId:int}")]
    [AllowAnonymous]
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
                Title = "Invalid quantity",
                Detail = "Quantity must be between 1 and 100."
            });
        }

        var part = await _ordersService.GetCartPartAsync(
            partId,
            quantity,
            cancellationToken);
        return part is null
            ? NotFound(new ProblemDetails
            {
                Title = "Part or current price not found",
                Detail = "The selected part must exist and have a price recorded in the database."
            })
            : Ok(part);
    }

    [HttpGet("configurations/{configurationId:int}")]
    [AllowAnonymous]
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
                Title = "Invalid quantity",
                Detail = "Quantity must be between 1 and 100."
            });
        }

        var configuration = await _ordersService.GetCartConfigurationAsync(
            configurationId,
            quantity,
            cancellationToken);
        return configuration is null ? NotFound() : Ok(configuration);
    }

    [HttpPost]
    [EndpointSummary("Create an unpaid order from the cart items")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _ordersService.CreateOrderAsync(
            BuyerAccountId,
            request,
            cancellationToken);

        if (result.Order is not null)
        {
            return CreatedAtAction(
                nameof(GetOrder),
                new { orderId = result.Order.Id },
                result.Order);
        }

        return result.Failure switch
        {
            CreateOrderFailure.PartNotFound => NotFound(new ProblemDetails
            {
                Title = "Computer part not found",
                Detail = "The selected part does not exist in the database."
            }),
            CreateOrderFailure.PartHasNoPrice => Conflict(new ProblemDetails
            {
                Title = "Computer part has no price",
                Detail = "A current price must be recorded before this part can be ordered."
            }),
            CreateOrderFailure.InsufficientStock => Conflict(new ProblemDetails
            {
                Title = "Insufficient stock",
                Detail = "The requested quantity is not available."
            }),
            CreateOrderFailure.ConfigurationNotFound => NotFound(new ProblemDetails
            {
                Title = "Computer configuration not found",
                Detail = "The selected configuration does not exist in the database."
            }),
            _ => throw new InvalidOperationException("Order creation failed without a reason.")
        };
    }

    [HttpPost("{orderId:int}/cancel")]
    [EndpointSummary("Cancel an unpaid or not-yet-delivered order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelOrder(
        int orderId,
        CancellationToken cancellationToken)
    {
        var cancellationContext = await _ordersService.GetOrderCancellationContextAsync(
            BuyerAccountId,
            orderId,
            cancellationToken);
        if (cancellationContext is null)
        {
            return NotFound();
        }

        if ((cancellationContext.Status != "Nesumokėtas" &&
             cancellationContext.Status != "Sumokėtas") ||
            cancellationContext.DeliveryDate is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Order cannot be cancelled",
                Detail = "The order has already been delivered, cancelled, or is not in a cancellable state."
            });
        }

        if (!string.IsNullOrWhiteSpace(cancellationContext.ShipmentCode))
        {
            var shippingBaseUrl =
                _configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
                "http://localhost:5210";
            try
            {
                using var shippingResponse = await _httpClientFactory.CreateClient().PostAsJsonAsync(
                    $"{shippingBaseUrl}/api/shipments/cancel",
                    new CancelShipmentRequest(cancellationContext.ShipmentCode),
                    cancellationToken);
                var shipmentCancellation = await shippingResponse.Content
                    .ReadFromJsonAsync<CancelShipmentResponse>(cancellationToken);

                if (!shippingResponse.IsSuccessStatusCode || shipmentCancellation?.Success != true)
                {
                    return Conflict(new ProblemDetails
                    {
                        Title = "Shipment cancellation failed",
                        Detail = shipmentCancellation?.Message ?? "The shipping service could not cancel the shipment."
                    });
                }
            }
            catch (Exception exception) when (
                exception is HttpRequestException or JsonException)
            {
                _logger.LogError(
                    exception,
                    "Could not cancel shipment {ShipmentCode} for order {OrderId}.",
                    cancellationContext.ShipmentCode,
                    orderId);
                return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
                {
                    Title = "Shipping service unavailable",
                    Detail = "The order was not cancelled because the shipment could not be cancelled."
                });
            }
        }

        var result = await _ordersService.CancelOrderAsync(
            BuyerAccountId,
            orderId,
            cancellationToken);
        return result switch
        {
            OrderMutationResult.Success => NoContent(),
            OrderMutationResult.NotFound => NotFound(),
            _ => Conflict(new ProblemDetails
            {
                Title = "Order cannot be cancelled",
                Detail = "The order has already been delivered, cancelled, or is not in a cancellable state."
            })
        };
    }

    [HttpPost("{orderId:int}/payment")]
    [EndpointSummary("Pay an order and request its shipment")]
    [ProducesResponseType<ProcessPaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProcessPaymentResponse>(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType<ProcessPaymentResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProcessPaymentResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProcessPaymentResponse>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> ProcessPayment(
        int orderId,
        [FromBody] ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var buyerId = BuyerAccountId;
        var order = await _ordersService.GetPaymentContextAsync(
            buyerId,
            orderId,
            cancellationToken);
        if (order is null)
        {
            return NotFound(new ProcessPaymentResponse(
                false,
                "Užsakymas nerastas.",
                null,
                false,
                false));
        }

        if (order.Status != "Nesumokėtas" ||
            order.ProductSum <= order.Discount ||
            order.Discount < 0)
        {
            return Conflict(new ProcessPaymentResponse(
                false,
                "Šio užsakymo apmokėti negalima.",
                null,
                false,
                false));
        }

        var addressId = await _ordersService.SaveDeliveryAddressAsync(
            buyerId,
            orderId,
            request,
            cancellationToken);
        if (addressId is null)
        {
            return Conflict(new ProcessPaymentResponse(
                false,
                "Užsakymo būsena pasikeitė. Atnaujinkite užsakymą ir bandykite dar kartą.",
                null,
                false,
                false));
        }

        var client = _httpClientFactory.CreateClient();
        var paymentBaseUrl =
            _configuration["MockServices:PaymentBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5220";
        var shippingBaseUrl =
            _configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5210";
        var amount = order.ProductSum - order.Discount;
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
                    orderId.ToString(CultureInfo.InvariantCulture),
                    amount,
                    request.Bank,
                    order.FirstName,
                    order.LastName,
                    order.Email),
                cancellationToken);
            payment = await paymentResponse.Content
                .ReadFromJsonAsync<MockPaymentResponse>(cancellationToken);

            if (!paymentResponse.IsSuccessStatusCode || payment?.Success != true)
            {
                var message = payment?.Message ?? "Apmokėjimas atmestas.";
                var statusCode = paymentResponse.IsSuccessStatusCode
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
                    "Nepavyko susisiekti su apmokėjimo sistema.",
                    null,
                    false,
                    false));
        }

        if (!await _ordersService.MarkPaymentApprovedAsync(
                buyerId,
                orderId,
                request.Bank,
                cancellationToken))
        {
            _logger.LogError(
                "Payment succeeded but order {OrderId} could not be updated.",
                orderId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ProcessPaymentResponse(
                    false,
                    "Apmokėjimas patvirtintas, tačiau nepavyko atnaujinti užsakymo.",
                    null,
                    true,
                    false));
        }

        CreateShipmentResponse? shipment;
        try
        {
            using var shipmentResponse = await client.PostAsJsonAsync(
                $"{shippingBaseUrl}/api/shipments",
                new CreateShipmentRequest(
                    orderId.ToString(CultureInfo.InvariantCulture),
                    deliveryAddress),
                cancellationToken);
            shipment = await shipmentResponse.Content
                .ReadFromJsonAsync<CreateShipmentResponse>(cancellationToken);

            if (!shipmentResponse.IsSuccessStatusCode ||
                shipment is not { Success: true, ShipmentCode: not null })
            {
                var message = shipment?.Message ??
                    "Apmokėjimas pavyko, tačiau siuntos užsakyti nepavyko.";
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
                "Apmokėjimas pavyko, tačiau siuntos užsakyti nepavyko.",
                null,
                true,
                false));
        }

        if (!await _ordersService.SaveShipmentCodeAsync(
                orderId,
                shipment.ShipmentCode,
                cancellationToken))
        {
            _logger.LogError(
                "Payment and shipment succeeded, but shipment code for order {OrderId} could not be saved.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true,
                "Apmokėjimas pavyko, tačiau nepavyko išsaugoti siuntos kodo.",
                null,
                true,
                false));
        }

        return Ok(new ProcessPaymentResponse(
            true,
            "Apmokėjimas ir siuntos užsakymas sėkmingi.",
            shipment.ShipmentCode,
            true,
            true));
    }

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
                Title = "Invalid API key",
                Detail = "The shipment notification could not be authenticated."
            });
        }

        if (string.IsNullOrWhiteSpace(notification.EventId) ||
            string.IsNullOrWhiteSpace(notification.ShipmentCode))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid notification",
                Detail = "Event ID and shipment code are required."
            });
        }

        if (notification.Status != "Delivered" &&
            notification.Status != "Cancelled")
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Unsupported shipment status",
                Detail = "Only Delivered and Cancelled are supported."
            });
        }

        var result = await _ordersService.UpdateShippingStatusAsync(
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
                Title = "Shipment not found",
                Detail = "No order has the supplied shipment code."
            }),
            _ => Conflict(new ProblemDetails
            {
                Title = "Shipment status cannot be changed",
                Detail = "The order is no longer in a state that accepts shipment updates."
            })
        };
    }

    private int BuyerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
}
