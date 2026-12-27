using SkillSnap.Client.Auth;
using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

public sealed class AuthService
{
    private readonly SkillSnapApiClient _apiClient;
    private readonly UserSessionService _sessionService;
    private readonly PortfolioStateService _portfolioState;
    private readonly CustomAuthenticationStateProvider _authenticationStateProvider;

    public AuthService(
        SkillSnapApiClient apiClient,
        UserSessionService sessionService,
        PortfolioStateService portfolioState,
        CustomAuthenticationStateProvider authenticationStateProvider)
    {
        _apiClient = apiClient;
        _sessionService = sessionService;
        _portfolioState = portfolioState;
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ApiResult<AuthResponse> result = await _apiClient.PostAsync<object, AuthResponse>(
            "api/auth/register",
            new
            {
                request.Email,
                request.Password,
                request.DisplayName
            },
            cancellationToken);

        return await CompleteAuthenticationAsync(result);
    }

    public async Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        ApiResult<AuthResponse> result = await _apiClient.PostAsync<LoginRequest, AuthResponse>(
            "api/auth/login",
            request,
            cancellationToken);

        return await CompleteAuthenticationAsync(result);
    }

    public async Task LogoutAsync()
    {
        await _sessionService.ClearAsync();
        _portfolioState.Clear();
        _authenticationStateProvider.NotifyAuthenticationStateChanged();
    }

    public Task<UserSession?> GetSessionAsync() => _sessionService.GetSessionAsync();

    private async Task<ApiResult<AuthResponse>> CompleteAuthenticationAsync(ApiResult<AuthResponse> result)
    {
        if (!result.IsSuccess || result.Value is null)
        {
            return result;
        }

        try
        {
            await _sessionService.SetSessionAsync(result.Value);
            _portfolioState.Clear();
            _authenticationStateProvider.NotifyAuthenticationStateChanged();
            return result;
        }
        catch (InvalidOperationException ex)
        {
            await _sessionService.ClearAsync();
            _portfolioState.Clear();
            return ApiResult<AuthResponse>.Fail(ex.Message);
        }
    }
}
