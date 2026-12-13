using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;
 
namespace PCBuilder.Controllers;
 
[ApiController]
[Route("/api/report")]
[Authorize(Roles = "Pardavėjas")]
public class ReportController(PcBuilderContext db) : ControllerBase
{
    private const int MaxRangeDays = 366;
 
    private int SellerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);
 
    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        if (from == null || to == null)
        {
            return BadRequest("Nurodykite laikotarpio pradžią ir pabaigą");
        }
 
        var start = from.Value.Date;
        var end = to.Value.Date;
 
        if (end < start)
        {
            return BadRequest("Pabaigos data negali būti ankstesnė už pradžios datą");
        }
 
        if ((end - start).TotalDays > MaxRangeDays)
        {
            return BadRequest($"Laikotarpis negali būti ilgesnis nei {MaxRangeDays} dienos");
        }
 
        // The end date is inclusive: use the start of the next day as an exclusive bound.
        var endExclusive = end.AddDays(1);
        var accountId = SellerAccountId;
 
        // Paid orders only, bounded by payment date, seller's own parts only.
        // If you have a cancelled/refunded status, also add e.g. && op.Order.Status != "Atšauktas"
        var lines = await db.OrderParts.AsNoTracking()
            .Where(op => op.Part.AccountId == accountId
                         && op.Order.PaidAt != null
                         && op.Order.PaidAt >= start
                         && op.Order.PaidAt < endExclusive)
            .Select(op => new
            {
                op.OrderId,
                Paid = (DateTime)op.Order.PaidAt!,
                Ordered = op.Order.CreatedAt,
                op.PartId,
                op.Part.Name,
                op.Part.Category,
                op.Quantity,
                op.Order.ProductSum
            })
            .ToListAsync();
 
        // Price history and promotions for the parts involved, resolved in memory.
        var partIds = lines.Select(l => l.PartId).Distinct().ToList();
 
        var priceRows = await db.Prices.AsNoTracking()
            .Where(k => partIds.Contains(k.ComputerPartId))
            .Select(k => new { k.Id, k.ComputerPartId, k.SetAt, k.Amount })
            .ToListAsync();
 
        var promoRows = await db.Promotions.AsNoTracking()
            .Where(a => partIds.Contains(a.ComputerPartId))
            .Select(a => new { a.ComputerPartId, a.StartDate, a.EndDate, a.Percent })
            .ToListAsync();
 
        var pricesByPart = priceRows
            .GroupBy(k => k.ComputerPartId)
            .ToDictionary(g => g.Key, g => g.OrderBy(k => k.SetAt).ThenBy(k => k.Id).ToList());
        var promosByPart = promoRows.ToLookup(a => a.ComputerPartId);
 
        // Price the customer saw when the order was placed.
        double UnitPriceAt(int partId, DateTime when)
        {
            if (!pricesByPart.TryGetValue(partId, out var history))
            {
                return 0;
            }
 
            var price = history.LastOrDefault(k => k.SetAt <= when) ?? history[0];
            var day = when.Date;
            var percent = promosByPart[partId]
                .Where(a => a.StartDate.Date <= day && a.EndDate.Date >= day)
                .Select(a => a.Percent)
                .DefaultIfEmpty(0)
                .Max();
 
            return Math.Round(price.Amount * (1 - percent / 100), 2);
        }
 
        var sold = lines
            .Select(l => new
            {
                l.OrderId,
                Day = l.Paid.Date,
                l.PartId,
                l.Name,
                l.Category,
                l.Quantity,
                l.ProductSum,
                Total = l.Quantity * UnitPriceAt(l.PartId, l.Ordered)
            })
            .ToList();
 
        var byDay = sold.ToLookup(l => l.Day);
 
        var daily = Enumerable.Range(0, (end - start).Days + 1)
            .Select(n =>
            {
                var day = start.AddDays(n);
                var dayLines = byDay[day].ToList();
                return new
                {
                    Date = day,
                    Orders = dayLines.Select(l => l.OrderId).Distinct().Count(),
                    Units = dayLines.Sum(l => l.Quantity),
                    Revenue = Math.Round(dayLines.Sum(l => l.Total), 2)
                };
            })
            .ToList();
 
        var parts = sold
            .GroupBy(l => new { l.PartId, l.Name, l.Category })
            .Select(g =>
            {
                var units = g.Sum(l => l.Quantity);
                var revenue = Math.Round(g.Sum(l => l.Total), 2);
                return new
                {
                    g.Key.PartId,
                    g.Key.Name,
                    g.Key.Category,
                    Units = units,
                    AveragePrice = units == 0 ? 0 : Math.Round(revenue / units, 2),
                    Revenue = revenue
                };
            })
            .OrderByDescending(p => p.Revenue)
            .ThenBy(p => p.Name)
            .Take(50)
            .ToList();
 
        var categories = sold
            .GroupBy(l => l.Category)
            .Select(g => new
            {
                Category = g.Key,
                Units = g.Sum(l => l.Quantity),
                Revenue = Math.Round(g.Sum(l => l.Total), 2)
            })
            .OrderByDescending(c => c.Revenue)
            .ToList();
 
        var orderCount = sold.Select(l => l.OrderId).Distinct().Count();
        var revenue = Math.Round(sold.Sum(l => l.Total), 2);
 
        // Compare reconstructed totals with the recorded order sum, but only for orders
        // that contain nothing except this seller's parts (otherwise the sums can't match).
        var orderIds = sold.Select(l => l.OrderId).Distinct().ToList();
 
        var foreignParts = await db.OrderParts.AsNoTracking()
            .Where(op => orderIds.Contains(op.OrderId) && op.Part.AccountId != accountId)
            .Select(op => op.OrderId)
            .Distinct()
            .ToListAsync();
 
        var withConfigurations = await db.OrderConfigurations.AsNoTracking()
            .Where(oc => orderIds.Contains(oc.OrderId))
            .Select(oc => oc.OrderId)
            .Distinct()
            .ToListAsync();
 
        var excluded = foreignParts.Concat(withConfigurations).ToHashSet();
 
        var comparable = sold
            .Where(l => !excluded.Contains(l.OrderId))
            .GroupBy(l => l.OrderId)
            .Select(g => new
            {
                Calculated = g.Sum(l => l.Total),
                Recorded = g.First().ProductSum
            })
            .ToList();
 
        var priceCheck = new
        {
            Compared = comparable.Count,
            Matching = comparable.Count(o => Math.Abs(o.Calculated - o.Recorded) < 0.02)
        };
 
        return Ok(new
        {
            From = start,
            To = end,
            Summary = new
            {
                Orders = orderCount,
                Units = sold.Sum(l => l.Quantity),
                Revenue = revenue,
                AverageOrder = orderCount == 0 ? 0 : Math.Round(revenue / orderCount, 2)
            },
            PriceCheck = priceCheck,
            Daily = daily,
            Parts = parts,
            Categories = categories
        });
    }
}
 