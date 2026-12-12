using Microsoft.EntityFrameworkCore;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed partial class CartService
{
    public async Task<List<CartConfigurationOption>> ConfigurationOptionsAsync(
        int buyer, CancellationToken token, int? selectedId = null)
    {
        var owned = db.Configurations.AsNoTracking()
            .Where(x => EF.Property<int>(x, "OwnerId") == buyer);
        if (selectedId is int id) owned = owned.Where(x => x.Id == id);
        var builds = await owned.OrderBy(x => x.Id).ToListAsync(token);
        var result = new List<CartConfigurationOption>();
        if (builds.Count == 0) return result;

        var rows = await (from build in owned
                          join line in db.ConfigurationParts on build.Id equals line.ConfigurationId
                          join part in db.ComputerParts on line.PartId equals part.Id
                          select new { line.ConfigurationId, line.PartId, line.Quantity,
                              part.Manufacturer, part.Model, part.Stock }).ToListAsync(token);
        var reserved = await QuantitiesAsync(buyer, token);
        var current = await db.OrderConfigurations.AsNoTracking()
            .Where(x => x.Order.BuyerId == buyer && x.Order.Status == Active)
            .Select(x => new { x.ConfigurationId, x.Quantity }).ToListAsync(token);

        foreach (var build in builds)
        {
            var inCart = current.Where(x => x.ConfigurationId == build.Id).Sum(x => x.Quantity);
            var remaining = Math.Max(0, 100 - inCart);
            var parts = new List<CartConfigurationPart>();
            string? reason = remaining == 0 ? "Krepšelyje jau yra 100 šių komplektacijų." : null;
            foreach (var group in rows.Where(x => x.ConfigurationId == build.Id).GroupBy(x => x.PartId))
            {
                var part = group.First();
                var required = group.Sum(x => x.Quantity);
                var name = (part.Manufacturer + " " + part.Model).Trim();
                parts.Add(new(name, required));
                if (group.Any(x => x.Quantity <= 0))
                {
                    reason = "Neteisingas dalies kiekis.";
                    break;
                }
                var free = Math.Max(0, part.Stock - reserved.GetValueOrDefault(part.PartId));
                remaining = Math.Min(remaining, free / required);
                if (free < required)
                    reason ??= $"Nepakanka „{name}“. Reikia {required} vnt., liko {free} vnt.";
            }
            if (parts.Count == 0) reason = "Komplektacijoje nėra dalių.";
            var quote = await GetCartConfigurationAsync(build.Id, 1, token);
            decimal? price = quote == null ? null : quote.ProductSum - quote.Discount;
            if (price is null or <= 0) reason ??= "Komplektacija šiuo metu neparduodama.";
            result.Add(new(build.Id, build.Name, parts, price, inCart, reason == null ? remaining : 0, reason));
        }
        return result;
    }
}
