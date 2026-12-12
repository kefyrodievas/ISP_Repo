using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/reviews/part/{partId:int}")]
public sealed class ReviewsController(PcBuilderContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetReviews(int partId)
    {
        var part = await db.ComputerParts.AsNoTracking()
            .Where(p => p.Id == partId)
            .Select(p => new { p.Id, p.Name, p.Rating })
            .SingleOrDefaultAsync();
        if (part is null) return NotFound(new { message = "Prekė nerasta." });

        var buyer = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId) &&
            User.IsInRole("Pirkėjas");
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.ComputerPartId == partId &&
                (r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited))
            .OrderByDescending(r => r.PublishedAt).ThenByDescending(r => r.Id)
            .Select(r => new {
                r.Id, r.Text, r.Rating, r.PublishedAt, r.EditedAt,
                Author = r.Account.Username,
                CanManage = buyer && r.AccountId == accountId
            }).ToListAsync();
        return Ok(new { part.Id, part.Name, part.Rating, canCreate = buyer, reviews });
    }
}
