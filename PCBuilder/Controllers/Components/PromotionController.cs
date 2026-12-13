using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public record DiscountRequest(
    DateTime StartDate,
    DateTime EndDate,
    [Range(0.01, 100)] double Percent);

[ApiController]
[Route("/api/discount")]
[Authorize(Roles = "Pardavėjas")]
public class PartDiscountController(PcBuilderContext db) : ControllerBase
{
    private int SellerAccountId => int.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        CultureInfo.InvariantCulture);

    [HttpGet("part/{partId:int}")]
    public async Task<IActionResult> GetForPart(int partId)
    {
        var accountId = SellerAccountId;
        var owns = await db.ComputerParts
            .AnyAsync(c => c.Id == partId && c.AccountId == accountId);

        if (!owns)
        {
            return NotFound("Kompiuterio dalis nerasta");
        }

        var today = DateTime.Today;
        var items = await db.Promotions.AsNoTracking()
            .Where(p => p.ComputerPartId == partId)
            .OrderByDescending(p => p.StartDate)
            .Select(p => new
            {
                p.Id,
                p.StartDate,
                p.EndDate,
                p.Percent,
                Active = p.StartDate <= today && p.EndDate >= today
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost("part/{partId:int}")]
    public async Task<IActionResult> Add(int partId, [FromBody] DiscountRequest req)
    {
        var error = Validate(req);
        if (error != null)
        {
            return BadRequest(error);
        }

        var accountId = SellerAccountId;
        var owns = await db.ComputerParts
            .AnyAsync(c => c.Id == partId && c.AccountId == accountId);

        if (!owns)
        {
            return NotFound("Kompiuterio dalis nerasta");
        }

        var start = req.StartDate.Date;
        var end = req.EndDate.Date;

        if (await Overlaps(partId, start, end, null))
        {
            return Conflict("Šiuo laikotarpiu jau yra kita akcija");
        }

        var promo = new Promotion
        {
            ComputerPartId = partId,
            StartDate = start,
            EndDate = end,
            Percent = req.Percent
        };

        db.Promotions.Add(promo);
        await db.SaveChangesAsync();

        return Ok(new { message = "Akcija pridėta", id = promo.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] DiscountRequest req)
    {
        var error = Validate(req);
        if (error != null)
        {
            return BadRequest(error);
        }

        var promo = await FindOwned(id);
        if (promo == null)
        {
            return NotFound("Akcija nerasta");
        }

        var start = req.StartDate.Date;
        var end = req.EndDate.Date;

        if (await Overlaps(promo.ComputerPartId, start, end, id))
        {
            return Conflict("Šiuo laikotarpiu jau yra kita akcija");
        }

        promo.StartDate = start;
        promo.EndDate = end;
        promo.Percent = req.Percent;

        await db.SaveChangesAsync();

        return Ok(new { message = "Akcija atnaujinta", id = promo.Id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(int id)
    {
        var promo = await FindOwned(id);
        if (promo == null)
        {
            return NotFound("Akcija nerasta");
        }

        db.Promotions.Remove(promo);
        await db.SaveChangesAsync();

        return Ok(new { message = "Akcija ištrinta" });
    }

    // Tracked promotion, only if it belongs to one of the seller's parts.
    private Task<Promotion?> FindOwned(int id)
    {
        var accountId = SellerAccountId;
        return db.Promotions.FirstOrDefaultAsync(p =>
            p.Id == id &&
            db.ComputerParts.Any(c => c.Id == p.ComputerPartId && c.AccountId == accountId));
    }

    private Task<bool> Overlaps(int partId, DateTime start, DateTime end, int? ignoreId) =>
        db.Promotions.AnyAsync(p =>
            p.ComputerPartId == partId &&
            p.Id != ignoreId &&
            p.StartDate <= end &&
            p.EndDate >= start);

    private static string? Validate(DiscountRequest req)
    {
        if (req.EndDate.Date < req.StartDate.Date)
        {
            return "Pabaigos data negali būti ankstesnė už pradžios datą";
        }

        return null;
    }
}