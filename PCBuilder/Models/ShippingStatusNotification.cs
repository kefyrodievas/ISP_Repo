
namespace PCBuilder.Models;

/// <summary>Delivery or cancellation update sent by the shipping service.</summary>
public sealed record ShippingStatusNotification
{
    public string EventId { get; init; } = string.Empty;
    public string ShipmentCode { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; }
}
