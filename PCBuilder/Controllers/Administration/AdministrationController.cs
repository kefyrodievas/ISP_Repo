using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using MySqlConnector;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[Authorize(Roles = "Administratorius")]
[Route("/api/administration")]
public sealed class AdministrationController(
    PcBuilderContext db,
    ILogger<AdministrationController> logger) : ControllerBase, IActionFilter, IExceptionFilter
{

    private ObjectResult Error(int status, string message) =>
        StatusCode(status, new { message });

    [NonAction]
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = Error(400, "Neteisingi užklausos duomenys");
        }
    }

    [NonAction]
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    [NonAction]
    public void OnException(ExceptionContext context)
    {
        // EF wraps connection failures, so the MySQL error may be an inner exception.
        for (Exception? error = context.Exception; error != null; error = error.InnerException)
        {
            if (error is not MySqlException)
            {
                continue;
            }

            logger.LogError(context.Exception, "Database error");

            context.Result = new ObjectResult(new { message = "Duomenų bazės klaida. Patikrinkite, ar duomenų bazė veikia." })
            {
                StatusCode = 503
            };
            context.ExceptionHandled = true;
            return;
        }
    }
    private const int MaxReasonLength = 200;
    private const string ReleaseExpiredSql =
        """
        UPDATE Paskyra p
        SET p.Uzblokuota = 0
        WHERE p.Uzblokuota = 1
          AND NOT EXISTS (
              SELECT 1 FROM Blokavimas b
              WHERE b.FK_Paskyra = p.Id
                AND b.Pradzios_data <= @now
                AND b.Pabaigos_data > @now)
        """;

    [HttpGet("accounts")]
    public async Task<IActionResult> GetAccounts([FromQuery] string? search)
    {
        await ReleaseExpiredBlocks();
        var query = db.Accounts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var phrase = search.Trim();
            query = query.Where(a =>
                a.Username.Contains(phrase) ||
                (a.FirstName + " " + a.LastName).Contains(phrase) ||
                a.Email.Contains(phrase));
        }

        var now = DateTime.Now;

        var accounts = await query
            .OrderBy(a => a.Username)
            .Select(a => new
            {
                a.Id,
                a.Username,
                a.FirstName,
                a.LastName,
                a.Email,
                a.Role,
                a.RegisteredAt,
                a.IsBlocked,
                BlockedUntil = a.Blocks
                    .Where(b => a.IsBlocked && b.StartDate <= now && b.EndDate > now)
                    .Max(b => (DateTime?)b.EndDate)
            })
            .ToListAsync();

        return Ok(accounts);
    }

    [HttpPost("accounts/{id:int}/block")]
    public async Task<IActionResult> BlockAccount(int id, [FromBody] AccountBlockRequest request)
    {
        var reason = request.Reason?.Trim();
        var now = DateTime.Now;

        if (string.IsNullOrEmpty(reason))
        {
            return Error(400, "Nurodykite blokavimo priežastį");
        }

        if (reason.Length > MaxReasonLength)
        {
            return Error(400, $"Priežastis negali būti ilgesnė nei {MaxReasonLength} simbolių");
        }

        if (request.EndDate == null || request.EndDate <= now)
        {
            return Error(400, "Blokavimo pabaigos data turi būti ateityje");
        }

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString(CultureInfo.InvariantCulture))
        {
            return Error(400, "Negalite užblokuoti savo paskyros");
        }

        await ReleaseExpiredBlocks();
        var account = await db.Accounts.FindAsync(id);

        if (account == null)
        {
            return Error(404, "Paskyra nerasta");
        }

        if (account.IsBlocked)
        {
            return Error(409, "Paskyra jau užblokuota");
        }

        account.IsBlocked = true;
        db.AccountBlocks.Add(new AccountBlock
        {
            StartDate = now,
            EndDate = request.EndDate.Value,
            Reason = reason,
            AccountId = id
        });
        await db.SaveChangesAsync();

        if (request.Notify)
        {
            SimulateNotification(
                account.Email,
                $"jūsų paskyra užblokuota iki {request.EndDate.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}. Priežastis: {reason}");
        }

        return Ok(new { message = "Būsena pakeista" });
    }

    [HttpPost("accounts/{id:int}/activate")]
    public async Task<IActionResult> ActivateAccount(int id, [FromBody] AccountActivateRequest request)
    {
        await ReleaseExpiredBlocks();
        var account = await db.Accounts.FindAsync(id);

        if (account == null)
        {
            return Error(404, "Paskyra nerasta");
        }

        if (!account.IsBlocked)
        {
            return Error(409, "Paskyra jau aktyvi");
        }

        var now = DateTime.Now;
        var activeBlocks = await db.AccountBlocks
            .Where(b => b.AccountId == id && b.EndDate > now)
            .ToListAsync();

        foreach (var block in activeBlocks)
        {
            block.EndDate = now;
        }

        account.IsBlocked = false;
        await db.SaveChangesAsync();

        if (request.Notify)
        {
            SimulateNotification(account.Email, "jūsų paskyra vėl aktyvi");
        }

        return Ok(new { message = "Būsena pakeista" });
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> GetReviews()
    {
        var reviews = await db.Reviews.AsNoTracking()
            .OrderByDescending(r => r.PublishedAt)
            .Select(r => new
            {
                r.Id,
                Part = r.ComputerPart.Name,
                Author = r.Account.Username,
                r.Rating,
                r.Text,
                r.PublishedAt,
                r.Status
            })
            .ToListAsync();

        return Ok(reviews);
    }

    [HttpPost("reviews/{id:int}/hide")]
    public async Task<IActionResult> HideReview(int id, [FromBody] ReviewHideRequest request)
    {
        var reason = request.Reason?.Trim();

        if (reason?.Length > MaxReasonLength)
        {
            return Error(400, $"Priežastis negali būti ilgesnė nei {MaxReasonLength} simbolių");
        }

        var review = await FindReview(id);

        if (review == null)
        {
            return Error(404, "Atsiliepimas nerastas");
        }

        if (review.Status != ReviewStatus.Active && review.Status != ReviewStatus.Edited)
        {
            return Error(409, "Atsiliepimas jau paslėptas");
        }

        review.Status = ReviewStatus.HiddenByAdmin;
        await RecalculateRating(review);
        await db.SaveChangesAsync();

        // 6: Išsiųsti pranešimą komentaro autoriui
        SimulateNotification(
            review.Account.Email,
            $"jūsų komentaras apie „{review.ComputerPart.Name}“ paslėptas. Priežastis: " +
            (string.IsNullOrEmpty(reason) ? "nenurodyta" : reason));

        return Ok(new { message = "Komentaras paslėptas" });
    }

    // Uzblokuota is derived: blocks that have ended no longer keep the account blocked.
    private Task ReleaseExpiredBlocks() =>
        db.Database.ExecuteSqlRawAsync(
            ReleaseExpiredSql,
            new MySqlParameter("@now", DateTime.Now));

    private Task<Review?> FindReview(int id) =>
        db.Reviews
            .Include(r => r.Account)
            .Include(r => r.ComputerPart)
            .FirstOrDefaultAsync(r => r.Id == id);

    private async Task RecalculateRating(Review removed)
    {
        var average = await db.Reviews
            .Where(r => r.ComputerPartId == removed.ComputerPartId && r.Id != removed.Id)
            .Where(r => r.Status == ReviewStatus.Active || r.Status == ReviewStatus.Edited)
            .AverageAsync(r => (double?)r.Rating);

        removed.ComputerPart.Rating = (float)(average ?? 0);
    }

    // Notifications are simulated: the message is written to the log instead of being emailed.
    private void SimulateNotification(string email, string message) =>
        logger.LogInformation("Pranešimas {Email}: {Message}", email, message);
}
