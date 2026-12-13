using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public class PriceController(PcBuilderContext db) : ControllerBase
{
    public async Task<double> GetNewestComputerPartPrice(ComputerPart part) {
        var now = DateTime.UtcNow;
        var prices = db.Prices.AsNoTracking()
            .Where(p => p.ComputerPartId == part.Id)
            .OrderByDescending(p => p.SetAt)
            .ThenByDescending(p => p.Id);
        return await prices.Where(p => p.SetAt <= now)
            .Select(p => (double?)p.Amount)
            .FirstOrDefaultAsync() ?? await prices.Select(p => p.Amount).FirstOrDefaultAsync();
    }
}