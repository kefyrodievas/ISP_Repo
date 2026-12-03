using PCBuilder.Models;

namespace PCBuilder.Services;

public interface IOrdersService
{
    Task<IReadOnlyList<OrderSummaryResponse>> GetOrdersAsync(
        int buyerId,
        CancellationToken cancellationToken);

    Task<OrderResponse?> GetOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken);

    Task<CartItemResponse?> GetCartPartAsync(
        int partId,
        int quantity,
        CancellationToken cancellationToken);

    Task<CartItemResponse?> GetCartConfigurationAsync(
        int configurationId,
        int quantity,
        CancellationToken cancellationToken);

    Task<CreateOrderResult> CreateOrderAsync(
        int buyerId,
        CreateOrderRequest request,
        CancellationToken cancellationToken);

    Task<PaymentOrderContext?> GetPaymentContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken);

    Task<int?> SaveDeliveryAddressAsync(
        int buyerId,
        int orderId,
        ProcessPaymentRequest request,
        CancellationToken cancellationToken);

    Task<bool> MarkPaymentApprovedAsync(
        int buyerId,
        int orderId,
        string bank,
        CancellationToken cancellationToken);

    Task<bool> SaveShipmentCodeAsync(
        int orderId,
        string shipmentCode,
        CancellationToken cancellationToken);

    Task<OrderCancellationContext?> GetOrderCancellationContextAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken);

    Task<OrderMutationResult> CancelOrderAsync(
        int buyerId,
        int orderId,
        CancellationToken cancellationToken);

    Task<OrderMutationResult> UpdateShippingStatusAsync(
        string shipmentCode,
        string status,
        DateTime timestamp,
        CancellationToken cancellationToken);
}
