using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public sealed class ReviewCreateController(PcBuilderContext db, RatingController ratings)
    : ReviewWriteControllerBase(db, ratings)
{
    [HttpPost]
    public async Task<IActionResult> Create(int partId, [FromBody] ReviewInput input)
    {
        if (BuyerId <= 0) return Unauthorized();
        if (input.ValidationError() is string error) return BadRequest(new { message = error });
        if (!await Db.ComputerParts.AnyAsync(p => p.Id == partId))
            return NotFound(new { message = "Prekė nerasta." });

        Db.Reviews.Add(new Review {
            ComputerPartId = partId, AccountId = BuyerId, Text = input.NormalizedText,
            Rating = input.Rating, PublishedAt = DateTime.UtcNow, Status = ReviewStatus.Active
        });
        return await SaveReview(partId, "Atsiliepimas paskelbtas.");
    }
}
