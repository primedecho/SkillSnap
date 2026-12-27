namespace SkillSnap.Client.Models;

/// <summary>
/// In-memory editing and selection state for the current browser session.
/// This state is never written to local storage.
/// </summary>
public sealed class EditingState
{
    public string? OwnerUserId { get; set; }

    public int? OwnerPortfolioProfileId { get; set; }

    public int? SelectedProjectId { get; set; }

    public int? SelectedProjectProfileId { get; set; }

    public int? EditingProjectId { get; set; }

    public UpdateProjectRequest? ProjectDraft { get; set; }

    public int? EditingSkillId { get; set; }

    public UpdateSkillRequest? SkillDraft { get; set; }

    public int? PendingDeleteProjectId { get; set; }

    public int? PendingDeleteSkillId { get; set; }

    public bool IsEditingProfile { get; set; }

    public UpdateProfileRequest? ProfileDraft { get; set; }

    public bool HasPrivateEditingData =>
        EditingProjectId is not null
        || EditingSkillId is not null
        || PendingDeleteProjectId is not null
        || PendingDeleteSkillId is not null
        || IsEditingProfile
        || ProjectDraft is not null
        || SkillDraft is not null
        || ProfileDraft is not null;

    public void Clear()
    {
        OwnerUserId = null;
        OwnerPortfolioProfileId = null;
        SelectedProjectId = null;
        SelectedProjectProfileId = null;
        EditingProjectId = null;
        ProjectDraft = null;
        EditingSkillId = null;
        SkillDraft = null;
        PendingDeleteProjectId = null;
        PendingDeleteSkillId = null;
        IsEditingProfile = false;
        ProfileDraft = null;
    }
}
