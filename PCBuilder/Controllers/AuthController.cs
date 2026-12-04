using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointSummary("Register a new buyer or seller account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthUserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        if (result.User is null)
        {
            var detail = result.Failure switch
            {
                RegistrationFailure.UsernameTaken => "Šis slapyvardis jau naudojamas.",
                RegistrationFailure.EmailTaken => "Šis el. paštas jau užregistruotas.",
                _ => throw new InvalidOperationException("Registration failed without a reason.")
            };
            return Conflict(new ProblemDetails
            {
                Title = "Paskyros sukurti nepavyko",
                Detail = detail
            });
        }

        await SignInAsync(result.User, cancellationToken);
        return Created("/api/auth/me", result.User);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Sign in to an existing account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthUserResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (result.User is null)
        {
            return result.IsBlocked
                ? StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Title = "Paskyra užblokuota",
                    Detail = "Susisiekite su administratoriumi dėl paskyros būsenos."
                })
                : Unauthorized(new ProblemDetails
                {
                    Title = "Prisijungti nepavyko",
                    Detail = "El. paštas, slapyvardis arba slaptažodis neteisingas."
                });
        }

        await SignInAsync(result.User, cancellationToken);
        return Ok(result.User);
    }

    [HttpGet("me")]
    [Authorize]
    [EndpointSummary("Get the currently signed-in account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserResponse>> GetCurrentUser(
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Unauthorized();
        }

        var user = await authService.GetActiveAccountAsync(accountId, cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpPut("me")]
    [Authorize]
    [EndpointSummary("Update the signed-in account's profile")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthUserResponse>> UpdateProfile(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Unauthorized();
        }

        var result = await authService.UpdateProfileAsync(accountId, request, cancellationToken);
        if (result.Failure is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Profilio išsaugoti nepavyko",
                Detail = result.Failure == RegistrationFailure.UsernameTaken
                    ? "Šis slapyvardis jau naudojamas."
                    : "Šis el. paštas jau užregistruotas."
            });
        }

        if (result.User is null)
        {
            return Unauthorized();
        }

        // Refresh the cookie so the new username and email are used straight away.
        await SignInAsync(result.User, cancellationToken);
        return Ok(result.User);
    }

    [HttpPut("me/password")]
    [Authorize]
    [EndpointSummary("Change the signed-in account's password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Unauthorized();
        }

        return await authService.ChangePasswordAsync(accountId, request, cancellationToken) switch
        {
            PasswordChangeResult.Success => NoContent(),
            PasswordChangeResult.WrongPassword => BadRequest(new ProblemDetails
            {
                Title = "Slaptažodžio pakeisti nepavyko",
                Detail = "Dabartinis slaptažodis neteisingas."
            }),
            _ => Unauthorized()
        };
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EndpointSummary("Sign out of the current account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private async Task SignInAsync(
        AuthUserResponse user,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            ],
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private bool TryGetAccountId(out int accountId)
    {
        var accountIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(accountIdValue, out accountId);
    }
}
