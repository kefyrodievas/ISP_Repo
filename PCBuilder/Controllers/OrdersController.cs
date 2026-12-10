using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Database;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Pirkėjas")]
public sealed class OrdersController : ControllerBase
{
    private const string ApiKey = "mock-shipping-secret";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly OrdersDbContext _dbContext;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        OrdersDbContext dbContext,
        ILogger<OrdersController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    [EndpointSummary("List orders belonging to the signed-in buyer")]
    [ProducesResponseType<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await _dbContext.Orders
            .AsNoTracking()
            .Where(order => order.BuyerId == BuyerAccountId && order.Status != "Krepšelis")
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Select(order => new
            {
                order.Id,
                order.CreatedAt,
                order.PaidAt,
                order.DeliveredAt,
                order.Status,
                order.ProductSum,
                order.Discount,
                order.Bank,
                order.ShipmentCode
            })
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(order => new OrderSummaryResponse(
            order.Id,
            ToDateTimeOffset(order.CreatedAt),
            ToDateTimeOffset(order.PaidAt),
            ToDateTimeOffset(order.DeliveredAt),
            order.Status,
            ToDecimal(order.ProductSum),
            ToDecimal(order.Discount),
            order.Bank,
            order.ShipmentCode)).ToList());
    }

    [HttpGet("{orderId:int}")]
    [EndpointSummary("Get an order and its stored details")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOrder(
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderAsync(BuyerAccountId, orderId, cancellationToken);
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

        var part = await GetCartPartAsync(partId, quantity, cancellationToken);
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

        var configuration = await GetCartConfigurationAsync(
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
        var result = await CreateOrderAsync(BuyerAccountId, request, cancellationToken);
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
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Where(x => x.Id == orderId && x.BuyerId == BuyerAccountId)
            .Select(x => new { x.Status, x.ShipmentCode, x.DeliveredAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        if ((order.Status != "Nesumokėtas" && order.Status != "Sumokėtas") ||
            order.DeliveredAt is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Order cannot be cancelled",
                Detail = "The order has already been delivered, cancelled, or is not in a cancellable state."
            });
        }

        if (!string.IsNullOrWhiteSpace(order.ShipmentCode))
        {
            var shippingBaseUrl =
                _configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
                "http://localhost:5210";
            try
            {
                using var shippingResponse = await _httpClientFactory.CreateClient().PostAsJsonAsync(
                    $"{shippingBaseUrl}/api/shipments/cancel",
                    new CancelShipmentRequest(order.ShipmentCode),
                    cancellationToken);
                var shipmentCancellation = await shippingResponse.Content
                    .ReadFromJsonAsync<CancelShipmentResponse>(cancellationToken);
                if (!shippingResponse.IsSuccessStatusCode || shipmentCancellation?.Success != true)
                {
                    return Conflict(new ProblemDetails
                    {
                        Title = "Shipment cancellation failed",
                        Detail = shipmentCancellation?.Message ??
                            "The shipping service could not cancel the shipment."
                    });
                }
            }
            catch (Exception exception) when (
                exception is HttpRequestException or JsonException)
            {
                _logger.LogError(
                    exception,
                    "Could not cancel shipment {ShipmentCode} for order {OrderId}.",
                    order.ShipmentCode,
                    orderId);
                return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
                {
                    Title = "Shipping service unavailable",
                    Detail = "The order was not cancelled because the shipment could not be cancelled."
                });
            }
        }

        var result = await CancelOrderAsync(BuyerAccountId, orderId, cancellationToken);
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
        var order = await GetPaymentContextAsync(buyerId, orderId, cancellationToken);
        if (order is null)
        {
            return NotFound(new ProcessPaymentResponse(false, "Užsakymas nerastas.", null, false, false));
        }

        if (order.Status != "Nesumokėtas" ||
            order.ProductSum <= order.Discount ||
            order.Discount < 0)
        {
            return Conflict(new ProcessPaymentResponse(
                false, "Šio užsakymo apmokėti negalima.", null, false, false));
        }

        var addressId = await SaveDeliveryAddressAsync(
            buyerId, orderId, request, cancellationToken);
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
            payment = await paymentResponse.Content.ReadFromJsonAsync<MockPaymentResponse>(
                cancellationToken);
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
            _logger.LogError(exception, "Could not process payment for order {OrderId}.", orderId);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ProcessPaymentResponse(
                    false, "Nepavyko susisiekti su apmokėjimo sistema.", null, false, false));
        }

        if (!await MarkPaymentApprovedAsync(buyerId, orderId, request.Bank, cancellationToken))
        {
            _logger.LogError("Payment succeeded but order {OrderId} could not be updated.", orderId);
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
            shipment = await shipmentResponse.Content.ReadFromJsonAsync<CreateShipmentResponse>(
                cancellationToken);
            if (!shipmentResponse.IsSuccessStatusCode ||
                shipment is not { Success: true, ShipmentCode: not null })
            {
                var message = shipment?.Message ??
                    "Apmokėjimas pavyko, tačiau siuntos užsakyti nepavyko.";
                _logger.LogWarning(
                    "Payment succeeded but shipment ordering failed for order {OrderId}: {Message}",
                    orderId,
                    message);
                return Ok(new ProcessPaymentResponse(true, message, null, true, false));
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
                true, "Apmokėjimas pavyko, tačiau siuntos užsakyti nepavyko.", null, true, false));
        }

        if (!await SaveShipmentCodeAsync(orderId, shipment.ShipmentCode, cancellationToken))
        {
            _logger.LogError(
                "Payment and shipment succeeded, but shipment code for order {OrderId} could not be saved.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true, "Apmokėjimas pavyko, tačiau nepavyko išsaugoti siuntos kodo.", null, true, false));
        }

        return Ok(new ProcessPaymentResponse(
            true, "Apmokėjimas ir siuntos užsakymas sėkmingi.", shipment.ShipmentCode, true, true));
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

        if (notification.Status != "Delivered" && notification.Status != "Cancelled")
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Unsupported shipment status",
                Detail = "Only Delivered and Cancelled are supported."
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

    private async Task<OrderResponse?> GetOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(x => x.Address)
            .SingleOrDefaultAsync(
                x => x.Id == orderId && x.BuyerId == buyerId,
                cancellationToken);
        if (order is null)
        {
            return null;
        }

        var parts = await ReadOrderPartLinesAsync(order.Id, order.CreatedAt, cancellationToken);
        var configurations = await ReadOrderConfigurationLinesAsync(
            order.Id, order.CreatedAt, cancellationToken);
        var address = order.Address is null
            ? null
            : new OrderAddressResponse(
                order.Address.Country,
                order.Address.City,
                order.Address.Street,
                order.Address.HouseNumber,
                order.Address.ApartmentNumber,
                order.Address.PostalCode);
        return new OrderResponse(
            order.Id,
            ToDateTimeOffset(order.CreatedAt),
            ToDateTimeOffset(order.PaidAt),
            ToDateTimeOffset(order.DeliveredAt),
            order.Status,
            ToDecimal(order.ProductSum),
            ToDecimal(order.Discount),
            order.Bank,
            order.ShipmentCode,
            address,
            parts,
            configurations);
    }

    private async Task<CartItemResponse?> GetCartPartAsync(
        int partId,
        int quantity,
        CancellationToken cancellationToken)
    {
        var part = await _dbContext.Parts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == partId, cancellationToken);
        if (part is null)
        {
            return null;
        }

        var price = await GetLatestPriceAsync(partId, cancellationToken);
        if (price is null)
        {
            return null;
        }

        var discountPercent = await GetActivePromotionPercentAsync(
            partId, DateTime.UtcNow, cancellationToken);
        var unitPrice = price.Value;
        var productSum = unitPrice * quantity;
        return new CartItemResponse(
            partId,
            "part",
            part.Name,
            quantity,
            unitPrice,
            discountPercent,
            productSum,
            CalculateDiscount(productSum, discountPercent),
            part.StockQuantity);
    }

    private async Task<CartItemResponse?> GetCartConfigurationAsync(
        int configurationId,
        int quantity,
        CancellationToken cancellationToken)
    {
        var pricing = await ReadConfigurationPricingAsync(
            configurationId, DateTime.UtcNow, cancellationToken);
        if (pricing is null)
        {
            return null;
        }

        var productSum = pricing.UnitPrice * quantity;
        return new CartItemResponse(
            configurationId,
            "configuration",
            pricing.Name,
            quantity,
            pricing.UnitPrice,
            pricing.DiscountPercent,
            productSum,
            CalculateDiscount(productSum, pricing.DiscountPercent),
            null);
    }

    private async Task<CreateOrderResult> CreateOrderAsync(
        int buyerId,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var buyerExists = await _dbContext.Accounts.AnyAsync(
            x => x.Id == buyerId && x.Role == "Pirkėjas" && !x.IsBlocked,
            cancellationToken);
        if (!buyerExists)
        {
            throw new InvalidOperationException(
                $"Authenticated buyer account {buyerId} is missing, blocked, or not a buyer.");
        }

        var creationDate = DateTime.UtcNow;
        var preparedItems = new List<PreparedOrderItem>(request.Items.Count);
        decimal productSum = 0;
        decimal discount = 0;
        foreach (var item in request.Items)
        {
            decimal unitPrice;
            decimal discountPercent;
            if (item.Type == "part")
            {
                var part = await _dbContext.Parts
                    .SingleOrDefaultAsync(x => x.Id == item.Id, cancellationToken);
                if (part is null)
                {
                    return new CreateOrderResult(null, CreateOrderFailure.PartNotFound);
                }

                var pricing = await ReadCurrentPartPricingAsync(
                    part, creationDate, cancellationToken);
                if (pricing is null)
                {
                    return new CreateOrderResult(null, CreateOrderFailure.PartHasNoPrice);
                }

                if (pricing.StockQuantity < item.Quantity)
                {
                    return new CreateOrderResult(null, CreateOrderFailure.InsufficientStock);
                }

                unitPrice = pricing.UnitPrice;
                discountPercent = pricing.DiscountPercent;
            }
            else if (item.Type == "configuration")
            {
                var pricing = await ReadConfigurationPricingAsync(
                    item.Id, creationDate, cancellationToken);
                if (pricing is null)
                {
                    return new CreateOrderResult(null, CreateOrderFailure.ConfigurationNotFound);
                }

                unitPrice = pricing.UnitPrice;
                discountPercent = pricing.DiscountPercent;
            }
            else
            {
                return new CreateOrderResult(null, CreateOrderFailure.PartNotFound);
            }

            var itemSum = unitPrice * item.Quantity;
            productSum += itemSum;
            discount += CalculateDiscount(itemSum, discountPercent);
            preparedItems.Add(new PreparedOrderItem(item, unitPrice, discountPercent));
        }

        var order = new OrderEntity
        {
            CreatedAt = creationDate,
            Status = "Nesumokėtas",
            ProductSum = (double)productSum,
            Discount = (double)discount,
            BuyerId = buyerId
        };
        _dbContext.Orders.Add(order);
        foreach (var preparedItem in preparedItems)
        {
            if (preparedItem.Request.Type == "part")
            {
                _dbContext.OrderParts.Add(new OrderPartEntity
                {
                    Quantity = preparedItem.Request.Quantity,
                    Order = order,
                    PartId = preparedItem.Request.Id
                });
            }
            else
            {
                _dbContext.OrderConfigurations.Add(new OrderConfigurationEntity
                {
                    Quantity = preparedItem.Request.Quantity,
                    Order = order,
                    ConfigurationId = preparedItem.Request.Id
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var response = await GetOrderAsync(buyerId, order.Id, cancellationToken);
        return new CreateOrderResult(response, null);
    }

    private async Task<PaymentOrderContext?> GetPaymentContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var context = await (
            from order in _dbContext.Orders.AsNoTracking()
            join buyer in _dbContext.Accounts.AsNoTracking()
                on order.BuyerId equals buyer.Id
            where order.Id == orderId && order.BuyerId == buyerId
            select new
            {
                order.Status,
                order.ProductSum,
                order.Discount,
                buyer.FirstName,
                buyer.LastName,
                buyer.Email
            })
            .SingleOrDefaultAsync(cancellationToken);
        return context is null
            ? null
            : new PaymentOrderContext(
                context.Status,
                ToDecimal(context.ProductSum),
                ToDecimal(context.Discount),
                context.FirstName,
                context.LastName,
                context.Email);
    }

    private async Task<int?> SaveDeliveryAddressAsync(
        int buyerId,
        int orderId,
        ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var order = await _dbContext.Orders
            .Include(x => x.Address)
            .SingleOrDefaultAsync(
                x => x.Id == orderId &&
                     x.BuyerId == buyerId &&
                     x.Status == "Nesumokėtas",
                cancellationToken);
        if (order is null)
        {
            return null;
        }

        if (order.Address is null)
        {
            order.Address = new AddressEntity();
        }

        order.Address.Country = request.Country;
        order.Address.City = request.City;
        order.Address.Street = request.Street;
        order.Address.HouseNumber = request.HouseNumber;
        order.Address.ApartmentNumber = request.ApartmentNumber;
        order.Address.PostalCode = request.PostalCode;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return order.Address.Id;
    }

    private async Task<bool> MarkPaymentApprovedAsync(
        int buyerId,
        int orderId,
        string bank,
        CancellationToken cancellationToken)
    {
        var paymentDate = DateTime.UtcNow;
        return await _dbContext.Orders
            .Where(x => x.Id == orderId &&
                        x.BuyerId == buyerId &&
                        x.Status == "Nesumokėtas" &&
                        x.AddressId != null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, "Sumokėtas")
                    .SetProperty(x => x.PaidAt, paymentDate)
                    .SetProperty(x => x.Bank, bank)
                    .SetProperty(x => x.ShipmentCode, (string?)null),
                cancellationToken) == 1;
    }

    private async Task<bool> SaveShipmentCodeAsync(
        int orderId,
        string shipmentCode,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Orders
            .Where(x => x.Id == orderId && x.Status == "Sumokėtas")
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.ShipmentCode, shipmentCode),
                cancellationToken) == 1;
    }

    private async Task<OrderMutationResult> CancelOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var updated = await _dbContext.Orders
            .Where(x => x.Id == orderId &&
                        x.BuyerId == buyerId &&
                        (x.Status == "Nesumokėtas" || x.Status == "Sumokėtas") &&
                        x.DeliveredAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.Status, "Atšauktas"),
                cancellationToken);
        if (updated == 1)
        {
            return OrderMutationResult.Success;
        }

        return await _dbContext.Orders.AnyAsync(
            x => x.Id == orderId && x.BuyerId == buyerId,
            cancellationToken)
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }

    private async Task<OrderMutationResult> UpdateShippingStatusAsync(
        string shipmentCode,
        string status,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var delivered = status == "Delivered";
        var deliveryDate = timestamp.ToUniversalTime();
        var updated = await _dbContext.Orders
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

        return await _dbContext.Orders.AnyAsync(
            x => x.ShipmentCode == shipmentCode,
            cancellationToken)
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }

    private async Task<IReadOnlyList<OrderLineResponse>> ReadOrderPartLinesAsync(
        int orderId,
        DateTime creationDate,
        CancellationToken cancellationToken)
    {
        var lines = await _dbContext.OrderParts
            .AsNoTracking()
            .Where(x => x.OrderId == orderId)
            .Include(x => x.Part)
            .ToListAsync(cancellationToken);
        var responses = new List<OrderLineResponse>(lines.Count);
        foreach (var line in lines)
        {
            var unitPrice = await GetPriceAtAsync(
                line.PartId, creationDate, cancellationToken) ?? 0m;
            var discountPercent = await GetPromotionAtAsync(
                line.PartId, creationDate, cancellationToken);
            var productSum = unitPrice * line.Quantity;
            responses.Add(new OrderLineResponse(
                line.Part.Id,
                line.Part.Name,
                line.Quantity,
                unitPrice,
                discountPercent,
                productSum,
                CalculateDiscount(productSum, discountPercent)));
        }

        return responses;
    }

    private async Task<IReadOnlyList<OrderLineResponse>> ReadOrderConfigurationLinesAsync(
        int orderId,
        DateTime creationDate,
        CancellationToken cancellationToken)
    {
        var lines = await _dbContext.OrderConfigurations
            .AsNoTracking()
            .Where(x => x.OrderId == orderId)
            .Include(x => x.Configuration)
            .ToListAsync(cancellationToken);
        var responses = new List<OrderLineResponse>(lines.Count);
        foreach (var line in lines)
        {
            var pricing = await ReadConfigurationPricingAsync(
                line.ConfigurationId, creationDate, cancellationToken);
            var unitPrice = pricing?.UnitPrice ?? 0m;
            var discountPercent = pricing?.DiscountPercent ?? 0m;
            var productSum = unitPrice * line.Quantity;
            responses.Add(new OrderLineResponse(
                line.Configuration.Id,
                pricing?.Name ?? $"Komplektacija #{line.Configuration.Id}",
                line.Quantity,
                unitPrice,
                discountPercent,
                productSum,
                CalculateDiscount(productSum, discountPercent)));
        }

        return responses;
    }

    private async Task<ConfigurationPricing?> ReadConfigurationPricingAsync(
        int configurationId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var configuration = await _dbContext.Configurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);
        if (configuration is null)
        {
            return null;
        }

        var components = await _dbContext.ConfigurationParts
            .AsNoTracking()
            .Where(x => x.ConfigurationId == configurationId)
            .ToListAsync(cancellationToken);
        decimal componentGross = 0;
        decimal componentDiscount = 0;
        foreach (var component in components)
        {
            var componentPrice = await GetPriceAtAsync(
                component.PartId, effectiveDate, cancellationToken) ?? 0m;
            var componentDiscountPercent = await GetPromotionAtAsync(
                component.PartId, effectiveDate, cancellationToken);
            var lineGross = componentPrice * component.Quantity;
            componentGross += lineGross;
            componentDiscount += CalculateDiscount(lineGross, componentDiscountPercent);
        }

        var unitPrice = ToDecimal(configuration.Price);
        var discountPercent = unitPrice > 0 && componentGross > 0
            ? Math.Min(componentDiscount / unitPrice * 100m, 100m)
            : 0m;
        return new ConfigurationPricing(configuration.Name, unitPrice, discountPercent);
    }

    private async Task<PartPricing?> ReadCurrentPartPricingAsync(
        PartEntity part,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var price = await GetPriceAtAsync(part.Id, effectiveDate, cancellationToken);
        if (price is null || price <= 0m)
        {
            return null;
        }

        return new PartPricing(
            part.StockQuantity,
            price.Value,
            await GetPromotionAtAsync(part.Id, effectiveDate, cancellationToken));
    }

    private async Task<decimal?> GetPriceAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var historicalPrice = await _dbContext.PartPrices
            .AsNoTracking()
            .Where(x => x.PartId == partId && x.SetAt <= effectiveDate)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Price)
            .FirstOrDefaultAsync(cancellationToken);
        if (historicalPrice is not null)
        {
            return ToDecimal(historicalPrice.Value);
        }

        return await GetLatestPriceAsync(partId, cancellationToken);
    }

    private async Task<decimal?> GetLatestPriceAsync(
        int partId,
        CancellationToken cancellationToken)
    {
        var price = await _dbContext.PartPrices
            .AsNoTracking()
            .Where(x => x.PartId == partId)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Price)
            .FirstOrDefaultAsync(cancellationToken);
        return price is null ? null : ToDecimal(price.Value);
    }

    private async Task<decimal> GetPromotionAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var promotion = await _dbContext.Promotions
            .AsNoTracking()
            .Where(x => x.PartId == partId &&
                        x.StartsAt <= effectiveDate &&
                        x.EndsAt >= effectiveDate)
            .OrderByDescending(x => x.StartsAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Percent)
            .FirstOrDefaultAsync(cancellationToken);
        if (promotion is not null)
        {
            return ToDecimal(promotion.Value);
        }

        var now = DateTime.UtcNow;
        var currentPromotion = await _dbContext.Promotions
            .AsNoTracking()
            .Where(x => x.PartId == partId && x.StartsAt <= now && x.EndsAt >= now)
            .OrderByDescending(x => x.StartsAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Percent)
            .FirstOrDefaultAsync(cancellationToken);
        return currentPromotion is null ? 0m : ToDecimal(currentPromotion.Value);
    }

    private async Task<decimal> GetActivePromotionPercentAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var promotion = await _dbContext.Promotions
            .AsNoTracking()
            .Where(x => x.PartId == partId &&
                        x.StartsAt <= effectiveDate &&
                        x.EndsAt >= effectiveDate)
            .OrderByDescending(x => x.StartsAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Percent)
            .FirstOrDefaultAsync(cancellationToken);
        return promotion is null ? 0m : ToDecimal(promotion.Value);
    }

    private static decimal CalculateDiscount(decimal productSum, decimal discountPercent) =>
        Math.Round(productSum * discountPercent / 100m, 2, MidpointRounding.AwayFromZero);

    private static DateTimeOffset? ToDateTimeOffset(DateTime? value) =>
        value is null
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static decimal ToDecimal(double value) =>
        Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private sealed record PreparedOrderItem(
        CreateOrderItemRequest Request,
        decimal UnitPrice,
        decimal DiscountPercent);

    private sealed record PartPricing(
        int StockQuantity,
        decimal UnitPrice,
        decimal DiscountPercent);

    private sealed record ConfigurationPricing(
        string Name,
        decimal UnitPrice,
        decimal DiscountPercent);

    private int BuyerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
}
