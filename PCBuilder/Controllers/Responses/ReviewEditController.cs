using Microsoft.AspNetCore.Mvc;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public sealed class ReviewEditController(PcBuilderContext db, RatingController ratings)
    : ReviewWriteControllerBase(db, ratings)
{
    [HttpPut("{reviewId:int}")]
    public async Task<IActionResult> Edit(int partId, int reviewId, [FromBody] ReviewInput input)
    {
        if (BuyerId <= 0) return Unauthorized();
        var review = await OwnReview(partId, reviewId);
        if (review is null) return NotFound(new { message = "Atsiliepimas nerastas arba neturite teisių." });
        if (input.ValidationError() is string error) return BadRequest(new { message = error });
        review.Text = input.NormalizedText;
        review.Rating = input.Rating;
        review.Status = ReviewStatus.Edited;
        review.EditedAt = DateTime.UtcNow;
        return await SaveReview(partId, "Pakeitimai išsaugoti.");
    }
}
