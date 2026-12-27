using System.Text.Json;
using Microsoft.JSInterop;
using SkillSnap.Client.Auth;
using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

public sealed class UserSessionService
{
    public const string StorageKey = "skillsnap.auth.session";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IJSRuntime _jsRuntime;
    private readonly EditingState _editingState = new();
    private UserSession? _cachedSession;
    private bool _loaded;

    public UserSessionService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public event Action? SessionChanged;

    public event Action? StateChanged;

    public string? CurrentUserId => string.IsNullOrWhiteSpace(_cachedSession?.UserId) ? null : _cachedSession.UserId;

    public int? CurrentPortfolioProfileId => _cachedSession?.PortfolioUserId;

    public IReadOnlyList<string> CurrentRoles => _cachedSession?.Roles ?? [];

    public EditingState EditingState => _editingState;

    public int? SelectedProjectId =>
        _editingState.SelectedProjectProfileId is int ? _editingState.SelectedProjectId : null;

    public async Task<UserSession?> GetSessionAsync()
    {
        if (_cachedSession is not null && !await IsSessionInvalidAsync(_cachedSession))
        {
            HydrateIdentity(_cachedSession);
            ClearEditingStateIfNotOwnedByCurrentUser();
            return _cachedSession;
        }

        if (!_loaded || _cachedSession is null)
        {
            await LoadAsync();
        }

        if (_cachedSession is null)
        {
            ClearPrivateState(notify: false);
            return null;
        }

        if (await IsSessionInvalidAsync(_cachedSession))
        {
            await ClearAsync(notify: false);
            return null;
        }

        HydrateIdentity(_cachedSession);
        ClearEditingStateIfNotOwnedByCurrentUser();
        return _cachedSession;
    }

    public async Task<string?> GetValidAccessTokenAsync()
    {
        UserSession? session = await GetSessionAsync();
        return session?.Token;
    }

    public async Task SetSessionAsync(AuthResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.Token) || !JwtTokenReader.TryRead(response.Token, out JwtTokenInfo tokenInfo))
        {
            await ClearAsync();
            throw new InvalidOperationException("The API returned an invalid access token.");
        }

        DateTimeOffset expiresAt = tokenInfo.ExpiresAt ?? response.ExpiresAt;
        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            await ClearAsync();
            throw new InvalidOperationException("The API returned an expired access token.");
        }

        string? previousUserId = _cachedSession?.UserId;
        int? previousPortfolioId = _cachedSession?.PortfolioUserId;

        _cachedSession = new UserSession
        {
            Token = response.Token,
            ExpiresAt = expiresAt,
            Email = string.IsNullOrWhiteSpace(response.Email) ? tokenInfo.Email ?? string.Empty : response.Email,
            UserId = tokenInfo.UserId ?? string.Empty,
            Roles = response.Roles.Count > 0 ? response.Roles : tokenInfo.Roles,
            PortfolioUserId = response.PortfolioUserId ?? tokenInfo.PortfolioUserId
        };
        _loaded = true;

        if (!string.Equals(previousUserId, _cachedSession.UserId, StringComparison.Ordinal)
            || previousPortfolioId != _cachedSession.PortfolioUserId)
        {
            ClearPrivateState(notify: false);
        }

        await SetStorageItemAsync(JsonSerializer.Serialize(_cachedSession, JsonOptions));
        NotifySessionChanged();
    }

    public async Task ClearAsync(bool notify = true)
    {
        _cachedSession = null;
        _loaded = true;
        ClearPrivateState(notify: false);
        await RemoveStorageItemAsync();
        if (notify)
        {
            NotifySessionChanged();
        }
        else
        {
            StateChanged?.Invoke();
        }
    }

    public void SelectProject(int profileId, int projectId)
    {
        _editingState.SelectedProjectProfileId = profileId;
        _editingState.SelectedProjectId = projectId;
        StateChanged?.Invoke();
    }

    public bool CanEditProfile(int profileId)
    {
        return CurrentPortfolioProfileId == profileId && !string.IsNullOrWhiteSpace(CurrentUserId);
    }

    public bool TryBeginProjectEdit(int profileId, int projectId, UpdateProjectRequest draft)
    {
        if (!CanEditProfile(profileId))
        {
            ClearPrivateState();
            return false;
        }

        BindEditingOwner(profileId);
        _editingState.PendingDeleteProjectId = null;
        _editingState.PendingDeleteSkillId = null;
        _editingState.EditingSkillId = null;
        _editingState.SkillDraft = null;
        _editingState.EditingProjectId = projectId;
        _editingState.ProjectDraft = Clone(draft);
        _editingState.SelectedProjectProfileId = profileId;
        _editingState.SelectedProjectId = projectId;
        StateChanged?.Invoke();
        return true;
    }

    public bool TryBeginSkillEdit(int profileId, int skillId, UpdateSkillRequest draft)
    {
        if (!CanEditProfile(profileId))
        {
            ClearPrivateState();
            return false;
        }

        BindEditingOwner(profileId);
        _editingState.PendingDeleteProjectId = null;
        _editingState.PendingDeleteSkillId = null;
        _editingState.EditingProjectId = null;
        _editingState.ProjectDraft = null;
        _editingState.EditingSkillId = skillId;
        _editingState.SkillDraft = Clone(draft);
        StateChanged?.Invoke();
        return true;
    }

    public bool TryBeginProjectDelete(int profileId, int projectId)
    {
        if (!CanEditProfile(profileId))
        {
            ClearPrivateState();
            return false;
        }

        BindEditingOwner(profileId);
        CancelProjectEdit(notify: false);
        CancelSkillEdit(notify: false);
        _editingState.PendingDeleteSkillId = null;
        _editingState.PendingDeleteProjectId = projectId;
        StateChanged?.Invoke();
        return true;
    }

    public bool TryBeginSkillDelete(int profileId, int skillId)
    {
        if (!CanEditProfile(profileId))
        {
            ClearPrivateState();
            return false;
        }

        BindEditingOwner(profileId);
        CancelProjectEdit(notify: false);
        CancelSkillEdit(notify: false);
        _editingState.PendingDeleteProjectId = null;
        _editingState.PendingDeleteSkillId = skillId;
        StateChanged?.Invoke();
        return true;
    }

    public void RememberProfileDraft(int profileId, UpdateProfileRequest draft)
    {
        if (!CanEditProfile(profileId))
        {
            return;
        }

        BindEditingOwner(profileId);
        _editingState.IsEditingProfile = true;
        _editingState.ProfileDraft = Clone(draft);
    }

    public void CancelProjectEdit(bool notify = true)
    {
        _editingState.EditingProjectId = null;
        _editingState.ProjectDraft = null;
        if (notify)
        {
            StateChanged?.Invoke();
        }
    }

    public void CancelSkillEdit(bool notify = true)
    {
        _editingState.EditingSkillId = null;
        _editingState.SkillDraft = null;
        if (notify)
        {
            StateChanged?.Invoke();
        }
    }

    public void CancelDeletes(bool notify = true)
    {
        _editingState.PendingDeleteProjectId = null;
        _editingState.PendingDeleteSkillId = null;
        if (notify)
        {
            StateChanged?.Invoke();
        }
    }

    public void ClearPrivateState(bool notify = true)
    {
        bool hadState = _editingState.HasPrivateEditingData
            || _editingState.SelectedProjectId is not null
            || _editingState.OwnerUserId is not null;
        _editingState.Clear();
        if (notify && hadState)
        {
            StateChanged?.Invoke();
        }
    }

    public void ClearEditingStateIfNotOwnedByCurrentUser()
    {
        if (!_editingState.HasPrivateEditingData && _editingState.OwnerUserId is null)
        {
            return;
        }

        bool owned = !string.IsNullOrWhiteSpace(CurrentUserId)
            && string.Equals(_editingState.OwnerUserId, CurrentUserId, StringComparison.Ordinal)
            && _editingState.OwnerPortfolioProfileId == CurrentPortfolioProfileId;

        if (!owned)
        {
            ClearPrivateState();
        }
    }

    public bool IsEditingOwnedByCurrentUser(int profileId)
    {
        return CanEditProfile(profileId)
            && string.Equals(_editingState.OwnerUserId, CurrentUserId, StringComparison.Ordinal)
            && _editingState.OwnerPortfolioProfileId == profileId;
    }

    private void BindEditingOwner(int profileId)
    {
        _editingState.OwnerUserId = CurrentUserId;
        _editingState.OwnerPortfolioProfileId = profileId;
    }

    private async Task LoadAsync()
    {
        _loaded = true;
        string? json = await GetStorageItemAsync();
        if (string.IsNullOrWhiteSpace(json))
        {
            _cachedSession = null;
            return;
        }

        try
        {
            _cachedSession = JsonSerializer.Deserialize<UserSession>(json, JsonOptions);
            if (_cachedSession is not null)
            {
                HydrateIdentity(_cachedSession);
            }
        }
        catch (JsonException)
        {
            _cachedSession = null;
            await RemoveStorageItemAsync();
        }
    }

    private static void HydrateIdentity(UserSession session)
    {
        if (!JwtTokenReader.TryRead(session.Token, out JwtTokenInfo tokenInfo))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(session.UserId))
        {
            session.UserId = tokenInfo.UserId ?? string.Empty;
        }

        if (session.PortfolioUserId is null)
        {
            session.PortfolioUserId = tokenInfo.PortfolioUserId;
        }

        if (session.Roles.Count == 0 && tokenInfo.Roles.Count > 0)
        {
            session.Roles = tokenInfo.Roles;
        }
    }

    private void NotifySessionChanged()
    {
        SessionChanged?.Invoke();
        StateChanged?.Invoke();
    }

    private async Task<string?> GetStorageItemAsync()
    {
        try
        {
            return await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            return _cachedSession is null ? null : JsonSerializer.Serialize(_cachedSession, JsonOptions);
        }
        catch (InvalidOperationException)
        {
            return _cachedSession is null ? null : JsonSerializer.Serialize(_cachedSession, JsonOptions);
        }
    }

    private async Task SetStorageItemAsync(string value)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, value);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task RemoveStorageItemAsync()
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static Task<bool> IsSessionInvalidAsync(UserSession session)
    {
        if (string.IsNullOrWhiteSpace(session.Token) || session.IsExpired)
        {
            return Task.FromResult(true);
        }

        if (!JwtTokenReader.TryRead(session.Token, out JwtTokenInfo tokenInfo) || tokenInfo.IsExpired)
        {
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    private static UpdateProjectRequest Clone(UpdateProjectRequest draft) => new()
    {
        Title = draft.Title,
        Description = draft.Description,
        ImageUrl = draft.ImageUrl
    };

    private static UpdateSkillRequest Clone(UpdateSkillRequest draft) => new()
    {
        Name = draft.Name,
        Level = draft.Level
    };

    private static UpdateProfileRequest Clone(UpdateProfileRequest draft) => new()
    {
        Name = draft.Name,
        Bio = draft.Bio,
        ProfileImageUrl = draft.ProfileImageUrl
    };
}
