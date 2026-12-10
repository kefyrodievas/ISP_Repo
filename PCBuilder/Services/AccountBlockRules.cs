using MySqlConnector;

namespace PCBuilder.Services;

// Paskyra.Uzblokuota is derived data (/Užblokuota in the class diagram): an account
// is blocked only while it has a Blokavimas whose period includes "now". Blocks
// are written with the server's local time (DateTime.Now), so "now" is passed in
// from C# instead of using MySQL NOW(), which may run in a different time zone.
public static class AccountBlockRules
{
    // Clears the flag on accounts whose blocks have all ended.
    public const string ReleaseExpiredSql =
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

    public static async Task ReleaseExpiredAsync(
        MySqlConnection connection,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(ReleaseExpiredSql, connection);
        command.Parameters.AddWithValue("@now", now);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // End date of the account's current block, or null when it is not blocked.
    public static async Task<DateTime?> GetActiveBlockEndAsync(
        MySqlConnection connection,
        int accountId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await using var command = new MySqlCommand(
            """
            SELECT MAX(Pabaigos_data)
            FROM Blokavimas
            WHERE FK_Paskyra = @accountId
              AND Pradzios_data <= @now
              AND Pabaigos_data > @now
            """,
            connection);
        command.Parameters.AddWithValue("@accountId", accountId);
        command.Parameters.AddWithValue("@now", now);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is DateTime end ? end : null;
    }
}
