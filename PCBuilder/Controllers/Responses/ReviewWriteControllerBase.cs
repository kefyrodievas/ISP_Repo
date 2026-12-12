using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Authorize(Roles = "Pirkėjas")]
[Route("api/reviews/part/{partId:int}")]
public abstract class ReviewWriteControllerBase(PcBuilderContext context) : ControllerBase
{
    protected PcBuilderContext Db => context;
    protected int BuyerId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    protected Task<Review?> OwnReview(int partId, int reviewId) =>
        Db.Reviews.SingleOrDefaultAsync(r => r.Id == reviewId && r.ComputerPartId == partId &&
            r.AccountId == BuyerId && (r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited));

    protected async Task<IActionResult> SaveReview(int partId, string message)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync();
        await Db.SaveChangesAsync();
        await RatingController.UpdateInternalRating(Db, partId);
        await Db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { message });
    }
}
