

namespace PCBuilder.Models;


public sealed class Configuration
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public double Price { get; set; }
    public int AccountId { get; set; }
}


public sealed class ConfigurationPart
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public int PartId { get; set; }
    public int ConfigurationId { get; set; }
}
