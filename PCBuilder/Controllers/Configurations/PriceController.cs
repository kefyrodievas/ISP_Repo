using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public class PriceController(PcBuilderContext db) : ControllerBase
{
    public async Task<double> GetNewestComputerPartPrice(ComputerPart part) {
        return await db.Prices.AsNoTracking()
            .Where(p => p.ComputerPartId == part.Id)
            .OrderBy(p => p.SetAt)
            .Select(p => p.Amount)
            .FirstOrDefaultAsync();
    }
}