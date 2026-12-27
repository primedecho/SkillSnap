using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

    public SkillsController(SkillSnapContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SkillResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SkillResponse>>> GetSkills(CancellationToken cancellationToken)
    {
        List<Skill> skills = await _context.Skills
            .AsNoTracking()
            .OrderBy(skill => skill.Id)
            .ToListAsync(cancellationToken);

        return Ok(skills.Select(PortfolioMapper.ToResponse).ToList());
    }

    [HttpPost]
    [ProducesResponseType(typeof(SkillResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillResponse>> CreateSkill(
        CreateSkillRequest request,
        CancellationToken cancellationToken)
    {
        bool userExists = await _context.PortfolioUsers
            .AnyAsync(user => user.Id == request.PortfolioUserId, cancellationToken);

        if (!userExists)
        {
            ModelState.AddModelError(
                nameof(request.PortfolioUserId),
                $"Portfolio user {request.PortfolioUserId} was not found.");
            return ValidationProblem(ModelState);
        }

        if (!SkillLevels.TryNormalize(request.Level, out string level))
        {
            ModelState.AddModelError(nameof(request.Level), "Level must be Beginner, Intermediate, Advanced, or Expert.");
            return ValidationProblem(ModelState);
        }

        string name = request.Name.Trim();
        bool duplicateName = await _context.Skills.AnyAsync(
            skill => skill.PortfolioUserId == request.PortfolioUserId && skill.Name == name,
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
            PortfolioUserId = request.PortfolioUserId
        };

        _context.Skills.Add(skill);
        await _context.SaveChangesAsync(cancellationToken);

        SkillResponse response = PortfolioMapper.ToResponse(skill);
        return Created($"/api/skills/{skill.Id}", response);
    }
}
