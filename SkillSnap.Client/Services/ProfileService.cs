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

    public Task<ApiResult<PortfolioProfile>> UpdateProfileAsync(
        int id,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.PutAsync<UpdateProfileRequest, PortfolioProfile>($"api/profiles/{id}", request, cancellationToken);
    }
}
