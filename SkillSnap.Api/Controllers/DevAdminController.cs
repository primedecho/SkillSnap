using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Controllers;

/// <summary>
/// Development-only administrator provisioning. The bootstrap key must come from User Secrets or environment variables.
/// </summary>
[ApiController]
[Route("api/auth")]
public class DevAdminController : ControllerBase
{
    public const string BootstrapHeaderName = "X-SkillSnap-Admin-Bootstrap";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SkillSnapContext _context;
    private readonly JwtTokenService _tokenService;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public DevAdminController(
        UserManager<ApplicationUser> userManager,
        SkillSnapContext context,
        JwtTokenService tokenService,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _context = context;
        _tokenService = tokenService;
        _environment = environment;
        _configuration = configuration;
    }

    [HttpPost("bootstrap-admin")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthResponse>> BootstrapAdmin(
        BootstrapAdminRequest request,
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        string? configuredKey = _configuration["AdminBootstrap:Key"];
        if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 16)
        {
            return NotFound();
        }

        if (!Request.Headers.TryGetValue(BootstrapHeaderName, out var providedKey) ||
            !FixedTimeEquals(configuredKey, providedKey.ToString()))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid bootstrap key",
                Detail = "Administrator provisioning requires the development bootstrap key.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        string email = request.Email.Trim();
        ApplicationUser? user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            string displayName = request.DisplayName.Trim();
            if (await _context.PortfolioUsers.AnyAsync(profile => profile.Name == displayName, cancellationToken))
            {
                ModelState.AddModelError(nameof(request.DisplayName), "That display name is already in use.");
                return ValidationProblem(ModelState);
            }

            var profile = new PortfolioUser
            {
                Name = displayName,
                Bio = "SkillSnap administrator portfolio.",
                ProfileImageUrl = "https://localhost:7211/images/avatar-placeholder.svg"
            };
            _context.PortfolioUsers.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                PortfolioUserId = profile.Id
            };

            IdentityResult createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                _context.PortfolioUsers.Remove(profile);
                await _context.SaveChangesAsync(cancellationToken);
                foreach (IdentityError error in createResult.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }

                return ValidationProblem(ModelState);
            }

            profile.ApplicationUserId = user.Id;
            await _context.SaveChangesAsync(cancellationToken);
        }

        if (!await _userManager.IsInRoleAsync(user, AppRoles.User))
        {
            await _userManager.AddToRoleAsync(user, AppRoles.User);
        }

        if (!await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            await _userManager.AddToRoleAsync(user, AppRoles.Admin);
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        return Ok(_tokenService.CreateToken(user, roles));
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        byte[] expectedBytes = Encoding.UTF8.GetBytes(expected);
        byte[] actualBytes = Encoding.UTF8.GetBytes(actual);
        if (expectedBytes.Length != actualBytes.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
