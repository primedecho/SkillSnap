using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly SkillSnapContext _context;

    public ProjectsController(SkillSnapContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetProjects(CancellationToken cancellationToken)
    {
        List<Project> projects = await _context.Projects
            .AsNoTracking()
            .OrderBy(project => project.Id)
            .ToListAsync(cancellationToken);

        return Ok(projects.Select(PortfolioMapper.ToResponse).ToList());
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponse>> CreateProject(
        CreateProjectRequest request,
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

        string title = request.Title.Trim();
        bool duplicateTitle = await _context.Projects.AnyAsync(
            project => project.PortfolioUserId == request.PortfolioUserId && project.Title == title,
            cancellationToken);

        if (duplicateTitle)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate project title",
                Detail = $"A project titled '{title}' already exists for this portfolio.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var project = new Project
        {
            Title = title,
            Description = request.Description.Trim(),
            ImageUrl = request.ImageUrl.Trim(),
            PortfolioUserId = request.PortfolioUserId
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync(cancellationToken);

        ProjectResponse response = PortfolioMapper.ToResponse(project);
        return Created($"/api/projects/{project.Id}", response);
    }
}
