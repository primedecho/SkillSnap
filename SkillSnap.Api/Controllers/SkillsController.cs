using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Caching;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;
using SkillSnap.Api.Validation;

namespace SkillSnap.Api.Controllers;

[ApiController]
[Route("api/skills")]
public class SkillsController : ControllerBase
{
    private readonly SkillSnapContext _context;
    private readonly PortfolioAccessService _access;
    private readonly PortfolioCacheService _cache;

    public SkillsController(SkillSnapContext context, PortfolioAccessService access, PortfolioCacheService cache)
    {
        _context = context;
        _access = access;
        _cache = cache;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SkillResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<SkillResponse>>> GetSkills(
        [FromQuery] int? portfolioUserId,
        [FromQuery] string? level,
        CancellationToken cancellationToken)
    {
        if (portfolioUserId is <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid portfolio user id",
                Detail = "Portfolio user id must be greater than 0.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        string? normalizedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (!SkillLevels.TryNormalize(level, out normalizedLevel))
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid skill level",
                    Detail = "Level must be Beginner, Intermediate, Advanced, or Expert.",
                    Status = StatusCodes.Status400BadRequest
                });
            }
        }

        string cacheKey = portfolioUserId is null && normalizedLevel is null
            ? PortfolioCacheKeys.SkillsAll
            : PortfolioCacheKeys.SkillsForPortfolio(portfolioUserId, normalizedLevel);

        List<SkillResponse> skills = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                IQueryable<Skill> query = _context.Skills.AsNoTracking();
                if (portfolioUserId is int filterId)
                {
                    query = query.Where(skill => skill.PortfolioUserId == filterId);
                }

                if (normalizedLevel is not null)
                {
                    query = query.Where(skill => skill.Level == normalizedLevel);
                }

                return await query
                    .OrderBy(skill => skill.Id)
                    .Select(skill => new SkillResponse
                    {
                        Id = skill.Id,
                        Name = skill.Name,
                        Level = skill.Level,
                        PortfolioUserId = skill.PortfolioUserId
                    })
                    .ToListAsync(cancellationToken);
            },
            HttpContext) ?? [];

        return Ok(skills);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SkillResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SkillResponse>> GetSkill(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid skill id",
                Detail = "Skill id must be greater than 0.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        SkillResponse? skill = await _cache.GetOrCreateAsync(
            PortfolioCacheKeys.SkillById(id),
            async () => await _context.Skills
                .AsNoTracking()
                .Where(item => item.Id == id)
                .Select(item => new SkillResponse
                {
                    Id = item.Id,
                    Name = item.Name,
                    Level = item.Level,
                    PortfolioUserId = item.PortfolioUserId
                })
                .FirstOrDefaultAsync(cancellationToken),
            HttpContext);
        if (skill is null)
        {
            return NotFound();
        }

        return Ok(skill);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(SkillResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillResponse>> CreateSkill(
        CreateSkillRequest request,
        CancellationToken cancellationToken)
    {
        AccessDecision access = await _access.ResolveCreateTargetAsync(
            User,
            request.PortfolioUserId,
            cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        if (!SkillLevels.TryNormalize(request.Level, out string level))
        {
            ModelState.AddModelError(nameof(request.Level), "Level must be Beginner, Intermediate, Advanced, or Expert.");
            return ValidationProblem(ModelState);
        }

        string name = request.Name.Trim();
        bool duplicateName = await _context.Skills
            .AsNoTracking()
            .AnyAsync(
                skill => skill.PortfolioUserId == access.PortfolioUserId && skill.Name == name,
                cancellationToken);

        if (duplicateName)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate skill name",
                Detail = $"A skill named '{name}' already exists for this portfolio.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var skill = new Skill
        {
            Name = name,
            Level = level,
            PortfolioUserId = access.PortfolioUserId
        };

        _context.Skills.Add(skill);
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();

        SkillResponse response = PortfolioMapper.ToResponse(skill);
        return Created($"/api/skills/{skill.Id}", response);
    }

    [HttpPut("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(SkillResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillResponse>> UpdateSkill(
        int id,
        UpdateSkillRequest request,
        CancellationToken cancellationToken)
    {
        Skill? skill = await _context.Skills.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (skill is null)
        {
            return NotFound();
        }

        AccessDecision access = await _access.EnsureCanModifyPortfolioAsync(
            User,
            skill.PortfolioUserId,
            cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        if (!SkillLevels.TryNormalize(request.Level, out string level))
        {
            ModelState.AddModelError(nameof(request.Level), "Level must be Beginner, Intermediate, Advanced, or Expert.");
            return ValidationProblem(ModelState);
        }

        string name = request.Name.Trim();
        bool duplicateName = await _context.Skills
            .AsNoTracking()
            .AnyAsync(
                item => item.PortfolioUserId == skill.PortfolioUserId && item.Name == name && item.Id != skill.Id,
                cancellationToken);
        if (duplicateName)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate skill name",
                Detail = $"A skill named '{name}' already exists for this portfolio.",
                Status = StatusCodes.Status409Conflict
            });
        }

        skill.Name = name;
        skill.Level = level;
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();

        return Ok(PortfolioMapper.ToResponse(skill));
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSkill(int id, CancellationToken cancellationToken)
    {
        Skill? skill = await _context.Skills.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (skill is null)
        {
            return NotFound();
        }

        AccessDecision access = await _access.EnsureCanModifyPortfolioAsync(
            User,
            skill.PortfolioUserId,
            cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        _context.Skills.Remove(skill);
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();
        return NoContent();
    }
}
