namespace PCBuilder.Models;

/// <summary>Data for creating an order from the items in the cart.</summary>
public sealed record CreateOrderRequest
{
    [System.ComponentModel.DataAnnotations.MinLength(1, ErrorMessage = "Pasirinkite bent vieną prekę.")]
    public required List<CreateOrderItemRequest> Items { get; init; }
}

public sealed record CreateOrderItemRequest
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Laukas privalomas.")]
    [System.ComponentModel.DataAnnotations.RegularExpression("^(part|configuration)$", ErrorMessage = "Neteisingas prekės tipas.")]
    public required string Type { get; init; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "Neteisinga prekė.")]
    public required int Id { get; init; }

    [System.ComponentModel.DataAnnotations.Range(1, 100, ErrorMessage = "Kiekis turi būti nuo 1 iki 100.")]
    public required int Quantity { get; init; }
}

/// <summary>Summary information for an order in the buyer's order list.</summary>
public sealed record OrderSummaryResponse(
    int Id,
    DateTimeOffset CreationDate,
    DateTimeOffset? PaymentDate,
    DateTimeOffset? DeliveryDate,
    string Status,
    decimal ProductSum,
    decimal Discount,
    string? Bank,
    string? ShipmentCode);

/// <summary>Full order details, including its address and ordered items.</summary>
public sealed record OrderResponse(
    int Id,
    DateTimeOffset CreationDate,
    DateTimeOffset? PaymentDate,
    DateTimeOffset? DeliveryDate,
    string Status,
    decimal ProductSum,
    decimal Discount,
    string? Bank,
    string? ShipmentCode,
    OrderAddressResponse? Address,
    IReadOnlyList<OrderLineResponse> Parts,
    IReadOnlyList<OrderLineResponse> Configurations);

/// <summary>A delivery address attached to an order.</summary>
public sealed record OrderAddressResponse(
    string Country,
    string City,
    string Street,
    string? HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

/// <summary>A part or configuration and its quantity in an order.</summary>
public sealed record OrderLineResponse(
    int Id,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal ProductSum,
    decimal Discount);

/// <summary>Database-backed part or configuration information shown in the cart.</summary>
public sealed record CartItemResponse(
    int Id,
    string Type,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal ProductSum,
    decimal Discount,
    int? StockQuantity);

/// <summary>The result of creating an order from the current cart.</summary>
public sealed record CreateOrderResult(OrderResponse? Order, CreateOrderFailure? Failure);

/// <summary>Reason an order could not be created.</summary>
public enum CreateOrderFailure
{
    PartNotFound,
    PartHasNoPrice,
    InsufficientStock,
    ConfigurationNotFound
}

/// <summary>The result of changing an order's state.</summary>
public enum OrderMutationResult
{
    Success,
    NotFound,
    InvalidState
}

/// <summary>Order and buyer details needed to start payment.</summary>
public sealed record PaymentOrderContext(
    string Status,
    decimal ProductSum,
    decimal Discount,
    string FirstName,
    string LastName,
    string Email);

/// <summary>Order state and shipment identifier needed before cancellation.</summary>
public sealed record OrderCancellationContext(
    string Status,
    string? ShipmentCode,
    DateTimeOffset? DeliveryDate);

/// <summary>Request sent to the shipping service to cancel an existing shipment.</summary>
public sealed record CancelShipmentRequest(string ShipmentCode);

/// <summary>Shipping service response for a shipment cancellation.</summary>
public sealed record CancelShipmentResponse(bool Success, string Message);

internal sealed record PreparedOrderItem(
    CreateOrderItemRequest Request,
    decimal UnitPrice,
    decimal DiscountPercent);

internal sealed record PartPricing(
    int Stock,
    decimal UnitPrice,
    decimal DiscountPercent);

internal sealed record ConfigurationPricing(
    string Name,
    decimal UnitPrice,
    decimal DiscountPercent);
