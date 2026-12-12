using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCBuilder.Data;
using PCBuilder.Models;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(PcBuilderContext db) : ControllerBase
{
    private readonly PasswordHasher<string> _passwordHasher = new();

    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointSummary("Register a new buyer or seller account")]
    [ProducesResponseType<AuthUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthUserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await RegisterAccountAsync(request, cancellationToken);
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

        // ALT [duomenys teisingi ir el. paštas laisvas]: the account is created but the
        // user is not signed in; the page shows a success message and the login window.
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
        var result = await LoginAccountAsync(request, cancellationToken);
        if (result.User is null)
        {
            return result.IsBlocked
                ? StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Title = "Paskyra užblokuota",
                    Detail = result.BlockedUntil is DateTime until
                        ? $"Jūsų paskyra užblokuota iki {until.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}. Dėl priežasčių susisiekite su administratoriumi."
                        : "Jūsų paskyra užblokuota. Susisiekite su administratoriumi."
                })
                : Unauthorized(new ProblemDetails
                {
                    Title = "Prisijungti nepavyko",
                    Detail = "El. paštas, slapyvardis arba slaptažodis neteisingas."
                });
        }

        // OPT [pažymėta „Prisiminti mane“]: a persistent cookie survives closing the browser.
        await SignInAsync(result.User, cancellationToken, request.RememberMe);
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

        var user = await GetActiveAccountAsync(db, accountId, cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpGet("me/profile")]
    [Authorize]
    [EndpointSummary("Get the signed-in account's profile")]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> GetProfile(
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Unauthorized();
        }

        var profile = await GetProfileAsync(accountId, cancellationToken);
        return profile is null ? Unauthorized() : Ok(profile);
    }

    [HttpGet("logout-check")]
    [Authorize]
    [EndpointSummary("Count the signed-in buyer's unpaid orders before logging out")]
    [ProducesResponseType<LogoutCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LogoutCheckResponse>> LogoutCheck(
        CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Unauthorized();
        }

        var unpaid = await GetUnpaidOrderCountAsync(accountId, cancellationToken);
        return Ok(new LogoutCheckResponse(unpaid));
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

        var result = await UpdateProfileAsync(accountId, request, cancellationToken);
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

        // Refresh the cookie so the new username and email are used straight away,
        // keeping "Prisiminti mane" if it was chosen at login.
        var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await SignInAsync(result.User, cancellationToken, current.Properties?.IsPersistent ?? false);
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

        return await ChangePasswordAsync(accountId, request, cancellationToken) switch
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

    private async Task<RegistrationResult> RegisterAccountAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim();

        if (await db.Accounts.AnyAsync(x => x.Username == username, cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.UsernameTaken);
        }

        if (await db.Accounts.AnyAsync(x => x.Email == email, cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.EmailTaken);
        }

        var account = new Account
        {
            Username = username,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(email, request.Password),
            Role = request.Role,
            IsBlocked = false,
            RegisteredAt = DateTime.UtcNow,
            LastLoginAt = null
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        return new RegistrationResult(
            new AuthUserResponse(
                account.Id,
                username,
                account.FirstName,
                account.LastName,
                email,
                request.Role),
            null);
    }


    private async Task<LoginResult> LoginAccountAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        await ReleaseExpiredBlocksAsync(now, cancellationToken);
        var identifier = request.Identifier.Trim();
        var candidates = await db.Accounts
            .Where(x => x.Email == identifier || x.Username == identifier)
            .ToListAsync(cancellationToken);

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

            if (candidate.IsBlocked)
            {
                var blockedUntil = await GetActiveBlockEndAsync(
                    candidate.Id,
                    now,
                    cancellationToken);
                return new LoginResult(null, true, blockedUntil);
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var updatedHash = _passwordHasher.HashPassword(candidate.Email, request.Password);
                var updated = await db.Accounts
                    .Where(x => x.Id == candidate.Id && !x.IsBlocked)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(x => x.PasswordHash, updatedHash),
                        cancellationToken);
                if (updated != 1)
                {
                    return new LoginResult(null, true);
                }
            }

            var loginUpdated = await db.Accounts
                .Where(x => x.Id == candidate.Id && !x.IsBlocked)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(x => x.LastLoginAt, (DateTime?)DateTime.UtcNow),
                    cancellationToken);
            if (loginUpdated != 1)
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


    private async Task<RegistrationResult> UpdateProfileAsync(
        int accountId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim();

        if (await db.Accounts.AnyAsync(
                x => x.Username == username && x.Id != accountId,
                cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.UsernameTaken);
        }

        if (await db.Accounts.AnyAsync(
                x => x.Email == email && x.Id != accountId,
                cancellationToken))
        {
            return new RegistrationResult(null, RegistrationFailure.EmailTaken);
        }

        await db.Accounts
            .Where(x => x.Id == accountId && !x.IsBlocked)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Username, username)
                    .SetProperty(x => x.FirstName, firstName)
                    .SetProperty(x => x.LastName, lastName)
                    .SetProperty(x => x.Email, email),
                cancellationToken);

        return new RegistrationResult(
            await GetActiveAccountAsync(db, accountId, cancellationToken),
            null);
    }


    private async Task<ProfileResponse?> GetProfileAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == accountId && !x.IsBlocked,
                cancellationToken);
        return account is null
            ? null
            : new ProfileResponse(
                account.Id,
                account.Username,
                account.FirstName,
                account.LastName,
                account.Email,
                account.Role,
                account.RegisteredAt);
    }


    private async Task<int> GetUnpaidOrderCountAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        return await db.Orders.CountAsync(
            x => x.BuyerId == accountId && x.Status == "Nesumokėtas",
            cancellationToken);
    }


    private async Task<PasswordChangeResult> ChangePasswordAsync(
        int accountId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == accountId && !x.IsBlocked,
                cancellationToken);
        if (account is null)
        {
            return PasswordChangeResult.NotFound;
        }

        PasswordVerificationResult verification;
        try
        {
            verification = _passwordHasher.VerifyHashedPassword(
                account.Email,
                account.PasswordHash,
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

        await db.Accounts
            .Where(x => x.Id == accountId && !x.IsBlocked)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.PasswordHash,
                    _passwordHasher.HashPassword(account.Email, request.NewPassword)),
                cancellationToken);

        return PasswordChangeResult.Success;
    }



    private async Task ReleaseExpiredBlocksAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        await db.Accounts
            .Where(account => account.IsBlocked && !db.AccountBlocks.Any(block =>
                block.AccountId == account.Id &&
                block.StartDate <= now &&
                block.EndDate > now))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.IsBlocked, false),
                cancellationToken);
    }


    private async Task<DateTime?> GetActiveBlockEndAsync(
        int accountId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        return await db.AccountBlocks
            .Where(block =>
                block.AccountId == accountId &&
                block.StartDate <= now &&
                block.EndDate > now)
            .MaxAsync(block => (DateTime?)block.EndDate, cancellationToken);
    }


    internal static async Task<AuthUserResponse?> GetActiveAccountAsync(
        PcBuilderContext db,
        int accountId,
        CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == accountId && !x.IsBlocked,
                cancellationToken);
        return account is null
            ? null
            : new AuthUserResponse(
                account.Id,
                account.Username,
                account.FirstName,
                account.LastName,
                account.Email,
                account.Role);
    }


    private async Task SignInAsync(
        AuthUserResponse user,
        CancellationToken cancellationToken,
        bool isPersistent = false)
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
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = isPersistent ? DateTimeOffset.UtcNow.AddDays(30) : null
            });
    }

    private bool TryGetAccountId(out int accountId)
    {
        var accountIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(accountIdValue, out accountId);
    }

    public sealed class ValidateAccountCookieEvents(PcBuilderContext db)
        : CookieAuthenticationEvents
    {
        public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
        {
            var accountIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(accountIdValue, out var accountId))
            {
                await RejectPrincipalAsync(context);
                return;
            }

            var requestAborted = context.HttpContext.RequestAborted;
            AuthUserResponse? account;
            try
            {
                account = await AuthenticationController.GetActiveAccountAsync(
                    db,
                    accountId,
                    requestAborted);
            }
            catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
            {
                context.RejectPrincipal();
                return;
            }

            if (account is null)
            {
                await RejectPrincipalAsync(context);
                return;
            }

            var principal = context.Principal!;
            if (principal.FindFirstValue(ClaimTypes.Name) != account.Username ||
                principal.FindFirstValue(ClaimTypes.Email) != account.Email ||
                principal.FindFirstValue(ClaimTypes.Role) != account.Role)
            {
                var identity = new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                        new Claim(ClaimTypes.Name, account.Username),
                        new Claim(ClaimTypes.Email, account.Email),
                        new Claim(ClaimTypes.Role, account.Role)
                    ],
                    context.Scheme.Name,
                    ClaimTypes.Name,
                    ClaimTypes.Role);
                context.ReplacePrincipal(new ClaimsPrincipal(identity));
                context.ShouldRenew = true;
            }
        }

        public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        private static async Task RejectPrincipalAsync(CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
