using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

public sealed class SkillService
{
    private readonly SkillSnapApiClient _apiClient;

    public SkillService(SkillSnapApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResult<List<PortfolioSkill>>> GetSkillsAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetAsync<List<PortfolioSkill>>("api/skills", cancellationToken);
    }

    public Task<ApiResult<PortfolioSkill>> GetSkillAsync(int id, CancellationToken cancellationToken = default)
    {
        return _apiClient.GetAsync<PortfolioSkill>($"api/skills/{id}", cancellationToken);
    }

    public Task<ApiResult<PortfolioSkill>> AddSkillAsync(
        CreateSkillRequest request,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.PostAsync<CreateSkillRequest, PortfolioSkill>("api/skills", request, cancellationToken);
    }

    public Task<ApiResult<PortfolioSkill>> UpdateSkillAsync(
        int id,
        UpdateSkillRequest request,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.PutAsync<UpdateSkillRequest, PortfolioSkill>($"api/skills/{id}", request, cancellationToken);
    }

    public Task<ApiResult<bool>> DeleteSkillAsync(int id, CancellationToken cancellationToken = default)
    {
        return _apiClient.DeleteAsync($"api/skills/{id}", cancellationToken);
    }
}
