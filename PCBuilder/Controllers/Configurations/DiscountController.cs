using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public class DiscountController(PcBuilderContext db) : ControllerBase
{
    public async Task<double> GetNewestComputerPartDiscount(ComputerPart part)
    {
        return await db.Promotions.AsNoTracking()
            .Where(p => p.ComputerPartId == part.Id)
            .Where(p => p.EndDate > DateTime.Now)
            .OrderByDescending(p => p.StartDate)
            .Select(p => p.Percent)
            .FirstOrDefaultAsync();
    }
}