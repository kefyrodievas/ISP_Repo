using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

/// <summary>Information required to create a buyer or seller account.</summary>
public sealed record RegisterRequest
{
    [Required, StringLength(200, MinimumLength = 3)]
    public required string Username { get; init; }

    [Required, StringLength(150)]
    public required string FirstName { get; init; }

    [Required, StringLength(150)]
    public required string LastName { get; init; }

    [Required, EmailAddress, StringLength(300)]
    public required string Email { get; init; }

    [Required, StringLength(256, MinimumLength = 8)]
    public required string Password { get; init; }

    /// <summary>Pirkėjas or Pardavėjas; administrators are never self-registered.</summary>
    [Required, AllowedValues("Pirkėjas", "Pardavėjas")]
    public required string Role { get; init; }

    /// <summary>Optional address; null when the user chose not to give one.</summary>
    public AddressRequest? Address { get; init; }
}

/// <summary>Account address, stored in the Adresas table and linked from Paskyra.</summary>
public sealed record AddressRequest
{
    [Required, StringLength(150)]
    public required string Country { get; init; }

    [Required, StringLength(150)]
    public required string City { get; init; }

    [Required, StringLength(100)]
    public required string Street { get; init; }

    [StringLength(10)]
    public string? HouseNumber { get; init; }

    [StringLength(10)]
    public string? ApartmentNumber { get; init; }

    [Required, StringLength(50)]
    public required string PostalCode { get; init; }
}

/// <summary>Account address as returned to the profile page.</summary>
public sealed record AddressResponse(
    string Country,
    string City,
    string Street,
    string? HouseNumber,
    string? ApartmentNumber,
    string PostalCode);

/// <summary>Profile details shown on the profile view page.</summary>
public sealed record ProfileResponse(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    DateTime RegisteredAt,
    AddressResponse? Address);

/// <summary>What the logout confirmation needs to know.</summary>
public sealed record LogoutCheckResponse(int UnpaidOrders);

/// <summary>Profile details the signed-in user can change.</summary>
public sealed record UpdateProfileRequest
{
    [Required, StringLength(200, MinimumLength = 3)]
    public required string Username { get; init; }

    [Required, StringLength(150)]
    public required string FirstName { get; init; }

    [Required, StringLength(150)]
    public required string LastName { get; init; }

    [Required, EmailAddress, StringLength(300)]
    public required string Email { get; init; }

    /// <summary>New address, or null to remove the account's address.</summary>
    public AddressRequest? Address { get; init; }
}

/// <summary>Current password and the new password to set.</summary>
public sealed record ChangePasswordRequest
{
    [Required, StringLength(256)]
    public required string CurrentPassword { get; init; }

    [Required, StringLength(256, MinimumLength = 8)]
    public required string NewPassword { get; init; }
}

/// <summary>Outcome of changing a password.</summary>
public enum PasswordChangeResult
{
    Success,
    WrongPassword,
    NotFound
}

/// <summary>Email address or username and password used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, StringLength(300)]
    public required string Identifier { get; init; }

    [Required, StringLength(256)]
    public required string Password { get; init; }

    /// <summary>Keep the user signed in after the browser is closed.</summary>
    public bool RememberMe { get; init; }
}

/// <summary>Public account information for the signed-in user.</summary>
public sealed record AuthUserResponse(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string Role);

/// <summary>Outcome of attempting to register an account.</summary>
public sealed record RegistrationResult(
    AuthUserResponse? User,
    RegistrationFailure? Failure);

/// <summary>Reason registration could not be completed.</summary>
public enum RegistrationFailure
{
    UsernameTaken,
    EmailTaken
}

/// <summary>Outcome of attempting to authenticate an account.</summary>
public sealed record LoginResult(
    AuthUserResponse? User,
    bool IsBlocked,
    DateTime? BlockedUntil = null);
