using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "Administratorius")]
public sealed class AdminAccountsController(MySqlDataSource dataSource) : ControllerBase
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
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT a.Id, a.Slapyvardis, a.Vardas, a.Pavarde, a.El_Pastas,
                   a.Role, a.Uzblokuota, a.Registracijos_data,
                   a.Paskutinio_prisijungimo_data,
                   b.Priezastis, b.Pradzios_data, b.Pabaigos_data
            FROM Paskyra a
            LEFT JOIN Blokavimas b ON b.Id = (
                SELECT latest.Id
                FROM Blokavimas latest
                WHERE latest.FK_Paskyra = a.Id
                ORDER BY latest.Id DESC
                LIMIT 1
            )
            ORDER BY a.Id
            """,
            connection);

        var accounts = new List<AdminAccountResponse>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            DateTimeOffset? blockEnd = reader.IsDBNull(11)
                ? null
                : ReadDateTimeOffset(reader, 11);
            accounts.Add(new AdminAccountResponse(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetBoolean(6),
                ReadDateTimeOffset(reader, 7),
                reader.IsDBNull(8) ? null : ReadDateTimeOffset(reader, 8),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.IsDBNull(10) ? null : ReadDateTimeOffset(reader, 10),
                blockEnd?.UtcDateTime == PermanentBlockEnd ? null : blockEnd));
        }

        return accounts;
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
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        bool isBlocked;
        await using (var accountCommand = new MySqlCommand(
            "SELECT Uzblokuota FROM Paskyra WHERE Id = @accountId FOR UPDATE",
            connection,
            transaction))
        {
            accountCommand.Parameters.AddWithValue("@accountId", accountId);
            var value = await accountCommand.ExecuteScalarAsync(cancellationToken);
            if (value is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return AccountMutationResult.NotFound;
            }

            isBlocked = Convert.ToBoolean(value);
        }

        if (isBlocked)
        {
            await transaction.RollbackAsync(cancellationToken);
            return AccountMutationResult.AlreadyBlocked;
        }

        await using (var updateCommand = new MySqlCommand(
            "UPDATE Paskyra SET Uzblokuota = 1 WHERE Id = @accountId",
            connection,
            transaction))
        {
            updateCommand.Parameters.AddWithValue("@accountId", accountId);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var insertCommand = new MySqlCommand(
            """
            INSERT INTO Blokavimas
                (Pradzios_data, Pabaigos_data, Priezastis, FK_Paskyra)
            VALUES
                (@startDate, @endDate, @reason, @accountId)
            """,
            connection,
            transaction))
        {
            insertCommand.Parameters.AddWithValue("@startDate", now);
            insertCommand.Parameters.AddWithValue("@endDate", endDate);
            insertCommand.Parameters.AddWithValue("@reason", request.Reason.Trim());
            insertCommand.Parameters.AddWithValue("@accountId", accountId);
            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }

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
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        bool isBlocked;
        await using (var accountCommand = new MySqlCommand(
            "SELECT Uzblokuota FROM Paskyra WHERE Id = @accountId FOR UPDATE",
            connection,
            transaction))
        {
            accountCommand.Parameters.AddWithValue("@accountId", accountId);
            var value = await accountCommand.ExecuteScalarAsync(cancellationToken);
            if (value is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return AccountMutationResult.NotFound;
            }

            isBlocked = Convert.ToBoolean(value);
        }

        if (!isBlocked)
        {
            await transaction.RollbackAsync(cancellationToken);
            return AccountMutationResult.NotBlocked;
        }

        await using (var updateAccountCommand = new MySqlCommand(
            "UPDATE Paskyra SET Uzblokuota = 0 WHERE Id = @accountId",
            connection,
            transaction))
        {
            updateAccountCommand.Parameters.AddWithValue("@accountId", accountId);
            await updateAccountCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var endBlockCommand = new MySqlCommand(
            """
            UPDATE Blokavimas
            SET Pabaigos_data = @endDate
            WHERE FK_Paskyra = @accountId AND Pabaigos_data > @endDate
            ORDER BY Id DESC
            LIMIT 1
            """,
            connection,
            transaction))
        {
            endBlockCommand.Parameters.AddWithValue("@endDate", now);
            endBlockCommand.Parameters.AddWithValue("@accountId", accountId);
            await endBlockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return AccountMutationResult.Success;
    }

    private static DateTimeOffset ReadDateTimeOffset(
        MySqlDataReader reader,
        int ordinal)
    {
        var value = DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);
        return new DateTimeOffset(value);
    }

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
