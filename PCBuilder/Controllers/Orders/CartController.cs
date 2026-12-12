using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class CartController(PcBuilderContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("parts/{partId:int}")]
    [EndpointSummary("Get the current database price and stock for a cart part")]
    [ProducesResponseType<CartItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartItemResponse>> GetCartPart(
        int partId,
        [FromQuery] int quantity,
        CancellationToken cancellationToken)
    {
        if (quantity is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisingas kiekis",
                Detail = "Kiekis turi būti nuo 1 iki 100."
            });
        }

        var part = await GetCartPartAsync(partId, quantity, cancellationToken);
        return part is null
            ? NotFound(new ProblemDetails
            {
                Title = "Prekė nerasta",
                Detail = "Pasirinkta prekė šiuo metu nepasiekiama. Pasirinkite kitą prekę arba bandykite vėliau."
            })
            : Ok(part);
    }

    [AllowAnonymous]
    [HttpGet("configurations/{configurationId:int}")]
    [EndpointSummary("Get the current database price for a cart configuration")]
    [ProducesResponseType<CartItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartItemResponse>> GetCartConfiguration(
        int configurationId,
        [FromQuery] int quantity,
        CancellationToken cancellationToken)
    {
        if (quantity is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Neteisingas kiekis",
                Detail = "Kiekis turi būti nuo 1 iki 100."
            });
        }

        var storedConfiguration = await GetCartConfigurationAsync(
            configurationId,
            quantity,
            cancellationToken);
        return storedConfiguration is null ? NotFound() : Ok(storedConfiguration);
    }

    private async Task<CartItemResponse?> GetCartPartAsync(
        int partId,
        int quantity,
        CancellationToken cancellationToken)
    {
        // Krepšelio valdyklis -> Kompiuterio dalis (skaityti prekės duomenis)
        var part = await db.ComputerParts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == partId, cancellationToken);
        if (part is null)
        {
            return null;
        }

        var price = await GetLatestPriceAsync(partId, cancellationToken);
        if (price is null)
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

    private async Task<CartItemResponse?> GetCartConfigurationAsync(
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
        // Krepšelio valdyklis -> Akcija (skaityti aktyvią akciją)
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
        // Krepšelio valdyklis -> Komplektacija (skaityti komplektacijos duomenis)
        var storedConfiguration = await db.Configurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);
        if (storedConfiguration is null)
        {
            return null;
        }

        // Krepšelio valdyklis -> Komplektacijos dalis (skaityti komplektacijos dalis)
        var components = await db.ConfigurationParts
            .AsNoTracking()
            .Where(x => x.ConfigurationId == configurationId)
            .ToListAsync(cancellationToken);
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
        // Krepšelio valdyklis -> Kaina (skaityti naujausią kainą)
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
