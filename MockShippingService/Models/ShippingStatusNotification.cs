
namespace MockShippingService.Models;

public sealed record ShippingStatusNotification
{
    public string EventId { get; init; } = string.Empty;
    public string ShipmentCode { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; }
}
