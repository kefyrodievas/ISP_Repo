using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

public sealed record ProcessPaymentRequest
{
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Country { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string City { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(100, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Street { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(10, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string HouseNumber { get; init; }

    [StringLength(10, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public string? ApartmentNumber { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), RegularExpression(@"^(?:LT-)?\d{5}$", ErrorMessage = "Neteisingas pašto kodas.")]
    public required string PostalCode { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), RegularExpression("^(SEB|Swedbank|Luminor|Artea|Citadele|Urbo bankas)$", ErrorMessage = "Pasirinkite tinkamą banką.")]
    public required string Bank { get; init; }
}

public sealed record ProcessPaymentResponse(
    bool Success,
    string Message,
    string? ShipmentCode,
    bool PaymentApproved,
    bool ShipmentCreated);

internal sealed record MockPaymentRequest(
    string OrderId,
    decimal Amount,
    string Bank,
    string FirstName,
    string LastName,
    string Email);

internal sealed record MockPaymentResponse(
    bool Success,
    string Message);

internal sealed record CreateShipmentRequest(
    string OrderId,
    DeliveryAddress Address);

internal sealed record DeliveryAddress(
    string Country,
    string City,
    string Street,
    string HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

internal sealed record CreateShipmentResponse(
    bool Success,
    string? ShipmentCode,
    string Message);
