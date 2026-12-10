using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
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
    private readonly MySqlDataSource _dataSource;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        MySqlDataSource dataSource,
        ILogger<OrdersController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _dataSource = dataSource;
        _logger = logger;
    }

    [HttpGet]
    [EndpointSummary("List orders belonging to the signed-in buyer")]
    [ProducesResponseType<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var orders = await GetOrdersAsync(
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
        var order = await GetOrderAsync(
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

        var part = await GetCartPartAsync(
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
        var result = await CreateOrderAsync(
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
        var cancellationContext = await GetOrderCancellationContextAsync(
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

        var result = await CancelOrderAsync(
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
        var order = await GetPaymentContextAsync(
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

        var addressId = await SaveDeliveryAddressAsync(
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

        if (!await MarkPaymentApprovedAsync(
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

        if (!await SaveShipmentCodeAsync(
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

    private async Task<IReadOnlyList<OrderSummaryResponse>> GetOrdersAsync(
        int buyerId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT Id, Sukurimo_data, Apmokejimo_data, Pristatymo_data, Busena,
                   Prekiu_suma, Nuolaida, Bankas, Siuntos_kodas
            FROM Uzsakymas
            WHERE FK_Paskyra = @buyerId AND Busena <> 'Krepšelis'
            ORDER BY Sukurimo_data DESC, Id DESC
            """,
            connection);
        command.Parameters.AddWithValue("@buyerId", buyerId);

        var orders = new List<OrderSummaryResponse>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            orders.Add(ReadSummary(reader));
        }

        return orders;
    }

    private async Task<OrderResponse?> GetOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        var header = await ReadOrderHeaderAsync(
            connection,
            buyerId,
            orderId,
            cancellationToken);
        if (header is null)
        {
            return null;
        }

        var parts = await ReadOrderPartLinesAsync(
            connection,
            orderId,
            header.CreationDate.UtcDateTime,
            cancellationToken);
        var configurations = await ReadOrderConfigurationLinesAsync(
            connection,
            orderId,
            header.CreationDate.UtcDateTime,
            cancellationToken);

        return new OrderResponse(
            header.Id,
            header.CreationDate,
            header.PaymentDate,
            header.DeliveryDate,
            header.Status,
            header.ProductSum,
            header.Discount,
            header.Bank,
            header.ShipmentCode,
            header.Address,
            parts,
            configurations);
    }

    private async Task<CartItemResponse?> GetCartPartAsync(
        int partId,
        int quantity,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT p.Pavadinimas, p.Sandelio_kiekis, k.Kaina,
                   COALESCE((
                       SELECT a.Procentai
                       FROM Akcija a
                       WHERE a.FK_Kompiuterio_dalis = p.Id
                         AND UTC_TIMESTAMP() BETWEEN a.Pradzios_data AND a.Pabaigos_data
                       ORDER BY a.Pradzios_data DESC, a.Id DESC
                       LIMIT 1
                   ), 0)
            FROM Kompiuterio_dalis p
            JOIN Kaina k ON k.FK_Kompiuterio_dalis = p.Id
            WHERE p.Id = @partId
            ORDER BY k.Nustatymo_data DESC, k.Id DESC
            LIMIT 1
            """,
            connection);
        command.Parameters.AddWithValue("@partId", partId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var unitPrice = ToDecimal(reader.GetValue(2));
        var discountPercent = ToDecimal(reader.GetValue(3));
        var productSum = unitPrice * quantity;
        var discount = Math.Round(
            productSum * discountPercent / 100m,
            2,
            MidpointRounding.AwayFromZero);

        return new CartItemResponse(
            partId,
            "part",
            reader.GetString(0),
            quantity,
            unitPrice,
            discountPercent,
            productSum,
            discount,
            reader.GetInt32(1));
    }

    private async Task<CartItemResponse?> GetCartConfigurationAsync(
        int configurationId,
        int quantity,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        var pricing = await ReadConfigurationPricingAsync(
            connection,
            configurationId,
            DateTime.UtcNow,
            transaction: null,
            cancellationToken);
        if (pricing is null)
        {
            return null;
        }

        var productSum = pricing.UnitPrice * quantity;
        var discount = Math.Round(
            productSum * pricing.DiscountPercent / 100m,
            2,
            MidpointRounding.AwayFromZero);
        return new CartItemResponse(
            configurationId,
            "configuration",
            pricing.Name,
            quantity,
            pricing.UnitPrice,
            pricing.DiscountPercent,
            productSum,
            discount,
            null);
    }

    private async Task<CreateOrderResult> CreateOrderAsync(
        int buyerId,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using (var buyerCommand = new MySqlCommand(
            """
            SELECT COUNT(*)
            FROM Paskyra
            WHERE Id = @buyerId AND Role = 'Pirkėjas' AND Uzblokuota = 0
            """,
            connection,
            transaction))
        {
            buyerCommand.Parameters.AddWithValue("@buyerId", buyerId);
            if (Convert.ToInt32(
                    await buyerCommand.ExecuteScalarAsync(cancellationToken),
                    CultureInfo.InvariantCulture) == 0)
            {
                throw new InvalidOperationException(
                    $"Authenticated buyer account {buyerId} is missing, blocked, or not a buyer.");
            }
        }

        var creationDate = DateTime.UtcNow;
        var preparedItems = new List<CreateOrderItemRequest>(request.Items.Count);
        decimal productSum = 0;
        decimal discount = 0;

        foreach (var item in request.Items)
        {
            decimal unitPrice;
            decimal discountPercent;
            if (item.Type == "part")
            {
                var pricing = await ReadCurrentPartPricingAsync(
                    connection,
                    item.Id,
                    creationDate,
                    transaction,
                    cancellationToken);
                if (pricing is null)
                {
                    var exists = await ExistsAsync(
                        connection,
                        "SELECT COUNT(*) FROM Kompiuterio_dalis WHERE Id = @id",
                        item.Id,
                        transaction,
                        cancellationToken);
                    await transaction.RollbackAsync(cancellationToken);
                    return new CreateOrderResult(
                        null,
                        exists ? CreateOrderFailure.PartHasNoPrice : CreateOrderFailure.PartNotFound);
                }
                if (pricing.StockQuantity < item.Quantity)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new CreateOrderResult(null, CreateOrderFailure.InsufficientStock);
                }
                unitPrice = pricing.UnitPrice;
                discountPercent = pricing.DiscountPercent;
            }
            else if (item.Type == "configuration")
            {
                var pricing = await ReadConfigurationPricingAsync(
                    connection,
                    item.Id,
                    creationDate,
                    transaction,
                    cancellationToken);
                if (pricing is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new CreateOrderResult(null, CreateOrderFailure.ConfigurationNotFound);
                }
                unitPrice = pricing.UnitPrice;
                discountPercent = pricing.DiscountPercent;
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
                return new CreateOrderResult(null, CreateOrderFailure.PartNotFound);
            }

            var lineProductSum = unitPrice * item.Quantity;
            productSum += lineProductSum;
            discount += CalculateDiscount(lineProductSum, discountPercent);
            preparedItems.Add(item);
        }

        await using var orderCommand = new MySqlCommand(
            """
            INSERT INTO Uzsakymas
                (Sukurimo_data, Apmokejimo_data, Pristatymo_data, Busena,
                 Prekiu_suma, Nuolaida, Bankas, Siuntos_kodas, FK_Paskyra, FK_Adresas)
            VALUES
                (@createdAt, NULL, NULL, 'Nesumokėtas',
                 @productSum, @discount, NULL, NULL, @buyerId, NULL)
            """,
            connection,
            transaction);
        orderCommand.Parameters.AddWithValue("@createdAt", creationDate);
        orderCommand.Parameters.AddWithValue("@productSum", productSum);
        orderCommand.Parameters.AddWithValue("@discount", discount);
        orderCommand.Parameters.AddWithValue("@buyerId", buyerId);
        await orderCommand.ExecuteNonQueryAsync(cancellationToken);
        var orderId = checked((int)orderCommand.LastInsertedId);

        foreach (var preparedItem in preparedItems)
        {
            if (preparedItem.Type == "part")
            {
                await using var lineCommand = new MySqlCommand(
                    """
                    INSERT INTO Uzsakyta_dalis (Kiekis, FK_Uzsakymas, FK_Kompiuterio_dalis)
                    VALUES (@quantity, @orderId, @itemId)
                    """,
                    connection,
                    transaction);
                lineCommand.Parameters.AddWithValue("@quantity", preparedItem.Quantity);
                lineCommand.Parameters.AddWithValue("@orderId", orderId);
                lineCommand.Parameters.AddWithValue("@itemId", preparedItem.Id);
                await lineCommand.ExecuteNonQueryAsync(cancellationToken);
            }
            else
            {
                await using var lineCommand = new MySqlCommand(
                    """
                    INSERT INTO Uzsakyta_komplektacija
                        (Kiekis, FK_Uzsakymas, FK_Komplektacija)
                    VALUES (@quantity, @orderId, @itemId)
                    """,
                    connection,
                    transaction);
                lineCommand.Parameters.AddWithValue("@quantity", preparedItem.Quantity);
                lineCommand.Parameters.AddWithValue("@orderId", orderId);
                lineCommand.Parameters.AddWithValue("@itemId", preparedItem.Id);
                await lineCommand.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        var order = await GetOrderAsync(buyerId, orderId, cancellationToken);
        return new CreateOrderResult(order, null);
    }
    private async Task<PaymentOrderContext?> GetPaymentContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT o.Busena, o.Prekiu_suma, o.Nuolaida,
                   p.Vardas, p.Pavarde, p.El_Pastas
            FROM Uzsakymas o
            JOIN Paskyra p ON p.Id = o.FK_Paskyra
            WHERE o.Id = @orderId AND o.FK_Paskyra = @buyerId
            """,
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new PaymentOrderContext(
            reader.GetString(0),
            ToDecimal(reader.GetValue(1)),
            ToDecimal(reader.GetValue(2)),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5));
    }

    private async Task<int?> SaveDeliveryAddressAsync(
        int buyerId,
        int orderId,
        ProcessPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        int? addressId;
        await using (var orderCommand = new MySqlCommand(
            """
            SELECT FK_Adresas
            FROM Uzsakymas
            WHERE Id = @orderId AND FK_Paskyra = @buyerId AND Busena = 'Nesumokėtas'
            FOR UPDATE
            """,
            connection,
            transaction))
        {
            orderCommand.Parameters.AddWithValue("@orderId", orderId);
            orderCommand.Parameters.AddWithValue("@buyerId", buyerId);
            await using var reader = await orderCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            addressId = reader.IsDBNull(0)
                ? null
                : reader.GetInt32(0);
        }

        if (addressId is int existingAddressId)
        {
            await using var addressCommand = new MySqlCommand(
                """
                UPDATE Adresas
                SET Salis = @country, Miestas = @city, Gatve = @street,
                    Namo_numeris = @houseNumber, Buto_numeris = @apartmentNumber,
                    Pasto_kodas = @postalCode
                WHERE Id = @addressId
                """,
                connection,
                transaction);
            AddAddressParameters(addressCommand, request);
            addressCommand.Parameters.AddWithValue("@addressId", existingAddressId);
            await addressCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        else
        {
            await using var addressCommand = new MySqlCommand(
                """
                INSERT INTO Adresas
                    (Salis, Miestas, Gatve, Namo_numeris, Buto_numeris, Pasto_kodas)
                VALUES
                    (@country, @city, @street, @houseNumber, @apartmentNumber, @postalCode)
                """,
                connection,
                transaction);
            AddAddressParameters(addressCommand, request);
            await addressCommand.ExecuteNonQueryAsync(cancellationToken);
            addressId = checked((int)addressCommand.LastInsertedId);

            await using var updateOrderCommand = new MySqlCommand(
                """
                UPDATE Uzsakymas
                SET FK_Adresas = @addressId
                WHERE Id = @orderId AND FK_Paskyra = @buyerId AND Busena = 'Nesumokėtas'
                """,
                connection,
                transaction);
            updateOrderCommand.Parameters.AddWithValue("@addressId", addressId.Value);
            updateOrderCommand.Parameters.AddWithValue("@orderId", orderId);
            updateOrderCommand.Parameters.AddWithValue("@buyerId", buyerId);
            if (await updateOrderCommand.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return addressId;
    }

    private async Task<bool> MarkPaymentApprovedAsync(
        int buyerId,
        int orderId,
        string bank,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            UPDATE Uzsakymas
            SET Busena = 'Sumokėtas', Apmokejimo_data = @paymentDate,
                Bankas = @bank, Siuntos_kodas = NULL
            WHERE Id = @orderId AND FK_Paskyra = @buyerId
              AND Busena = 'Nesumokėtas' AND FK_Adresas IS NOT NULL
            """,
            connection);
        command.Parameters.AddWithValue("@paymentDate", DateTime.UtcNow);
        command.Parameters.AddWithValue("@bank", bank);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private async Task<bool> SaveShipmentCodeAsync(
        int orderId,
        string shipmentCode,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            UPDATE Uzsakymas
            SET Siuntos_kodas = @shipmentCode
            WHERE Id = @orderId AND Busena = 'Sumokėtas'
            """,
            connection);
        command.Parameters.AddWithValue("@shipmentCode", shipmentCode);
        command.Parameters.AddWithValue("@orderId", orderId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private async Task<OrderCancellationContext?> GetOrderCancellationContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT Busena, Siuntos_kodas, Pristatymo_data
            FROM Uzsakymas
            WHERE Id = @orderId AND FK_Paskyra = @buyerId
            """,
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new OrderCancellationContext(
            reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetString(1),
            ReadNullableDate(reader, 2));
    }

    private async Task<OrderMutationResult> CancelOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            UPDATE Uzsakymas
            SET Busena = 'Atšauktas'
            WHERE Id = @orderId AND FK_Paskyra = @buyerId
              AND Busena IN ('Nesumokėtas', 'Sumokėtas')
              AND Pristatymo_data IS NULL
            """,
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 1)
        {
            return OrderMutationResult.Success;
        }

        return await OrderExistsAsync(connection, buyerId, orderId, cancellationToken)
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }

    private async Task<OrderMutationResult> UpdateShippingStatusAsync(
        string shipmentCode,
        string status,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var newStatus = status == "Delivered" ? "Pristatytas" : "Atšauktas";
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            UPDATE Uzsakymas
            SET Busena = @status,
                Pristatymo_data = CASE WHEN @isDelivered = 1 THEN @deliveryDate ELSE Pristatymo_data END
            WHERE Siuntos_kodas = @shipmentCode AND Busena = 'Sumokėtas'
            """,
            connection);
        command.Parameters.AddWithValue("@status", newStatus);
        command.Parameters.AddWithValue("@isDelivered", status == "Delivered" ? 1 : 0);
        command.Parameters.AddWithValue("@deliveryDate", timestamp.ToUniversalTime());
        command.Parameters.AddWithValue("@shipmentCode", shipmentCode);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 1)
        {
            return OrderMutationResult.Success;
        }

        await using var existsCommand = new MySqlCommand(
            "SELECT COUNT(*) FROM Uzsakymas WHERE Siuntos_kodas = @shipmentCode",
            connection);
        existsCommand.Parameters.AddWithValue("@shipmentCode", shipmentCode);
        return Convert.ToInt32(
                await existsCommand.ExecuteScalarAsync(cancellationToken),
                CultureInfo.InvariantCulture) > 0
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }

    private static async Task<OrderHeader?> ReadOrderHeaderAsync(
        MySqlConnection connection,
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            """
            SELECT o.Id, o.Sukurimo_data, o.Apmokejimo_data, o.Pristatymo_data,
                   o.Busena, o.Prekiu_suma, o.Nuolaida, o.Bankas, o.Siuntos_kodas,
                   a.Id, a.Salis, a.Miestas, a.Gatve, a.Namo_numeris,
                   a.Buto_numeris, a.Pasto_kodas
            FROM Uzsakymas o
            LEFT JOIN Adresas a ON a.Id = o.FK_Adresas
            WHERE o.Id = @orderId AND o.FK_Paskyra = @buyerId
            """,
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        OrderAddressResponse? address = reader.IsDBNull(9)
            ? null
            : new OrderAddressResponse(
                reader.GetString(10),
                reader.GetString(11),
                reader.GetString(12),
                reader.IsDBNull(13) ? null : reader.GetString(13),
                reader.IsDBNull(14) ? null : reader.GetString(14),
                reader.GetString(15));

        return new OrderHeader(
            reader.GetInt32(0),
            ToDateTimeOffset(reader.GetDateTime(1)),
            ReadNullableDate(reader, 2),
            ReadNullableDate(reader, 3),
            reader.GetString(4),
            ToDecimal(reader.GetValue(5)),
            ToDecimal(reader.GetValue(6)),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8),
            address);
    }

    private static async Task<IReadOnlyList<OrderLineResponse>> ReadOrderPartLinesAsync(
        MySqlConnection connection,
        int orderId,
        DateTime creationDate,
        CancellationToken cancellationToken)
    {
        var lines = new List<OrderLineResponse>();
        await using var command = new MySqlCommand(
            """
            SELECT part.Id, part.Pavadinimas, line.Kiekis,
                   COALESCE(
                       (SELECT price.Kaina
                        FROM Kaina price
                        WHERE price.FK_Kompiuterio_dalis = part.Id
                          AND price.Nustatymo_data <= @creationDate
                        ORDER BY price.Nustatymo_data DESC, price.Id DESC
                        LIMIT 1),
                       (SELECT currentPrice.Kaina
                        FROM Kaina currentPrice
                        WHERE currentPrice.FK_Kompiuterio_dalis = part.Id
                        ORDER BY currentPrice.Nustatymo_data DESC, currentPrice.Id DESC
                        LIMIT 1),
                       0
                   ) AS UnitPrice,
                   COALESCE(
                       (SELECT promotion.Procentai
                        FROM Akcija promotion
                        WHERE promotion.FK_Kompiuterio_dalis = part.Id
                          AND @creationDate BETWEEN promotion.Pradzios_data AND promotion.Pabaigos_data
                        ORDER BY promotion.Pradzios_data DESC, promotion.Id DESC
                        LIMIT 1),
                       (SELECT currentPromotion.Procentai
                        FROM Akcija currentPromotion
                        WHERE currentPromotion.FK_Kompiuterio_dalis = part.Id
                          AND UTC_TIMESTAMP() BETWEEN currentPromotion.Pradzios_data AND currentPromotion.Pabaigos_data
                        ORDER BY currentPromotion.Pradzios_data DESC, currentPromotion.Id DESC
                        LIMIT 1),
                       0
                   ) AS DiscountPercent
            FROM Uzsakyta_dalis line
            JOIN Kompiuterio_dalis part ON part.Id = line.FK_Kompiuterio_dalis
            WHERE line.FK_Uzsakymas = @orderId
            """,
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@creationDate", creationDate);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var quantity = reader.GetInt32(2);
            var unitPrice = ToDecimal(reader.GetValue(3));
            var discountPercent = ToDecimal(reader.GetValue(4));
            var productSum = unitPrice * quantity;
            var discount = Math.Round(
                productSum * discountPercent / 100m,
                2,
                MidpointRounding.AwayFromZero);
            lines.Add(new OrderLineResponse(
                reader.GetInt32(0),
                reader.GetString(1),
                quantity,
                unitPrice,
                discountPercent,
                productSum,
                discount));
        }

        return lines;
    }

    private static async Task<IReadOnlyList<OrderLineResponse>> ReadOrderConfigurationLinesAsync(
        MySqlConnection connection,
        int orderId,
        DateTime creationDate,
        CancellationToken cancellationToken)
    {
        var seeds = new List<(int Id, int Quantity)>();
        await using (var command = new MySqlCommand(
            """
            SELECT configuration.Id, line.Kiekis
            FROM Uzsakyta_komplektacija line
            JOIN Komplektacija configuration ON configuration.Id = line.FK_Komplektacija
            WHERE line.FK_Uzsakymas = @orderId
            """,
            connection))
        {
            command.Parameters.AddWithValue("@orderId", orderId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                seeds.Add((reader.GetInt32(0), reader.GetInt32(1)));
            }
        }

        var lines = new List<OrderLineResponse>(seeds.Count);
        foreach (var seed in seeds)
        {
            var pricing = await ReadConfigurationPricingAsync(
                connection,
                seed.Id,
                creationDate,
                transaction: null,
                cancellationToken: cancellationToken);
            var unitPrice = pricing?.UnitPrice ?? 0;
            var discountPercent = pricing?.DiscountPercent ?? 0;
            var productSum = unitPrice * seed.Quantity;
            var lineDiscount = CalculateDiscount(productSum, discountPercent);
            lines.Add(new OrderLineResponse(
                seed.Id,
                pricing?.Name ?? $"Komplektacija #{seed.Id}",
                seed.Quantity,
                unitPrice,
                discountPercent,
                productSum,
                lineDiscount));
        }

        return lines;
    }

    private static async Task<ConfigurationPricing?> ReadConfigurationPricingAsync(
        MySqlConnection connection,
        int configurationId,
        DateTime effectiveDate,
        MySqlTransaction? transaction,
        CancellationToken cancellationToken)
    {
        string name;
        decimal unitPrice;
        await using (var configurationCommand = new MySqlCommand(
            "SELECT Pavadinimas, Kaina FROM Komplektacija WHERE Id = @configurationId",
            connection,
            transaction))
        {
            configurationCommand.Parameters.AddWithValue("@configurationId", configurationId);
            await using var reader = await configurationCommand.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }
            name = reader.GetString(0);
            unitPrice = ToDecimal(reader.GetValue(1));
        }

        decimal componentGross = 0;
        decimal componentDiscount = 0;
        await using (var componentsCommand = new MySqlCommand(
            """
            SELECT component.Kiekis,
                   COALESCE(
                       (SELECT price.Kaina
                        FROM Kaina price
                        WHERE price.FK_Kompiuterio_dalis = component.FK_Kompiuterio_dalis
                          AND price.Nustatymo_data <= @effectiveDate
                        ORDER BY price.Nustatymo_data DESC, price.Id DESC
                        LIMIT 1),
                       (SELECT currentPrice.Kaina
                        FROM Kaina currentPrice
                        WHERE currentPrice.FK_Kompiuterio_dalis = component.FK_Kompiuterio_dalis
                        ORDER BY currentPrice.Nustatymo_data DESC, currentPrice.Id DESC
                        LIMIT 1),
                       0
                   ) AS UnitPrice,
                   COALESCE(
                       (SELECT promotion.Procentai
                        FROM Akcija promotion
                        WHERE promotion.FK_Kompiuterio_dalis = component.FK_Kompiuterio_dalis
                          AND @effectiveDate BETWEEN promotion.Pradzios_data AND promotion.Pabaigos_data
                        ORDER BY promotion.Pradzios_data DESC, promotion.Id DESC
                        LIMIT 1),
                       (SELECT currentPromotion.Procentai
                        FROM Akcija currentPromotion
                        WHERE currentPromotion.FK_Kompiuterio_dalis = component.FK_Kompiuterio_dalis
                          AND UTC_TIMESTAMP() BETWEEN currentPromotion.Pradzios_data AND currentPromotion.Pabaigos_data
                        ORDER BY currentPromotion.Pradzios_data DESC, currentPromotion.Id DESC
                        LIMIT 1),
                       0
                   ) AS DiscountPercent
            FROM Komplektacijos_dalis component
            WHERE component.FK_Komplektacija = @configurationId
            """,
            connection,
            transaction))
        {
            componentsCommand.Parameters.AddWithValue("@configurationId", configurationId);
            componentsCommand.Parameters.AddWithValue("@effectiveDate", effectiveDate);
            await using var reader = await componentsCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var lineGross = ToDecimal(reader.GetValue(1)) * reader.GetInt32(0);
                componentGross += lineGross;
                componentDiscount += CalculateDiscount(lineGross, ToDecimal(reader.GetValue(2)));
            }
        }

        // The database has no configuration-specific price or promotion history.
        // Use the stored configuration price and derive its promotion from its parts.
        var discountPercent = unitPrice > 0 && componentGross > 0
            ? Math.Min(componentDiscount / unitPrice * 100m, 100m)
            : 0;
        return new ConfigurationPricing(name, unitPrice, discountPercent);
    }

    private static async Task<PartPricing?> ReadCurrentPartPricingAsync(
        MySqlConnection connection,
        int partId,
        DateTime effectiveDate,
        MySqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            """
            SELECT part.Sandelio_kiekis,
                   COALESCE(
                       (SELECT price.Kaina
                        FROM Kaina price
                        WHERE price.FK_Kompiuterio_dalis = part.Id
                          AND price.Nustatymo_data <= @effectiveDate
                        ORDER BY price.Nustatymo_data DESC, price.Id DESC
                        LIMIT 1),
                       (SELECT currentPrice.Kaina
                        FROM Kaina currentPrice
                        WHERE currentPrice.FK_Kompiuterio_dalis = part.Id
                        ORDER BY currentPrice.Nustatymo_data DESC, currentPrice.Id DESC
                        LIMIT 1),
                       0
                   ) AS UnitPrice,
                   COALESCE((
                       SELECT promotion.Procentai
                       FROM Akcija promotion
                       WHERE promotion.FK_Kompiuterio_dalis = part.Id
                         AND @effectiveDate BETWEEN promotion.Pradzios_data AND promotion.Pabaigos_data
                       ORDER BY promotion.Pradzios_data DESC, promotion.Id DESC
                       LIMIT 1
                   ), 0) AS DiscountPercent
            FROM Kompiuterio_dalis part
            WHERE part.Id = @partId
            FOR UPDATE
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@partId", partId);
        command.Parameters.AddWithValue("@effectiveDate", effectiveDate);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }
        var unitPrice = ToDecimal(reader.GetValue(1));
        return unitPrice <= 0
            ? null
            : new PartPricing(reader.GetInt32(0), unitPrice, ToDecimal(reader.GetValue(2)));
    }

    private static async Task<bool> ExistsAsync(
        MySqlConnection connection,
        string sql,
        int id,
        MySqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture) > 0;
    }

    private static decimal CalculateDiscount(decimal productSum, decimal discountPercent) =>
        Math.Round(productSum * discountPercent / 100m, 2, MidpointRounding.AwayFromZero);
    private static async Task<bool> OrderExistsAsync(
        MySqlConnection connection,
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM Uzsakymas WHERE Id = @orderId AND FK_Paskyra = @buyerId",
            connection);
        command.Parameters.AddWithValue("@orderId", orderId);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture) > 0;
    }

    private static OrderSummaryResponse ReadSummary(MySqlDataReader reader) =>
        new(
            reader.GetInt32(0),
            ToDateTimeOffset(reader.GetDateTime(1)),
            ReadNullableDate(reader, 2),
            ReadNullableDate(reader, 3),
            reader.GetString(4),
            ToDecimal(reader.GetValue(5)),
            ToDecimal(reader.GetValue(6)),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8));

    private static DateTimeOffset? ReadNullableDate(MySqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal)
            ? null
            : ToDateTimeOffset(reader.GetDateTime(ordinal));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static decimal ToDecimal(object value) =>
        Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    private sealed record PartPricing(
        int StockQuantity,
        decimal UnitPrice,
        decimal DiscountPercent);

    private sealed record ConfigurationPricing(
        string Name,
        decimal UnitPrice,
        decimal DiscountPercent);

    private static void AddAddressParameters(
        MySqlCommand command,
        ProcessPaymentRequest request)
    {
        command.Parameters.AddWithValue("@country", request.Country);
        command.Parameters.AddWithValue("@city", request.City);
        command.Parameters.AddWithValue("@street", request.Street);
        command.Parameters.AddWithValue("@houseNumber", request.HouseNumber);
        command.Parameters.AddWithValue(
            "@apartmentNumber",
            (object?)request.ApartmentNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("@postalCode", request.PostalCode);
    }

    private sealed record OrderHeader(
        int Id,
        DateTimeOffset CreationDate,
        DateTimeOffset? PaymentDate,
        DateTimeOffset? DeliveryDate,
        string Status,
        decimal ProductSum,
        decimal Discount,
        string? Bank,
        string? ShipmentCode,
        OrderAddressResponse? Address);

    private int BuyerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
}
