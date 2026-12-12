namespace PCBuilder.Models;

public sealed record CartLine(int LineId, string Type, int Id, int Quantity, CartItemResponse? Quote);

public sealed record CartSnapshot(int? Id, List<CartLine> Lines, decimal ProductSum,
    decimal Discount, decimal? Total, string Version);

public sealed record CartAddition(int Quantity, int? StockQuantity);

public sealed record CartCheckoutRequest(int CartId, string Version);

public sealed class CartConflict(string message) : Exception(message) { }
