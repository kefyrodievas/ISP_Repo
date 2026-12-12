using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed partial class CartService
{
    public async Task<CartItemResponse?> GetCartPartAsync(
        int partId,
        int quantity,
        CancellationToken cancellationToken)
    {
        var part = await db.ComputerParts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == partId, cancellationToken);
        if (part is null)
        {
            return null;
        }

        var price = await GetPriceAtAsync(partId, DateTime.UtcNow, cancellationToken);
        if (price is null || price <= 0m)
        {
            return null;
        }

        var discountPercent = await GetActivePromotionPercentAsync(
            partId, DateTime.UtcNow, cancellationToken);
        var unitPrice = price.Value;
        var productSum = unitPrice * quantity;
        return new CartItemResponse(
            partId,
            "part",
            part.Name,
            quantity,
            unitPrice,
            discountPercent,
            productSum,
            CalculateDiscount(productSum, discountPercent),
            part.Stock);
    }

    public async Task<CartItemResponse?> GetCartConfigurationAsync(
        int configurationId,
        int quantity,
        CancellationToken cancellationToken)
    {
        var pricing = await ReadConfigurationPricingAsync(
            configurationId, DateTime.UtcNow, cancellationToken);
        if (pricing is null)
        {
            return null;
        }

        var productSum = pricing.UnitPrice * quantity;
        return new CartItemResponse(
            configurationId,
            "configuration",
            pricing.Name,
            quantity,
            pricing.UnitPrice,
            pricing.DiscountPercent,
            productSum,
            CalculateDiscount(productSum, pricing.DiscountPercent),
            null);
    }

    private async Task<decimal> GetActivePromotionPercentAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var promotion = await db.Promotions
            .AsNoTracking()
            .Where(x => x.ComputerPartId == partId &&
                        x.StartDate <= effectiveDate &&
                        x.EndDate >= effectiveDate)
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Percent)
            .FirstOrDefaultAsync(cancellationToken);
        return promotion is null ? 0m : ToDecimal(promotion.Value);
    }
    private async Task<ConfigurationPricing?> ReadConfigurationPricingAsync(
        int configurationId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var storedConfiguration = await db.Configurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);
        if (storedConfiguration is null)
        {
            return null;
        }

        var components = await db.ConfigurationParts
            .AsNoTracking()
            .Where(x => x.ConfigurationId == configurationId)
            .ToListAsync(cancellationToken);
        if (components.Count == 0 || components.Any(x => x.Quantity <= 0) || storedConfiguration.Price <= 0)
            return null;
        decimal componentGross = 0;
        decimal componentDiscount = 0;
        foreach (var component in components)
        {
            var componentPrice = await GetPriceAtAsync(
                component.PartId, effectiveDate, cancellationToken) ?? 0m;
            var componentDiscountPercent = await GetPromotionAtAsync(
                component.PartId, effectiveDate, cancellationToken);
            var lineGross = componentPrice * component.Quantity;
            componentGross += lineGross;
            componentDiscount += CalculateDiscount(lineGross, componentDiscountPercent);
        }

        var unitPrice = ToDecimal(storedConfiguration.Price);
        var discountPercent = unitPrice > 0 && componentGross > 0
            ? Math.Min(componentDiscount / unitPrice * 100m, 100m)
            : 0m;
        return new ConfigurationPricing(storedConfiguration.Name, unitPrice, discountPercent);
    }

    private async Task<decimal?> GetPriceAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var historicalPrice = await db.Prices
            .AsNoTracking()
            .Where(x => x.ComputerPartId == partId && x.SetAt <= effectiveDate)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Amount)
            .FirstOrDefaultAsync(cancellationToken);
        if (historicalPrice is not null)
        {
            return ToDecimal(historicalPrice.Value);
        }

        return await GetLatestPriceAsync(partId, cancellationToken);
    }

    private async Task<decimal?> GetLatestPriceAsync(
        int partId,
        CancellationToken cancellationToken)
    {
        var price = await db.Prices
            .AsNoTracking()
            .Where(x => x.ComputerPartId == partId)
            .OrderByDescending(x => x.SetAt)
            .ThenByDescending(x => x.Id)
            .Select(x => (double?)x.Amount)
            .FirstOrDefaultAsync(cancellationToken);
        return price is null ? null : ToDecimal(price.Value);
    }

    private async Task<decimal> GetPromotionAtAsync(
        int partId,
        DateTime effectiveDate,
        CancellationToken cancellationToken)
    {
        var dates = new[] { effectiveDate, DateTime.UtcNow };
        foreach (var date in dates)
        {
            var promotion = await db.Promotions
                .AsNoTracking()
                .Where(x => x.ComputerPartId == partId &&
                            x.StartDate <= date &&
                            x.EndDate >= date)
                .OrderByDescending(x => x.StartDate)
                .ThenByDescending(x => x.Id)
                .Select(x => (double?)x.Percent)
                .FirstOrDefaultAsync(cancellationToken);
            if (promotion is not null)
            {
                return ToDecimal(promotion.Value);
            }
        }

        return 0m;
    }

    private static decimal CalculateDiscount(decimal productSum, decimal discountPercent) =>
        Math.Round(productSum * discountPercent / 100m, 2, MidpointRounding.AwayFromZero);

    private static decimal ToDecimal(double value) =>
        Convert.ToDecimal(value, CultureInfo.InvariantCulture);
}
