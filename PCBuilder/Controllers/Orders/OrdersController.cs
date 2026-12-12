using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Pirkėjas")]
public sealed class OrdersController(
    PcBuilderContext db,
    ShipmentsController shipmentsController) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List orders belonging to the signed-in buyer")]
    [ProducesResponseType<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderSummaryResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var buyerId))
        {
            return Unauthorized();
        }

        // Užsakymų valdyklis -> Užsakymas (skaityti užsakymų sąrašą)
        var orders = await db.Orders
            .AsNoTracking()
            .Where(order => order.BuyerId == buyerId && order.Status != "Krepšelis")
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

        // Užsakymų valdyklis -> Užsakymų sąrašo langas (siųsti užsakymų sąrašą)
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
        if (!TryGetAccountId(out var buyerId))
        {
            return Unauthorized();
        }

        var order = await GetOrderAsync(buyerId, orderId, cancellationToken);
        // Užsakymų valdyklis -> Užsakymo peržiūros langas (siųsti užsakymo duomenis)
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("cart/checkout")]
    public async Task<IActionResult> CheckoutCart(
        [FromBody] CartCheckoutRequest request,
        [FromServices] CartService cart,
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var buyerId)) return Unauthorized();
        try
        {
            var id = await cart.CheckoutAsync(buyerId, request, cancellationToken);
            return Ok(new { id });
        }
        catch (CartConflict ex)
        {
            return Conflict(new { message = ex.Message });
        }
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
        if (!TryGetAccountId(out var buyerId))
        {
            return Unauthorized();
        }

        if (request.Items.GroupBy(x => (x.Type, x.Id)).Any(g => g.Count() > 1))
            return BadRequest(new { message = "Sujunkite pasikartojančias prekes į vieną eilutę." });

        var result = await CreateOrderAsync(buyerId, request, cancellationToken);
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
                Title = "Kompiuterio dalis nerasta",
                Detail = "Pasirinkta kompiuterio dalis šiuo metu nepasiekiama. Pasirinkite kitą prekę ir bandykite dar kartą."
            }),
            CreateOrderFailure.PartHasNoPrice => Conflict(new ProblemDetails
            {
                Title = "Kompiuterio dalis šiuo metu neparduodama",
                Detail = "Pasirinktos kompiuterio dalies kaina šiuo metu nežinoma. Pasirinkite kitą prekę ir bandykite dar kartą."
            }),
            CreateOrderFailure.InsufficientStock => Conflict(new ProblemDetails
            {
                Title = "Nepakanka prekių sandėlyje",
                Detail = "Pasirinktas kiekis viršija turimą kiekį sandėlyje. Sumažinkite kiekį ir bandykite dar kartą."
            }),
            CreateOrderFailure.ConfigurationNotFound => NotFound(new ProblemDetails
            {
                Title = "Komplektacija nerasta",
                Detail = "Pasirinkta komplektacija šiuo metu nepasiekiama. Pasirinkite kitą komplektaciją ir bandykite dar kartą."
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
        if (!TryGetAccountId(out var buyerId))
        {
            return Unauthorized();
        }

        var order = await db.Orders
            .AsNoTracking()
            .Where(x => x.Id == orderId && x.BuyerId == buyerId)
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
                Title = "Šio užsakymo atšaukti nebegalima",
                Detail = "Šio užsakymo atšaukti negalima, nes jis jau pristatytas, atšauktas arba jo būsena pasikeitė."
            });
        }

        if (!string.IsNullOrWhiteSpace(order.ShipmentCode))
        {
            // Užsakymų valdyklis -> Siuntų valdyklis (CancelShipmentAsync)
            var shipmentCancellation = await shipmentsController.CancelShipmentAsync(
                orderId, order.ShipmentCode, cancellationToken);
            if (shipmentCancellation is null)
            {
                return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
                {
                    Title = "Siuntos atšaukti nepavyko",
                    Detail = "Užsakymas kol kas nebuvo atšauktas. Bandykite dar kartą vėliau."
                });
            }

            if (shipmentCancellation.Success != true)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Siuntos atšaukti nepavyko",
                    Detail = shipmentCancellation.Message ??
                        "Nepavyko atšaukti siuntos. Bandykite dar kartą vėliau."
                });
            }
        }

        var result = await CancelOrderAsync(buyerId, orderId, cancellationToken);
        return result switch
        {
            OrderMutationResult.Success => NoContent(),
            OrderMutationResult.NotFound => NotFound(),
            _ => Conflict(new ProblemDetails
            {
                Title = "Šio užsakymo atšaukti nebegalima",
                Detail = "Šio užsakymo atšaukti negalima, nes jis jau pristatytas, atšauktas arba jo būsena pasikeitė."
            })
        };
    }

    private async Task<OrderResponse?> GetOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        // Užsakymų valdyklis -> Užsakymas (skaityti užsakymo būseną ir sumas langams)
        var order = await db.Orders
            .AsNoTracking()
            // Užsakymų valdyklis -> Adresas (skaityti pristatymo adresą)
            .Include(x => x.Address)
            .SingleOrDefaultAsync(
                x => x.Id == orderId && x.BuyerId == buyerId && x.Status != "Krepšelis",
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

    private async Task<CreateOrderResult> CreateOrderAsync(
        int buyerId,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        // Užsakymų valdyklis -> Paskyra (tikrinti pirkėją)
        var buyerExists = await db.Accounts.AnyAsync(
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
                // Užsakymų valdyklis -> Kompiuterio dalis (tikrinti prekę kuriant užsakymą)
                var part = await db.ComputerParts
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

                if (pricing.Stock < item.Quantity)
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

        var order = new Order
        {
            CreatedAt = creationDate,
            Status = "Nesumokėtas",
            ProductSum = (double)productSum,
            Discount = (double)discount,
            BuyerId = buyerId
        };
        db.Orders.Add(order);
        foreach (var preparedItem in preparedItems)
        {
            if (preparedItem.Request.Type == "part")
            {
                // Užsakymų valdyklis -> Užsakyta dalis (įrašyti užsakytas dalis)
                db.OrderParts.Add(new OrderPart
                {
                    Quantity = preparedItem.Request.Quantity,
                    Order = order,
                    PartId = preparedItem.Request.Id
                });
            }
            else
            {
                // Užsakymų valdyklis -> Užsakyta komplektacija (įrašyti užsakytas komplektacijas)
                db.OrderConfigurations.Add(new OrderConfiguration
                {
                    Quantity = preparedItem.Request.Quantity,
                    Order = order,
                    ConfigurationId = preparedItem.Request.Id
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var response = await GetOrderAsync(buyerId, order.Id, cancellationToken);
        return new CreateOrderResult(response, null);
    }

    private async Task<OrderMutationResult> CancelOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var updated = await db.Orders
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

        return await db.Orders.AnyAsync(
            x => x.Id == orderId && x.BuyerId == buyerId,
            cancellationToken)
            ? OrderMutationResult.InvalidState
            : OrderMutationResult.NotFound;
    }

    internal async Task<OrderMutationResult> UpdateOrderStatusAsync(
        string shipmentCode,
        string status,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var delivered = status == "Delivered";
        var deliveryDate = timestamp.ToUniversalTime();
        // Užsakymų valdyklis -> Užsakymas (atnaujinti užsakymo būseną)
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

    private async Task<IReadOnlyList<OrderLineResponse>> ReadOrderPartLinesAsync(
        int orderId,
        DateTime creationDate,
        CancellationToken cancellationToken)
    {
        // Užsakymų valdyklis -> Užsakyta dalis (skaityti užsakytas dalis)
        var lines = await db.OrderParts
            .AsNoTracking()
            .Where(x => x.OrderId == orderId)
            // Užsakymų valdyklis -> Kompiuterio dalis (skaityti dalies duomenis)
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
        // Užsakymų valdyklis -> Užsakyta komplektacija (skaityti užsakytas komplektacijas)
        var lines = await db.OrderConfigurations
            .AsNoTracking()
            .Where(x => x.OrderId == orderId)
            // Užsakymų valdyklis -> Komplektacija (skaityti komplektacijos duomenis)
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

    private async Task<PartPricing?> ReadCurrentPartPricingAsync(
        ComputerPart part,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var price = await GetPriceAtAsync(part.Id, effectiveDate, cancellationToken);
        if (price is null || price <= 0m)
        {
            return null;
        }

        return new PartPricing(
            part.Stock,
            price.Value,
            await GetPromotionAtAsync(part.Id, effectiveDate, cancellationToken));
    }

    private static DateTimeOffset? ToDateTimeOffset(DateTime? value) =>
        value is null
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private bool TryGetAccountId(out int buyerId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out buyerId);
    }
    private async Task<ConfigurationPricing?> ReadConfigurationPricingAsync(
        int configurationId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        // Užsakymų valdyklis -> Komplektacija (skaityti komplektacijos kainą)
        var storedConfiguration = await db.Configurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);
        if (storedConfiguration is null)
        {
            return null;
        }

        var components = await db.ConfigurationParts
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

        var unitPrice = ToDecimal(storedConfiguration.Price);
        var discountPercent = unitPrice > 0 && componentGross > 0
            ? Math.Min(componentDiscount / unitPrice * 100m, 100m)
            : 0m;
        return new ConfigurationPricing(storedConfiguration.Name, unitPrice, discountPercent);
    }

    private async Task<decimal?> GetPriceAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        // Užsakymų valdyklis -> Kaina (skaityti kainą pagal datą)
        var historicalPrice = await db.Prices
            .AsNoTracking()
            .Where(x => x.ComputerPartId == partId && x.SetAt <= effectiveDate)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Amount)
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
        var price = await db.Prices
            .AsNoTracking()
            .Where(x => x.ComputerPartId == partId)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Amount)
            .FirstOrDefaultAsync(cancellationToken);
        return price is null ? null : ToDecimal(price.Value);
    }

    private async Task<decimal> GetPromotionAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var dates = new[] { effectiveDate, DateTime.UtcNow };
        foreach (var date in dates)
        {
            // Užsakymų valdyklis -> Akcija (skaityti akciją pagal datą)
            var promotion = await db.Promotions
                .AsNoTracking()
                .Where(x => x.ComputerPartId == partId &&
                            x.StartDate <= date &&
                            x.EndDate >= date)
                .OrderByDescending(x => x.StartDate)
                .ThenByDescending(x => x.Id)
                .Select(x => (double?)x.Percent)
                .FirstOrDefaultAsync(cancellationToken);
            if (promotion is not null)
            {
                return ToDecimal(promotion.Value);
            }
        }

        return 0m;
    }

    private static decimal CalculateDiscount(decimal productSum, decimal discountPercent) =>
        Math.Round(productSum * discountPercent / 100m, 2, MidpointRounding.AwayFromZero);

    private static decimal ToDecimal(double value) =>
        Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}
