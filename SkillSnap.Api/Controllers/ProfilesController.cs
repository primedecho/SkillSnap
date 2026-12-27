using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Caching;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Controllers;

[ApiController]
[Route("api/profiles")]
public class ProfilesController : ControllerBase
{
    private readonly SkillSnapContext _context;
    private readonly PortfolioAccessService _access;
    private readonly PortfolioCacheService _cache;

    public ProfilesController(SkillSnapContext context, PortfolioAccessService access, PortfolioCacheService cache)
    {
        _context = context;
        _access = access;
        _cache = cache;
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileResponse>> GetProfile(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid profile id",
                Detail = "Profile id must be greater than 0.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        ProfileResponse? profile = await _cache.GetOrCreateAsync(
            PortfolioCacheKeys.Profile(id),
            async () => await _context.PortfolioUsers
                .AsNoTracking()
                .Where(portfolioUser => portfolioUser.Id == id)
                .Select(portfolioUser => new ProfileResponse
                {
                    Id = portfolioUser.Id,
                    Name = portfolioUser.Name,
                    Bio = portfolioUser.Bio,
                    ProfileImageUrl = portfolioUser.ProfileImageUrl,
                    Projects = portfolioUser.Projects
                        .OrderBy(project => project.Title)
                        .Select(project => new ProjectResponse
                        {
                            Id = project.Id,
                            Title = project.Title,
                            Description = project.Description,
                            ImageUrl = project.ImageUrl,
                            PortfolioUserId = project.PortfolioUserId
                        })
                        .ToList(),
                    Skills = portfolioUser.Skills
                        .OrderBy(skill => skill.Name)
                        .Select(skill => new SkillResponse
                        {
                            Id = skill.Id,
                            Name = skill.Name,
                            Level = skill.Level,
                            PortfolioUserId = skill.PortfolioUserId
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken),
            HttpContext);

        if (profile is null)
        {
            return NotFound();
        }

        return Ok(profile);
    }

    [HttpPut("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProfileResponse>> UpdateProfile(
        int id,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        PortfolioUser? profile = await _context.PortfolioUsers
            .Include(user => user.Projects)
            .Include(user => user.Skills)
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        AccessDecision access = await _access.EnsureCanModifyPortfolioAsync(User, profile.Id, cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        string name = request.Name.Trim();
        bool duplicateName = await _context.PortfolioUsers
            .AsNoTracking()
            .AnyAsync(
                user => user.Name == name && user.Id != profile.Id,
                cancellationToken);
        if (duplicateName)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate profile name",
                Detail = $"A portfolio named '{name}' already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        profile.Name = name;
        profile.Bio = request.Bio.Trim();
        profile.ProfileImageUrl = request.ProfileImageUrl.Trim();
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();

        return Ok(PortfolioMapper.ToResponse(profile));
    }
}
