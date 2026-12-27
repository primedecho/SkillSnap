using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Auth;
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

    public SkillsController(SkillSnapContext context, PortfolioAccessService access)
    {
        _context = context;
        _access = access;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SkillResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SkillResponse>>> GetSkills(CancellationToken cancellationToken)
    {
        List<Skill> skills = await _context.Skills
            .AsNoTracking()
            .OrderBy(skill => skill.Id)
            .ToListAsync(cancellationToken);

        return Ok(skills.Select(PortfolioMapper.ToResponse).ToList());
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

        Skill? skill = await _context.Skills
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (skill is null)
        {
            return NotFound();
        }

        return Ok(PortfolioMapper.ToResponse(skill));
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
        bool duplicateName = await _context.Skills.AnyAsync(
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
        bool duplicateName = await _context.Skills.AnyAsync(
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
        return NoContent();
    }
}
