using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public class DiscountController(PcBuilderContext db) : ControllerBase
{
    public async Task<double> GetNewestComputerPartDiscount(ComputerPart part)
    {
        var now = DateTime.UtcNow;
        return await db.Promotions.AsNoTracking()
            .Where(p => p.ComputerPartId == part.Id)
            .Where(p => p.StartDate <= now && p.EndDate >= now)
            .OrderByDescending(p => p.StartDate)
            .ThenByDescending(p => p.Id)
            .Select(p => p.Percent)
            .FirstOrDefaultAsync();
    }
}