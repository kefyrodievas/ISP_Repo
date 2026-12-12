using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[NonController]
public sealed class RatingController(PcBuilderContext db, ExternalReviewsApi externalReviews)
{
    public Task<ReviewInsights> GetInsightsAsync(string manufacturer, string model) =>
        externalReviews.GetInsightsAsync(manufacturer, model);

    public static RatingSummary Calculate(IEnumerable<int> ratings, ExternalRating external)
    {
        var values = ratings.Where(r => r is >= 1 and <= 5).ToArray();
        var sum = values.Sum(r => (decimal)r);
        var total = (long)values.Length + external.Count;
        var average = total == 0 ? 0m : (sum + external.Average * external.Count) / total;
        return new RatingSummary(Math.Round(average, 6, MidpointRounding.AwayFromZero),
            values.Length, sum, external);
    }

    public async Task<RatingSummary> RefreshAsync(int partId, string manufacturer, string model)
    {
        var external = await externalReviews.GetAsync(manufacturer, model);
        return await UpdateAsync(partId, external);
    }

    public async Task SaveChangesWithRatingAsync(int partId)
    {
        var part = await db.ComputerParts.AsNoTracking().Where(p => p.Id == partId)
            .Select(p => new { p.Manufacturer, p.Model }).SingleAsync();
        var external = await externalReviews.GetAsync(part.Manufacturer, part.Model);
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.SaveChangesAsync();
        await UpdateAsync(partId, external);
        await transaction.CommitAsync();
    }

    private async Task<RatingSummary> UpdateAsync(int partId, ExternalRating external)
    {
        var part = await db.ComputerParts.SingleAsync(p => p.Id == partId);
        var ratings = await db.Reviews.AsNoTracking()
            .Where(r => r.ComputerPartId == partId &&
                (r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited))
            .Select(r => r.Rating).ToListAsync();
        var summary = Calculate(ratings, external);
        var rating = (float)summary.Average;
        if (part.Rating != rating)
        {
            part.Rating = rating;
            await db.SaveChangesAsync();
        }
        return summary;
    }
}
