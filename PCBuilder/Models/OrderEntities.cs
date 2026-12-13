

namespace PCBuilder.Models;


public sealed class Address
{
    public int Id { get; set; }
    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Street { get; set; } = null!;
    public string? HouseNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string PostalCode { get; set; } = null!;
}


public sealed class Order
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string Status { get; set; } = null!;
    public double ProductSum { get; set; }
    public double Discount { get; set; }
    public string? Bank { get; set; }
    public string? ShipmentCode { get; set; }
    public int BuyerId { get; set; }
    public int? AddressId { get; set; }
    public Account Buyer { get; set; } = null!;
    public Address? Address { get; set; }
}


public sealed class OrderPart
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int OrderId { get; set; }
    public int PartId { get; set; }
    public Order Order { get; set; } = null!;
    public ComputerPart Part { get; set; } = null!;
}


public sealed class OrderConfiguration
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int OrderId { get; set; }
    public int ConfigurationId { get; set; }
    public Order Order { get; set; } = null!;
    public Configuration Configuration { get; set; } = null!;
}
