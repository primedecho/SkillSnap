using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillSnap.Api.Contracts;
using SkillSnap.Api.Data;
using SkillSnap.Api.Models;

namespace SkillSnap.Api.Controllers;

[ApiController]
[Route("api/profiles")]
public class ProfilesController : ControllerBase
{
    private readonly SkillSnapContext _context;

    public ProfilesController(SkillSnapContext context)
    {
        _context = context;
    }

    [HttpGet("{id:int}")]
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

        PortfolioUser? user = await _context.PortfolioUsers
            .AsNoTracking()
            .Include(portfolioUser => portfolioUser.Projects)
            .Include(portfolioUser => portfolioUser.Skills)
            .FirstOrDefaultAsync(portfolioUser => portfolioUser.Id == id, cancellationToken);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(PortfolioMapper.ToResponse(user));
    }
}
