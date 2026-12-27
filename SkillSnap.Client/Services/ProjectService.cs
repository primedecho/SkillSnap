using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

public sealed class ProjectService
{
    private readonly SkillSnapApiClient _apiClient;

    public ProjectService(SkillSnapApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResult<List<PortfolioProject>>> GetProjectsAsync(CancellationToken cancellationToken = default)
    {
        return _apiClient.GetAsync<List<PortfolioProject>>("api/projects", cancellationToken);
    }

    public Task<ApiResult<PortfolioProject>> AddProjectAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.PostAsync<CreateProjectRequest, PortfolioProject>("api/projects", request, cancellationToken);
    }
}
