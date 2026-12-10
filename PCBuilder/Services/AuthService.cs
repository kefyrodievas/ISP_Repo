using System.Globalization;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed class AuthService(MySqlDataSource dataSource) : IAuthService
{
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
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // OPT [svečias nori nurodyti adresą]: the address is saved first so the account can point to it.
        int? addressId = request.Address is null
            ? null
            : await InsertAddressAsync(connection, transaction, request.Address, cancellationToken);

        await using var insertCommand = new MySqlCommand(
            """
            INSERT INTO Paskyra
                (Slapyvardis, Vardas, Pavarde, El_Pastas,
                 Slaptazodzio_hash_kodas, Role, Uzblokuota,
                 Registracijos_data, Paskutinio_prisijungimo_data, FK_Adresas)
            VALUES
                (@username, @firstName, @lastName, @email,
                 @passwordHash, @role, 0,
                 UTC_TIMESTAMP(), NULL, @addressId)
            """,
            connection,
            transaction);
        insertCommand.Parameters.AddWithValue("@addressId", addressId);
        insertCommand.Parameters.AddWithValue("@username", username);
        insertCommand.Parameters.AddWithValue("@firstName", request.FirstName.Trim());
        insertCommand.Parameters.AddWithValue("@lastName", request.LastName.Trim());
        insertCommand.Parameters.AddWithValue("@email", email);
        insertCommand.Parameters.AddWithValue("@passwordHash", passwordHash);
        insertCommand.Parameters.AddWithValue("@role", request.Role);
        await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var accountId = checked((int)insertCommand.LastInsertedId);
        return new RegistrationResult(
            new AuthUserResponse(
                accountId,
                username,
                request.FirstName.Trim(),
                request.LastName.Trim(),
                email,
                request.Role),
            null);
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        // Blocks end on their own: accounts whose blocks have all ended become active again.
        var now = DateTime.Now;
        await AccountBlockRules.ReleaseExpiredAsync(connection, now, cancellationToken);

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

        foreach (var candidate in candidates)
        {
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

            // ALT [paskyra užblokuota]: only reported after the password is right,
            // so the message does not reveal which accounts exist.
            if (candidate.IsBlocked)
            {
                var blockedUntil = await AccountBlockRules.GetActiveBlockEndAsync(
                    connection, candidate.Id, now, cancellationToken);
                return new LoginResult(null, true, blockedUntil);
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

        return new LoginResult(null, false);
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

    public async Task<RegistrationResult> UpdateProfileAsync(
        int accountId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim();

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        if (await IsTakenByOtherAsync(connection, "Slapyvardis", username, accountId, cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.UsernameTaken);
        }

        if (await IsTakenByOtherAsync(connection, "El_Pastas", email, accountId, cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.EmailTaken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        int? currentAddressId = null;
        await using (var addressCommand = new MySqlCommand(
            "SELECT FK_Adresas FROM Paskyra WHERE Id = @accountId",
            connection,
            transaction))
        {
            addressCommand.Parameters.AddWithValue("@accountId", accountId);
            var value = await addressCommand.ExecuteScalarAsync(cancellationToken);
            if (value is not null and not DBNull)
            {
                currentAddressId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
        }

        int? addressId = null;
        if (request.Address is not null)
        {
            if (currentAddressId is int existingId)
            {
                await UpdateAddressAsync(connection, transaction, existingId, request.Address, cancellationToken);
                addressId = existingId;
            }
            else
            {
                addressId = await InsertAddressAsync(connection, transaction, request.Address, cancellationToken);
            }
        }

        await using (var updateCommand = new MySqlCommand(
            """
            UPDATE Paskyra
            SET Slapyvardis = @username, Vardas = @firstName,
                Pavarde = @lastName, El_Pastas = @email,
                FK_Adresas = @addressId
            WHERE Id = @accountId AND Uzblokuota = 0
            """,
            connection,
            transaction))
        {
            updateCommand.Parameters.AddWithValue("@addressId", addressId);
            updateCommand.Parameters.AddWithValue("@username", username);
            updateCommand.Parameters.AddWithValue("@firstName", firstName);
            updateCommand.Parameters.AddWithValue("@lastName", lastName);
            updateCommand.Parameters.AddWithValue("@email", email);
            updateCommand.Parameters.AddWithValue("@accountId", accountId);
            await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        // Affected rows are 0 when nothing changed, so the account is read back instead.
        return new RegistrationResult(
            await GetActiveAccountAsync(accountId, cancellationToken),
            null);
    }

    public async Task<ProfileResponse?> GetProfileAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT p.Id, p.Slapyvardis, p.Vardas, p.Pavarde, p.El_Pastas, p.Role,
                   p.Registracijos_data,
                   a.Id, a.Salis, a.Miestas, a.Gatve, a.Namo_numeris, a.Buto_numeris, a.Pasto_kodas
            FROM Paskyra p
            LEFT JOIN Adresas a ON a.Id = p.FK_Adresas
            WHERE p.Id = @accountId AND p.Uzblokuota = 0
            """,
            connection);
        command.Parameters.AddWithValue("@accountId", accountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var address = reader.IsDBNull(7)
            ? null
            : new AddressResponse(
                reader.GetString(8),
                reader.GetString(9),
                reader.GetString(10),
                reader.IsDBNull(11) ? null : reader.GetString(11),
                reader.IsDBNull(12) ? null : reader.GetString(12),
                reader.GetString(13));

        return new ProfileResponse(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetDateTime(6),
            address);
    }

    public async Task<int> GetUnpaidOrderCountAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new MySqlCommand(
            """
            SELECT COUNT(*)
            FROM Uzsakymas
            WHERE FK_Paskyra = @accountId AND Busena = 'Nesumokėtas'
            """,
            connection);
        command.Parameters.AddWithValue("@accountId", accountId);
        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
    }

    public async Task<PasswordChangeResult> ChangePasswordAsync(
        int accountId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        string? email = null;
        string? passwordHash = null;

        await using (var selectCommand = new MySqlCommand(
            """
            SELECT El_Pastas, Slaptazodzio_hash_kodas
            FROM Paskyra
            WHERE Id = @accountId AND Uzblokuota = 0
            """,
            connection))
        {
            selectCommand.Parameters.AddWithValue("@accountId", accountId);
            await using var reader = await selectCommand.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                email = reader.GetString(0);
                passwordHash = reader.GetString(1);
            }
        }

        if (email is null || passwordHash is null)
        {
            return PasswordChangeResult.NotFound;
        }

        PasswordVerificationResult verification;
        try
        {
            verification = _passwordHasher.VerifyHashedPassword(
                email,
                passwordHash,
                request.CurrentPassword);
        }
        catch (FormatException)
        {
            verification = PasswordVerificationResult.Failed;
        }

        if (verification == PasswordVerificationResult.Failed)
        {
            return PasswordChangeResult.WrongPassword;
        }

        await using var updateCommand = new MySqlCommand(
            """
            UPDATE Paskyra
            SET Slaptazodzio_hash_kodas = @passwordHash
            WHERE Id = @accountId AND Uzblokuota = 0
            """,
            connection);
        updateCommand.Parameters.AddWithValue(
            "@passwordHash",
            _passwordHasher.HashPassword(email, request.NewPassword));
        updateCommand.Parameters.AddWithValue("@accountId", accountId);
        await updateCommand.ExecuteNonQueryAsync(cancellationToken);

        return PasswordChangeResult.Success;
    }

    private static async Task<int> InsertAddressAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        AddressRequest address,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO Adresas (Salis, Miestas, Gatve, Namo_numeris, Buto_numeris, Pasto_kodas)
            VALUES (@country, @city, @street, @house, @apartment, @postalCode)
            """,
            connection,
            transaction);
        AddAddressParameters(command, address);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return checked((int)command.LastInsertedId);
    }

    private static async Task UpdateAddressAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int addressId,
        AddressRequest address,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            """
            UPDATE Adresas
            SET Salis = @country, Miestas = @city, Gatve = @street,
                Namo_numeris = @house, Buto_numeris = @apartment, Pasto_kodas = @postalCode
            WHERE Id = @addressId
            """,
            connection,
            transaction);
        AddAddressParameters(command, address);
        command.Parameters.AddWithValue("@addressId", addressId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddAddressParameters(MySqlCommand command, AddressRequest address)
    {
        command.Parameters.AddWithValue("@country", address.Country.Trim());
        command.Parameters.AddWithValue("@city", address.City.Trim());
        command.Parameters.AddWithValue("@street", address.Street.Trim());
        command.Parameters.AddWithValue("@house", EmptyToNull(address.HouseNumber));
        command.Parameters.AddWithValue("@apartment", EmptyToNull(address.ApartmentNumber));
        command.Parameters.AddWithValue("@postalCode", address.PostalCode.Trim());
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Column names are fixed by the callers above, never taken from user input.
    private static async Task<bool> IsTakenByOtherAsync(
        MySqlConnection connection,
        string column,
        string value,
        int accountId,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            $"SELECT COUNT(*) FROM Paskyra WHERE {column} = @value AND Id <> @accountId",
            connection);
        command.Parameters.AddWithValue("@value", value);
        command.Parameters.AddWithValue("@accountId", accountId);
        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture) > 0;
    }
}
