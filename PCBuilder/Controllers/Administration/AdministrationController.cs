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
    RatingController ratings,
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

    private static readonly DateTime PermanentBlockEnd =
        new(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);

    [HttpGet("/api/admin/accounts")]
    [EndpointSummary("List database accounts for administrators")]
    [ProducesResponseType<IReadOnlyList<AdminAccountResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminAccountResponse>>> GetAdminAccounts(
        CancellationToken cancellationToken)
    {
        return Ok(await GetAdminAccountsAsync(cancellationToken));
    }

    [HttpPost("/api/admin/accounts/{accountId:int}/block")]
    [EndpointSummary("Block an account and record the reason")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BlockAdminAccount(
        int accountId,
        [FromBody] BlockAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await BlockAdminAccountAsync(
            accountId,
            adminAccountId,
            request,
            cancellationToken);
        return ToAdminActionResult(result);
    }

    [HttpPost("/api/admin/accounts/{accountId:int}/activate")]
    [EndpointSummary("Activate a blocked account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActivateAdminAccount(
        int accountId,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await ActivateAdminAccountAsync(
            accountId,
            adminAccountId,
            cancellationToken);
        return ToAdminActionResult(result);
    }

    private bool TryGetAdminAccountId(out int accountId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out accountId);
    }

    private async Task<IReadOnlyList<AdminAccountResponse>> GetAdminAccountsAsync(
        CancellationToken cancellationToken)
    {
        var accounts = await db.Accounts
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
        var blocks = await db.AccountBlocks
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var latestBlockByAccount = new Dictionary<int, AccountBlock>();
        foreach (var block in blocks)
        {
            latestBlockByAccount.TryAdd(block.AccountId, block);
        }

        return accounts.Select(account =>
        {
            latestBlockByAccount.TryGetValue(account.Id, out var block);
            var blockEnd = block is null ? (DateTimeOffset?)null : ToDateTimeOffset(block.EndDate);
            return new AdminAccountResponse(
                account.Id,
                account.Username,
                account.FirstName,
                account.LastName,
                account.Email,
                account.Role,
                account.IsBlocked,
                ToDateTimeOffset(account.RegisteredAt),
                account.LastLoginAt is null ? (DateTimeOffset?)null : ToDateTimeOffset(account.LastLoginAt.Value),
                block?.Reason,
                block is null ? null : ToDateTimeOffset(block.StartDate),
                blockEnd?.UtcDateTime == PermanentBlockEnd ? null : blockEnd);
        }).ToList();
    }

    private async Task<AccountMutationResult> BlockAdminAccountAsync(
        int accountId,
        int adminAccountId,
        BlockAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (accountId == adminAccountId)
        {
            return AccountMutationResult.CannotChangeOwnStatus;
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return AccountMutationResult.InvalidReason;
        }

        var now = DateTime.UtcNow;
        if (request.EndDate is { } requestedEndDate &&
            requestedEndDate.UtcDateTime <= now)
        {
            return AccountMutationResult.InvalidEndDate;
        }

        var endDate = request.EndDate?.UtcDateTime ?? PermanentBlockEnd;
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var account = await db.Accounts.SingleOrDefaultAsync(
            x => x.Id == accountId,
            cancellationToken);
        if (account is null)
        {
            return AccountMutationResult.NotFound;
        }

        if (account.IsBlocked)
        {
            return AccountMutationResult.AlreadyBlocked;
        }

        account.IsBlocked = true;
        db.AccountBlocks.Add(new AccountBlock
        {
            StartDate = now,
            EndDate = endDate,
            Reason = request.Reason.Trim(),
            AccountId = accountId
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AccountMutationResult.Success;
    }

    private async Task<AccountMutationResult> ActivateAdminAccountAsync(
        int accountId,
        int adminAccountId,
        CancellationToken cancellationToken)
    {
        if (accountId == adminAccountId)
        {
            return AccountMutationResult.CannotChangeOwnStatus;
        }

        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var account = await db.Accounts.SingleOrDefaultAsync(
            x => x.Id == accountId,
            cancellationToken);
        if (account is null)
        {
            return AccountMutationResult.NotFound;
        }

        if (!account.IsBlocked)
        {
            return AccountMutationResult.NotBlocked;
        }

        account.IsBlocked = false;
        var latestBlock = await db.AccountBlocks
            .Where(x => x.AccountId == accountId)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestBlock is not null && latestBlock.EndDate > now)
        {
            latestBlock.EndDate = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AccountMutationResult.Success;
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private IActionResult ToAdminActionResult(AccountMutationResult result)
    {
        return result switch
        {
            AccountMutationResult.Success => NoContent(),
            AccountMutationResult.NotFound => NotFound(new ProblemDetails
            {
                Title = "Paskyra nerasta"
            }),
            AccountMutationResult.InvalidEndDate => BadRequest(new ProblemDetails
            {
                Title = "Netinkami blokavimo duomenys",
                Detail = "Blokavimo pabaigos data turi būti ateityje."
            }),
            AccountMutationResult.InvalidReason => BadRequest(new ProblemDetails
            {
                Title = "Nenurodyta blokavimo priežastis",
                Detail = "Blokavimo priežastis privaloma."
            }),
            AccountMutationResult.AlreadyBlocked => Conflict(new ProblemDetails
            {
                Title = "Paskyra jau užblokuota"
            }),
            AccountMutationResult.NotBlocked => Conflict(new ProblemDetails
            {
                Title = "Paskyra nėra užblokuota"
            }),
            AccountMutationResult.CannotChangeOwnStatus => Conflict(new ProblemDetails
            {
                Title = "Negalima keisti savo paskyros būsenos"
            }),
            _ => throw new InvalidOperationException("Unknown account status result.")
        };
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
        await ratings.SaveChangesWithRatingAsync(review.ComputerPartId);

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

    // Notifications are simulated: the message is written to the log instead of being emailed.
    private void SimulateNotification(string email, string message) =>
        logger.LogInformation("Pranešimas {Email}: {Message}", email, message);
}
