using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "Administratorius")]
public sealed class AdminAccountsController(PcBuilderContext db) : ControllerBase
{
    private static readonly DateTime PermanentBlockEnd =
        new(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);

    [HttpGet]
    [EndpointSummary("List database accounts for administrators")]
    [ProducesResponseType<IReadOnlyList<AdminAccountResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminAccountResponse>>> GetAccounts(
        CancellationToken cancellationToken)
    {
        return Ok(await GetAccountsAsync(cancellationToken));
    }

    [HttpPost("{accountId:int}/block")]
    [EndpointSummary("Block an account and record the reason")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BlockAccount(
        int accountId,
        BlockAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await BlockAccountAsync(
            accountId,
            adminAccountId,
            request,
            cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{accountId:int}/activate")]
    [EndpointSummary("Activate a blocked account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActivateAccount(
        int accountId,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await ActivateAccountAsync(
            accountId,
            adminAccountId,
            cancellationToken);
        return ToActionResult(result);
    }

    private bool TryGetAdminAccountId(out int accountId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out accountId);
    }

    private async Task<IReadOnlyList<AdminAccountResponse>> GetAccountsAsync(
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


    private async Task<AccountMutationResult> BlockAccountAsync(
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


    private async Task<AccountMutationResult> ActivateAccountAsync(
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


    private IActionResult ToActionResult(AccountMutationResult result)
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
}
