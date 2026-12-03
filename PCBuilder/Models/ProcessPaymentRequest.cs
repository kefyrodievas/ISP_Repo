using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

/// <summary>Payment method and delivery details submitted for an order.</summary>
public sealed record ProcessPaymentRequest
{
    [Required, StringLength(150)]
    public required string Country { get; init; }

    [Required, StringLength(150)]
    public required string City { get; init; }

    [Required, StringLength(100)]
    public required string Street { get; init; }

    [Required, StringLength(10)]
    public required string HouseNumber { get; init; }

    [StringLength(10)]
    public string? ApartmentNumber { get; init; }

    [Required, RegularExpression(@"^(?:LT-)?\d{5}$")]
    public required string PostalCode { get; init; }

    [Required, RegularExpression("^(SEB|Swedbank|Luminor|Artea|Citadele|Urbo bankas)$")]
    public required string Bank { get; init; }
}

/// <summary>Result of the payment and shipment ordering process.</summary>
public sealed record ProcessPaymentResponse(
    bool Success,
    string Message,
    string? ShipmentCode,
    bool PaymentApproved,
    bool ShipmentCreated);

/// <summary>Payment message sent to the mock payment service.</summary>
internal sealed record MockPaymentRequest(
    string OrderId,
    decimal Amount,
    string Bank,
    string FirstName,
    string LastName,
    string Email);

/// <summary>Payment decision returned by the mock payment service.</summary>
internal sealed record MockPaymentResponse(
    bool Success,
    string Message);

/// <summary>Shipment request sent to the mock shipping service.</summary>
internal sealed record CreateShipmentRequest(
    string OrderId,
    DeliveryAddress Address);

/// <summary>Address sent to the mock shipping service.</summary>
internal sealed record DeliveryAddress(
    string Country,
    string City,
    string Street,
    string HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

/// <summary>Shipment result returned by the mock shipping service.</summary>
internal sealed record CreateShipmentResponse(
    bool Success,
    string? ShipmentCode,
    string Message);
