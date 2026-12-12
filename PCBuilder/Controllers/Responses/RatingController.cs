using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

internal static class RatingController
{
    internal static async Task UpdateInternalRating(PcBuilderContext db, int partId)
    {
        var part = await db.ComputerParts.SingleAsync(p => p.Id == partId);
        var average = await db.Reviews
            .Where(r => r.ComputerPartId == partId &&
                (r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited))
            .AverageAsync(r => (double?)r.Rating);
        part.Rating = (float)(average ?? 0);
    }
}
