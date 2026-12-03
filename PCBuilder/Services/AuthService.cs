using System.Globalization;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed class AuthService(MySqlDataSource dataSource) : IAuthService
{
    private const string BuyerRole = "Pirkėjas";
    private readonly PasswordHasher<string> _passwordHasher = new();

    public async Task<RegistrationResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim();

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using (var usernameCommand = new MySqlCommand(
            "SELECT COUNT(*) FROM Paskyra WHERE Slapyvardis = @username",
            connection))
        {
            usernameCommand.Parameters.AddWithValue("@username", username);
            if (Convert.ToInt32(
                    await usernameCommand.ExecuteScalarAsync(cancellationToken),
                    CultureInfo.InvariantCulture) > 0)
            {
                return new RegistrationResult(null, RegistrationFailure.UsernameTaken);
            }
        }

        await using (var emailCommand = new MySqlCommand(
            "SELECT COUNT(*) FROM Paskyra WHERE El_Pastas = @email",
            connection))
        {
            emailCommand.Parameters.AddWithValue("@email", email);
            if (Convert.ToInt32(
                    await emailCommand.ExecuteScalarAsync(cancellationToken),
                    CultureInfo.InvariantCulture) > 0)
            {
                return new RegistrationResult(null, RegistrationFailure.EmailTaken);
            }
        }

        var passwordHash = _passwordHasher.HashPassword(email, request.Password);
        await using var insertCommand = new MySqlCommand(
            """
            INSERT INTO Paskyra
                (Slapyvardis, Vardas, Pavarde, El_Pastas,
                 Slaptazodzio_hash_kodas, Role, Uzblokuota,
                 Registracijos_data, Paskutinio_prisijungimo_data)
            VALUES
                (@username, @firstName, @lastName, @email,
                 @passwordHash, 'Pirkėjas', 0,
                 UTC_TIMESTAMP(), NULL)
            """,
            connection);
        insertCommand.Parameters.AddWithValue("@username", username);
        insertCommand.Parameters.AddWithValue("@firstName", request.FirstName.Trim());
        insertCommand.Parameters.AddWithValue("@lastName", request.LastName.Trim());
        insertCommand.Parameters.AddWithValue("@email", email);
        insertCommand.Parameters.AddWithValue("@passwordHash", passwordHash);
        await insertCommand.ExecuteNonQueryAsync(cancellationToken);

        var accountId = checked((int)insertCommand.LastInsertedId);
        return new RegistrationResult(
            new AuthUserResponse(
                accountId,
                username,
                request.FirstName.Trim(),
                request.LastName.Trim(),
                email,
                BuyerRole),
            null);
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT Id, Slapyvardis, Vardas, Pavarde, El_Pastas,
                   Slaptazodzio_hash_kodas, Role, Uzblokuota
            FROM Paskyra
            WHERE El_Pastas = @identifier OR Slapyvardis = @identifier
            """,
            connection);
        command.Parameters.AddWithValue("@identifier", request.Identifier.Trim());
        var candidates = new List<(int Id, string Username, string FirstName, string LastName,
            string Email, string PasswordHash, string Role, bool IsBlocked)>();

        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                candidates.Add((
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetBoolean(7)));
            }
        }

        var blockedAccountFound = false;
        foreach (var candidate in candidates)
        {
            if (candidate.IsBlocked)
            {
                blockedAccountFound = true;
                continue;
            }

            PasswordVerificationResult verification;
            try
            {
                verification = _passwordHasher.VerifyHashedPassword(
                    candidate.Email,
                    candidate.PasswordHash,
                    request.Password);
            }
            catch (FormatException)
            {
                continue;
            }

            if (verification == PasswordVerificationResult.Failed)
            {
                continue;
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var updatedHash = _passwordHasher.HashPassword(candidate.Email, request.Password);
                await using var updateHashCommand = new MySqlCommand(
                    """
                    UPDATE Paskyra
                    SET Slaptazodzio_hash_kodas = @passwordHash
                    WHERE Id = @accountId AND Uzblokuota = 0
                    """,
                    connection);
                updateHashCommand.Parameters.AddWithValue("@passwordHash", updatedHash);
                updateHashCommand.Parameters.AddWithValue("@accountId", candidate.Id);
                if (await updateHashCommand.ExecuteNonQueryAsync(cancellationToken) != 1)
                {
                    return new LoginResult(null, true);
                }
            }

            await using var updateLoginCommand = new MySqlCommand(
                """
                UPDATE Paskyra
                SET Paskutinio_prisijungimo_data = UTC_TIMESTAMP()
                WHERE Id = @accountId AND Uzblokuota = 0
                """,
                connection);
            updateLoginCommand.Parameters.AddWithValue("@accountId", candidate.Id);
            if (await updateLoginCommand.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                return new LoginResult(null, true);
            }

            return new LoginResult(
                new AuthUserResponse(
                    candidate.Id,
                    candidate.Username,
                    candidate.FirstName,
                    candidate.LastName,
                    candidate.Email,
                    candidate.Role),
                false);
        }

        return new LoginResult(null, blockedAccountFound);
    }

    public async Task<AuthUserResponse?> GetActiveAccountAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT Id, Slapyvardis, Vardas, Pavarde, El_Pastas, Role
            FROM Paskyra
            WHERE Id = @accountId AND Uzblokuota = 0
            """,
            connection);
        command.Parameters.AddWithValue("@accountId", accountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new AuthUserResponse(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5))
            : null;
    }
}
