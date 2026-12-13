using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

/// <summary>Information required to create a buyer or seller account.</summary>
public sealed record RegisterRequest
{
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(200, MinimumLength = 3, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Username { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string FirstName { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string LastName { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), EmailAddress(ErrorMessage = "Neteisingas el. pašto adresas."), StringLength(300, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Email { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(256, MinimumLength = 8, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Password { get; init; }

    /// <summary>Pirkėjas or Pardavėjas; administrators are never self-registered.</summary>
    [Required(ErrorMessage = "Laukas privalomas."), AllowedValues("Pirkėjas", "Pardavėjas", ErrorMessage = "Pasirinkite tinkamą rolę.")]
    public required string Role { get; init; }
}

/// <summary>Profile details shown on the profile view page.</summary>
public sealed record ProfileResponse(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    DateTime RegisteredAt);

/// <summary>What the logout confirmation needs to know.</summary>
public sealed record LogoutCheckResponse(int UnpaidOrders);

/// <summary>Profile details the signed-in user can change.</summary>
public sealed record UpdateProfileRequest
{
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(200, MinimumLength = 3, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Username { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string FirstName { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(150, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string LastName { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), EmailAddress(ErrorMessage = "Neteisingas el. pašto adresas."), StringLength(300, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Email { get; init; }
}

/// <summary>Current password and the new password to set.</summary>
public sealed record ChangePasswordRequest
{
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(256, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string CurrentPassword { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(256, MinimumLength = 8, ErrorMessage = "Neteisingas reikšmės ilgis.")]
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
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(300, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Identifier { get; init; }

    [Required(ErrorMessage = "Laukas privalomas."), StringLength(256, ErrorMessage = "Neteisingas reikšmės ilgis.")]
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
