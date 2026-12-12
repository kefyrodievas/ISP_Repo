using Microsoft.AspNetCore.Mvc;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

public sealed class ReviewDeleteController(PcBuilderContext db, RatingController ratings)
    : ReviewWriteControllerBase(db, ratings)
{
    [HttpDelete("{reviewId:int}")]
    public async Task<IActionResult> Delete(int partId, int reviewId)
    {
        if (BuyerId <= 0) return Unauthorized();
        var review = await OwnReview(partId, reviewId);
        if (review is null) return NotFound(new { message = "Atsiliepimas nerastas arba neturite teisių." });
        review.Status = ReviewStatus.DeletedByUser;
        review.EditedAt = DateTime.UtcNow;
        return await SaveReview(partId, "Atsiliepimas pašalintas.");
    }
}
