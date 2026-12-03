using PCBuilder.Models;

namespace PCBuilder.Services;

public interface IAuthService
{
    Task<RegistrationResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken);

    Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);

    Task<AuthUserResponse?> GetActiveAccountAsync(
        int accountId,
        CancellationToken cancellationToken);
}
