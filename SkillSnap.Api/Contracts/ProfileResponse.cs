namespace SkillSnap.Api.Contracts;

public sealed class ProfileResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    public string ProfileImageUrl { get; set; } = string.Empty;

    public IReadOnlyList<ProjectResponse> Projects { get; set; } = [];

    public IReadOnlyList<SkillResponse> Skills { get; set; } = [];
}
