using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly SkillSnapContext _context;
    private readonly JwtTokenService _tokenService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        SkillSnapContext context,
        JwtTokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        string email = request.Email.Trim();
        string displayName = request.DisplayName.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Email already registered",
                Detail = "An account with that email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        if (await _context.PortfolioUsers.AnyAsync(profile => profile.Name == displayName, cancellationToken))
        {
            ModelState.AddModelError(nameof(request.DisplayName), "That display name is already in use.");
            return ValidationProblem(ModelState);
        }

        var profile = new PortfolioUser
        {
            Name = displayName,
            Bio = "SkillSnap portfolio owner.",
            ProfileImageUrl = "https://localhost:7211/images/avatar-placeholder.svg"
        };

        _context.PortfolioUsers.Add(profile);
        await _context.SaveChangesAsync(cancellationToken);

        var user = new ApplicationUser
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
            AddIdentityErrors(createResult);
            return ValidationProblem(ModelState);
        }

        profile.ApplicationUserId = user.Id;
        await _context.SaveChangesAsync(cancellationToken);

        IdentityResult roleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        if (!roleResult.Succeeded)
        {
            AddIdentityErrors(roleResult);
            return ValidationProblem(ModelState);
        }

        AuthResponse response = _tokenService.CreateToken(user, [AppRoles.User]);
        return Created("/api/auth/login", response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        ApplicationUser? user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Unauthorized(InvalidCredentials());
        }

        Microsoft.AspNetCore.Identity.SignInResult signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Account locked",
                Detail = "Too many failed sign-in attempts. Try again later.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        if (!signInResult.Succeeded)
        {
            return Unauthorized(InvalidCredentials());
        }

        IList<string> roles = await _userManager.GetRolesAsync(user);
        return Ok(_tokenService.CreateToken(user, roles));
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (IdentityError error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }
    }

    private static ProblemDetails InvalidCredentials() => new()
    {
        Title = "Invalid credentials",
        Detail = "The email or password is incorrect.",
        Status = StatusCodes.Status401Unauthorized
    };
}
