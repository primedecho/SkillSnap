using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Auth;

public sealed class PortfolioAccessService
{
    private readonly SkillSnapContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PortfolioAccessService(SkillSnapContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<AccessDecision> ResolveCreateTargetAsync(
        ClaimsPrincipal principal,
        int submittedPortfolioUserId,
        CancellationToken cancellationToken)
    {
        ApplicationUser? user = await GetCurrentUserAsync(principal);
        if (user is null)
        {
            return AccessDecision.Unauthorized();
        }

        bool isAdmin = principal.IsInRole(AppRoles.Admin);
        if (isAdmin)
        {
            bool exists = await _context.PortfolioUsers
                .AsNoTracking()
                .AnyAsync(profile => profile.Id == submittedPortfolioUserId, cancellationToken);
            return exists
                ? AccessDecision.Allow(submittedPortfolioUserId)
                : AccessDecision.BadRequest($"Portfolio user {submittedPortfolioUserId} was not found.");
        }

        int? ownedPortfolioUserId = await GetOwnedPortfolioUserIdAsync(user, cancellationToken);
        if (ownedPortfolioUserId is null)
        {
            return AccessDecision.Forbid("This account is not linked to a portfolio profile.");
        }

        if (submittedPortfolioUserId != ownedPortfolioUserId.Value)
        {
            return AccessDecision.Forbid("You can only modify your own portfolio.");
        }

        return AccessDecision.Allow(ownedPortfolioUserId.Value);
    }

    public async Task<AccessDecision> EnsureCanModifyPortfolioAsync(
        ClaimsPrincipal principal,
        int portfolioUserId,
        CancellationToken cancellationToken)
    {
        ApplicationUser? user = await GetCurrentUserAsync(principal);
        if (user is null)
        {
            return AccessDecision.Unauthorized();
        }

        if (principal.IsInRole(AppRoles.Admin))
        {
            bool exists = await _context.PortfolioUsers
                .AsNoTracking()
                .AnyAsync(profile => profile.Id == portfolioUserId, cancellationToken);
            return exists
                ? AccessDecision.Allow(portfolioUserId)
                : AccessDecision.NotFound();
        }

        int? ownedPortfolioUserId = await GetOwnedPortfolioUserIdAsync(user, cancellationToken);
        if (ownedPortfolioUserId is null || ownedPortfolioUserId.Value != portfolioUserId)
        {
            return AccessDecision.Forbid("You can only modify your own portfolio.");
        }

        return AccessDecision.Allow(portfolioUserId);
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync(ClaimsPrincipal principal)
    {
        string? userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _userManager.FindByIdAsync(userId);
    }

    private async Task<int?> GetOwnedPortfolioUserIdAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        if (user.PortfolioUserId is int portfolioUserId)
        {
            bool ownsProfile = await _context.PortfolioUsers
                .AsNoTracking()
                .AnyAsync(
                    profile => profile.Id == portfolioUserId && profile.ApplicationUserId == user.Id,
                    cancellationToken);
            if (ownsProfile)
            {
                return portfolioUserId;
            }
        }

        return await _context.PortfolioUsers
            .AsNoTracking()
            .Where(profile => profile.ApplicationUserId == user.Id)
            .Select(profile => (int?)profile.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

public sealed class AccessDecision
{
    private AccessDecision(bool succeeded, int portfolioUserId, int statusCode, string? error)
    {
        Succeeded = succeeded;
        PortfolioUserId = portfolioUserId;
        StatusCode = statusCode;
        Error = error;
    }

    public bool Succeeded { get; }

    public int PortfolioUserId { get; }

    public int StatusCode { get; }

    public string? Error { get; }

    public static AccessDecision Allow(int portfolioUserId) =>
        new(true, portfolioUserId, StatusCodes.Status200OK, null);

    public static AccessDecision Unauthorized() =>
        new(false, 0, StatusCodes.Status401Unauthorized, "Authentication is required.");

    public static AccessDecision Forbid(string error) =>
        new(false, 0, StatusCodes.Status403Forbidden, error);

    public static AccessDecision NotFound() =>
        new(false, 0, StatusCodes.Status404NotFound, "The requested portfolio was not found.");

    public static AccessDecision BadRequest(string error) =>
        new(false, 0, StatusCodes.Status400BadRequest, error);

    public ActionResult ToActionResult()
    {
        return StatusCode switch
        {
            StatusCodes.Status401Unauthorized => new UnauthorizedResult(),
            StatusCodes.Status403Forbidden => new ObjectResult(new ProblemDetails
            {
                Title = "Forbidden",
                Detail = Error,
                Status = StatusCodes.Status403Forbidden
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            },
            StatusCodes.Status404NotFound => new NotFoundResult(),
            _ => new BadRequestObjectResult(new ProblemDetails
            {
                Title = "Invalid portfolio target",
                Detail = Error,
                Status = StatusCodes.Status400BadRequest
            })
        };
    }
}
