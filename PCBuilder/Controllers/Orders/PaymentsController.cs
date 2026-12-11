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
[Authorize(Roles = "Pirkėjas")]
public sealed class PaymentsController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    PcBuilderContext db,
    ILogger<PaymentsController> logger) : ControllerBase
{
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
        if (!TryGetAccountId(out var buyerId))
        {
            return Unauthorized();
        }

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

        var client = httpClientFactory.CreateClient();
        var paymentBaseUrl =
            configuration["MockServices:PaymentBaseUrl"]?.TrimEnd('/') ??
            "http://localhost:5220";
        var shippingBaseUrl =
            configuration["MockServices:ShippingBaseUrl"]?.TrimEnd('/') ??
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
            logger.LogError(exception, "Could not process payment for order {OrderId}.", orderId);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ProcessPaymentResponse(
                    false, "Nepavyko susisiekti su apmokėjimo sistema.", null, false, false));
        }

        if (!await MarkPaymentApprovedAsync(buyerId, orderId, request.Bank, cancellationToken))
        {
            logger.LogError("Payment succeeded but order {OrderId} could not be updated.", orderId);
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
                logger.LogWarning(
                    "Payment succeeded but shipment ordering failed for order {OrderId}: {Message}",
                    orderId,
                    message);
                return Ok(new ProcessPaymentResponse(true, message, null, true, false));
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException)
        {
            logger.LogError(
                exception,
                "Payment succeeded but shipment ordering failed for order {OrderId}.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true, "Apmokėjimas pavyko, tačiau siuntos užsakyti nepavyko.", null, true, false));
        }

        if (!await SaveShipmentCodeAsync(orderId, shipment.ShipmentCode, cancellationToken))
        {
            logger.LogError(
                "Payment and shipment succeeded, but shipment code for order {OrderId} could not be saved.",
                orderId);
            return Ok(new ProcessPaymentResponse(
                true, "Apmokėjimas pavyko, tačiau nepavyko išsaugoti siuntos kodo.", null, true, false));
        }

        return Ok(new ProcessPaymentResponse(
            true, "Apmokėjimas ir siuntos užsakymas sėkmingi.", shipment.ShipmentCode, true, true));
    }

    private async Task<PaymentOrderContext?> GetPaymentContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var context = await (
            from order in db.Orders.AsNoTracking()
            join buyer in db.Accounts.AsNoTracking()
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
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var order = await db.Orders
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
            order.Address = new Address();
        }

        order.Address.Country = request.Country;
        order.Address.City = request.City;
        order.Address.Street = request.Street;
        order.Address.HouseNumber = request.HouseNumber;
        order.Address.ApartmentNumber = request.ApartmentNumber;
        order.Address.PostalCode = request.PostalCode;
        await db.SaveChangesAsync(cancellationToken);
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
        return await db.Orders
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
        return await db.Orders
            .Where(x => x.Id == orderId && x.Status == "Sumokėtas")
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.ShipmentCode, shipmentCode),
                cancellationToken) == 1;
    }

    private bool TryGetAccountId(out int buyerId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out buyerId);
    }
    private static decimal ToDecimal(double value) =>
        Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}
