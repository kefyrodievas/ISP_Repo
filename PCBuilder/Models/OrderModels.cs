namespace PCBuilder.Models;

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

public sealed record OrderAddressResponse(
    string Country,
    string City,
    string Street,
    string? HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

public sealed record OrderLineResponse(
    int Id,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal ProductSum,
    decimal Discount);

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

public sealed record CreateOrderResult(OrderResponse? Order, CreateOrderFailure? Failure);

public enum CreateOrderFailure
{
    PartNotFound,
    PartHasNoPrice,
    InsufficientStock,
    ConfigurationNotFound
}

public enum OrderMutationResult
{
    Success,
    NotFound,
    InvalidState
}

public sealed record PaymentOrderContext(
    string Status,
    decimal ProductSum,
    decimal Discount,
    string FirstName,
    string LastName,
    string Email);

public sealed record OrderCancellationContext(
    string Status,
    string? ShipmentCode,
    DateTimeOffset? DeliveryDate);

public sealed record CancelShipmentRequest(string ShipmentCode);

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
