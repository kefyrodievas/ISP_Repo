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

/// <summary>Request to cancel an existing shipment.</summary>
public sealed record CancelShipmentRequest(string ShipmentCode);

/// <summary>Result returned after attempting to cancel a shipment.</summary>
public sealed record CancelShipmentResponse(bool Success, string Message);
