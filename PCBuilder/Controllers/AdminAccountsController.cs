using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCBuilder.Models;
using PCBuilder.Services;

namespace PCBuilder.Controllers;

[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "Administratorius")]
public sealed class AdminAccountsController(IAccountsService accountsService) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List database accounts for administrators")]
    [ProducesResponseType<IReadOnlyList<AdminAccountResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminAccountResponse>>> GetAccounts(
        CancellationToken cancellationToken)
    {
        return Ok(await accountsService.GetAccountsAsync(cancellationToken));
    }

    [HttpPost("{accountId:int}/block")]
    [EndpointSummary("Block an account and record the reason")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BlockAccount(
        int accountId,
        BlockAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await accountsService.BlockAccountAsync(
            accountId,
            adminAccountId,
            request,
            cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{accountId:int}/activate")]
    [EndpointSummary("Activate a blocked account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActivateAccount(
        int accountId,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminAccountId(out var adminAccountId))
        {
            return Unauthorized();
        }

        var result = await accountsService.ActivateAccountAsync(
            accountId,
            adminAccountId,
            cancellationToken);
        return ToActionResult(result);
    }

    private bool TryGetAdminAccountId(out int accountId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out accountId);
    }

    private IActionResult ToActionResult(AccountMutationResult result)
    {
        return result switch
        {
            AccountMutationResult.Success => NoContent(),
            AccountMutationResult.NotFound => NotFound(new ProblemDetails
            {
                Title = "Paskyra nerasta"
            }),
            AccountMutationResult.InvalidEndDate => BadRequest(new ProblemDetails
            {
                Title = "Netinkami blokavimo duomenys",
                Detail = "Blokavimo pabaigos data turi būti ateityje."
            }),
            AccountMutationResult.InvalidReason => BadRequest(new ProblemDetails
            {
                Title = "Nenurodyta blokavimo priežastis",
                Detail = "Blokavimo priežastis privaloma."
            }),
            AccountMutationResult.AlreadyBlocked => Conflict(new ProblemDetails
            {
                Title = "Paskyra jau užblokuota"
            }),
            AccountMutationResult.NotBlocked => Conflict(new ProblemDetails
            {
                Title = "Paskyra nėra užblokuota"
            }),
            AccountMutationResult.CannotChangeOwnStatus => Conflict(new ProblemDetails
            {
                Title = "Negalima keisti savo paskyros būsenos"
            }),
            _ => throw new InvalidOperationException("Unknown account status result.")
        };
    }
}
