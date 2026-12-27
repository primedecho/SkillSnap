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
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly SkillSnapContext _context;
    private readonly PortfolioAccessService _access;
    private readonly PortfolioCacheService _cache;

    public ProjectsController(SkillSnapContext context, PortfolioAccessService access, PortfolioCacheService cache)
    {
        _context = context;
        _access = access;
        _cache = cache;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetProjects(
        [FromQuery] int? portfolioUserId,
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

        string cacheKey = portfolioUserId is int profileId
            ? PortfolioCacheKeys.ProjectsForPortfolio(profileId)
            : PortfolioCacheKeys.ProjectsAll;

        List<ProjectResponse> projects = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                IQueryable<Project> query = _context.Projects.AsNoTracking();
                if (portfolioUserId is int filterId)
                {
                    query = query.Where(project => project.PortfolioUserId == filterId);
                }

                return await query
                    .OrderBy(project => project.Id)
                    .Select(project => new ProjectResponse
                    {
                        Id = project.Id,
                        Title = project.Title,
                        Description = project.Description,
                        ImageUrl = project.ImageUrl,
                        PortfolioUserId = project.PortfolioUserId
                    })
                    .ToListAsync(cancellationToken);
            },
            HttpContext) ?? [];

        return Ok(projects);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetProject(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid project id",
                Detail = "Project id must be greater than 0.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        ProjectResponse? project = await _cache.GetOrCreateAsync(
            PortfolioCacheKeys.ProjectById(id),
            async () => await _context.Projects
                .AsNoTracking()
                .Where(item => item.Id == id)
                .Select(item => new ProjectResponse
                {
                    Id = item.Id,
                    Title = item.Title,
                    Description = item.Description,
                    ImageUrl = item.ImageUrl,
                    PortfolioUserId = item.PortfolioUserId
                })
                .FirstOrDefaultAsync(cancellationToken),
            HttpContext);
        if (project is null)
        {
            return NotFound();
        }

        return Ok(project);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponse>> CreateProject(
        CreateProjectRequest request,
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

        string title = request.Title.Trim();
        bool duplicateTitle = await _context.Projects
            .AsNoTracking()
            .AnyAsync(
                project => project.PortfolioUserId == access.PortfolioUserId && project.Title == title,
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
            PortfolioUserId = access.PortfolioUserId
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();

        ProjectResponse response = PortfolioMapper.ToResponse(project);
        return Created($"/api/projects/{project.Id}", response);
    }

    [HttpPut("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponse>> UpdateProject(
        int id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        Project? project = await _context.Projects.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        AccessDecision access = await _access.EnsureCanModifyPortfolioAsync(
            User,
            project.PortfolioUserId,
            cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        string title = request.Title.Trim();
        bool duplicateTitle = await _context.Projects
            .AsNoTracking()
            .AnyAsync(
                item => item.PortfolioUserId == project.PortfolioUserId && item.Title == title && item.Id != project.Id,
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

        project.Title = title;
        project.Description = request.Description.Trim();
        project.ImageUrl = request.ImageUrl.Trim();
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();

        return Ok(PortfolioMapper.ToResponse(project));
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(int id, CancellationToken cancellationToken)
    {
        Project? project = await _context.Projects.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        AccessDecision access = await _access.EnsureCanModifyPortfolioAsync(
            User,
            project.PortfolioUserId,
            cancellationToken);
        if (!access.Succeeded)
        {
            return access.ToActionResult();
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync(cancellationToken);
        _cache.InvalidatePublicPortfolioData();
        return NoContent();
    }
}
