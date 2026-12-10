using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MySqlConnector;
using PCBuilder.Controllers;
using PCBuilder.Models;

namespace PCBuilder.Authentication;

public sealed class ValidateAccountCookieEvents(MySqlDataSource dataSource)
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
            account = await AuthController.GetActiveAccountAsync(
                dataSource,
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
