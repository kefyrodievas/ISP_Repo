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

    Task<RegistrationResult> UpdateProfileAsync(
        int accountId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken);

    Task<ProfileResponse?> GetProfileAsync(
        int accountId,
        CancellationToken cancellationToken);

    Task<int> GetUnpaidOrderCountAsync(
        int accountId,
        CancellationToken cancellationToken);

    Task<PasswordChangeResult> ChangePasswordAsync(
        int accountId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken);
}
