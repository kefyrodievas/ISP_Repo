namespace MockShippingService.Models;

public sealed record CreateShipmentRequest(
    string OrderId,
    ShipmentDeliveryAddress Address);

public sealed record ShipmentDeliveryAddress(
    string Country,
    string City,
    string Street,
    string HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

public sealed record CreateShipmentResponse(
    bool Success,
    string? ShipmentCode,
    string Message);

public sealed record CancelShipmentRequest(string ShipmentCode);

public sealed record CancelShipmentResponse(bool Success, string Message);
