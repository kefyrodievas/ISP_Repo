using PCBuilder.Models;

namespace PCBuilder.Services;

public interface IAccountsService
{
    Task<IReadOnlyList<AdminAccountResponse>> GetAccountsAsync(
        CancellationToken cancellationToken);

    Task<AccountMutationResult> BlockAccountAsync(
        int accountId,
        int adminAccountId,
        BlockAccountRequest request,
        CancellationToken cancellationToken);

    Task<AccountMutationResult> ActivateAccountAsync(
        int accountId,
        int adminAccountId,
        CancellationToken cancellationToken);
}
