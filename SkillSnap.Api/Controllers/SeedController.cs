using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkillSnap.Api.Auth;
using SkillSnap.Api.Caching;
using SkillSnap.Api.Data;

namespace SkillSnap.Api.Controllers;

/// <summary>
/// Development-only endpoint that inserts fictional sample portfolio data.
/// </summary>
[ApiController]
[Route("api/seed")]
[Authorize(Roles = AppRoles.Admin)]
public class SeedController : ControllerBase
{
    private readonly SkillSnapContext _context;
    private readonly IHostEnvironment _environment;
    private readonly PortfolioCacheService _cache;

    public SeedController(SkillSnapContext context, IHostEnvironment environment, PortfolioCacheService cache)
    {
        _context = context;
        _environment = environment;
        _cache = cache;
    }

    /// <summary>
    /// Seeds sample profiles, projects, and skills. Existing records are left unchanged.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SeedResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<SeedResult> Seed()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        SeedResult result = DatabaseSeeder.Seed(_context);
        _cache.InvalidatePublicPortfolioData();
        return Ok(result);
    }
}
