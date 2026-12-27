using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using SkillSnap.Client.Models;
using SkillSnap.Client.Services;

namespace SkillSnap.Client.Auth;

public sealed class CustomAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly UserSessionService _sessionService;

    public CustomAuthenticationStateProvider(UserSessionService sessionService)
    {
        _sessionService = sessionService;
        _sessionService.SessionChanged += HandleSessionChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return CreateAuthenticationStateAsync();
    }

    public void NotifyAuthenticationStateChanged()
    {
        NotifyAuthenticationStateChanged(CreateAuthenticationStateAsync());
    }

    private async Task<AuthenticationState> CreateAuthenticationStateAsync()
    {
        UserSession? session = await _sessionService.GetSessionAsync();
        if (session is null)
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, session.Email),
            new(ClaimTypes.Email, session.Email)
        };

        if (!string.IsNullOrWhiteSpace(session.UserId))
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, session.UserId));
        }

        if (session.PortfolioUserId is int portfolioUserId)
        {
            claims.Add(new Claim("portfolio_user_id", portfolioUserId.ToString()));
        }

        claims.AddRange(session.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, authenticationType: "jwt");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    private void HandleSessionChanged()
    {
        NotifyAuthenticationStateChanged();
    }
}
