using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

/// <summary>Account and most recent block details shown to administrators.</summary>
public sealed record AdminAccountResponse(
    int Id,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    bool IsBlocked,
    DateTimeOffset RegistrationDate,
    DateTimeOffset? LastLoginDate,
    string? BlockReason,
    DateTimeOffset? BlockStartDate,
    DateTimeOffset? BlockEndDate);

/// <summary>Reason and optional end date for blocking an account.</summary>
public sealed record BlockAccountRequest
{
    [Required(ErrorMessage = "Laukas privalomas."), StringLength(200, MinimumLength = 1, ErrorMessage = "Neteisingas reikšmės ilgis.")]
    public required string Reason { get; init; }

    public DateTimeOffset? EndDate { get; init; }
}

/// <summary>Outcome of an administrator account status change.</summary>
public enum AccountMutationResult
{
    Success,
    NotFound,
    AlreadyBlocked,
    NotBlocked,
    CannotChangeOwnStatus,
    InvalidReason,
    InvalidEndDate
}
