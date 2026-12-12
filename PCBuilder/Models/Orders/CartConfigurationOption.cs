namespace PCBuilder.Models;

public sealed record CartConfigurationPart(string Name, int Quantity);

public sealed record CartConfigurationOption(int Id, string Name, List<CartConfigurationPart> Parts,
    decimal? Price, int InCart, int Available, string? Reason);
