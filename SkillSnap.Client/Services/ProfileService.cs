using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

public sealed class ProfileService
{
    private readonly SkillSnapApiClient _apiClient;

    public ProfileService(SkillSnapApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResult<PortfolioProfile>> GetProfileAsync(int id, CancellationToken cancellationToken = default)
    {
        return _apiClient.GetAsync<PortfolioProfile>($"api/profiles/{id}", cancellationToken);
    }
}
