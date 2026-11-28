namespace MockShippingService.Models;

/// <summary>Request to create a shipment for an order.</summary>
public sealed record CreateShipmentRequest(
    string OrderId,
    ShipmentDeliveryAddress Address);

/// <summary>Delivery address associated with the shipment.</summary>
public sealed record ShipmentDeliveryAddress(
    string Country,
    string City,
    string Street,
    string HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

/// <summary>Result returned after creating a shipment.</summary>
public sealed record CreateShipmentResponse(
    bool Success,
    string? ShipmentCode,
    string Message);
