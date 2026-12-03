using System.ComponentModel.DataAnnotations;

namespace PCBuilder.Models;

/// <summary>Information required to create a buyer account.</summary>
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
}

/// <summary>Email address or username and password used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, StringLength(300)]
    public required string Identifier { get; init; }

    [Required, StringLength(256)]
    public required string Password { get; init; }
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
    bool IsBlocked);
