using SkillSnap.Client.Models;

namespace SkillSnap.Client.Services;

/// <summary>
/// Shares portfolio DTOs loaded from the API so components do not repeat the same reads.
/// SQLite through SkillSnap.Api remains the durable source of truth.
/// </summary>
public sealed class PortfolioStateService : IDisposable
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    private readonly ProfileService _profileService;
    private readonly UserSessionService _sessionService;
    private readonly Dictionary<int, CacheEntry> _profiles = [];
    private readonly Dictionary<int, Task<ApiResult<PortfolioProfile>>> _inflight = [];
    private readonly object _gate = new();
    private string? _cacheOwnerUserId;

    public PortfolioStateService(ProfileService profileService, UserSessionService sessionService)
    {
        _profileService = profileService;
        _sessionService = sessionService;
        _sessionService.SessionChanged += HandleSessionChanged;
    }

    public event Action? StateChanged;

    public async Task<ApiResult<PortfolioProfile>> GetProfileAsync(
        int profileId,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        await AlignWithSessionAsync();

        if (!forceRefresh && TryGetFresh(profileId, out PortfolioProfile? cached) && cached is not null)
        {
            return ApiResult<PortfolioProfile>.Ok(cached);
        }

        Task<ApiResult<PortfolioProfile>> loadTask;
        lock (_gate)
        {
            if (!forceRefresh && _inflight.TryGetValue(profileId, out Task<ApiResult<PortfolioProfile>>? existing))
            {
                loadTask = existing;
            }
            else
            {
                loadTask = LoadProfileAsync(profileId, cancellationToken);
                _inflight[profileId] = loadTask;
            }
        }

        try
        {
            return await loadTask;
        }
        finally
        {
            lock (_gate)
            {
                if (_inflight.TryGetValue(profileId, out Task<ApiResult<PortfolioProfile>>? current)
                    && ReferenceEquals(current, loadTask))
                {
                    _inflight.Remove(profileId);
                }
            }
        }
    }

    public Task<ApiResult<PortfolioProfile>> RefreshProfileAsync(
        int profileId,
        CancellationToken cancellationToken = default)
    {
        return GetProfileAsync(profileId, forceRefresh: true, cancellationToken);
    }

    public void ReplaceProfile(PortfolioProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        lock (_gate)
        {
            _profiles[profile.Id] = new CacheEntry(profile, DateTimeOffset.UtcNow);
        }

        StateChanged?.Invoke();
    }

    public void Clear()
    {
        lock (_gate)
        {
            _profiles.Clear();
            _inflight.Clear();
            _cacheOwnerUserId = null;
        }

        StateChanged?.Invoke();
    }

    public void Dispose()
    {
        _sessionService.SessionChanged -= HandleSessionChanged;
    }

    private async Task<ApiResult<PortfolioProfile>> LoadProfileAsync(int profileId, CancellationToken cancellationToken)
    {
        ApiResult<PortfolioProfile> result = await _profileService.GetProfileAsync(profileId, cancellationToken);
        if (result.IsSuccess && result.Value is not null)
        {
            lock (_gate)
            {
                _profiles[profileId] = new CacheEntry(result.Value, DateTimeOffset.UtcNow);
            }

            StateChanged?.Invoke();
        }

        return result;
    }

    private bool TryGetFresh(int profileId, out PortfolioProfile? profile)
    {
        lock (_gate)
        {
            if (_profiles.TryGetValue(profileId, out CacheEntry? entry)
                && DateTimeOffset.UtcNow - entry.LoadedAt < CacheDuration)
            {
                profile = entry.Profile;
                return true;
            }
        }

        profile = null;
        return false;
    }

    private async Task AlignWithSessionAsync()
    {
        UserSession? session = await _sessionService.GetSessionAsync();
        string? userId = session?.UserId;
        bool changed;
        lock (_gate)
        {
            changed = !string.Equals(_cacheOwnerUserId, userId, StringComparison.Ordinal);
            if (changed)
            {
                _profiles.Clear();
                _inflight.Clear();
                _cacheOwnerUserId = userId;
            }
        }

        if (changed)
        {
            _sessionService.ClearEditingStateIfNotOwnedByCurrentUser();
            StateChanged?.Invoke();
        }
    }

    private void HandleSessionChanged()
    {
        Clear();
        _sessionService.ClearEditingStateIfNotOwnedByCurrentUser();
    }

    private sealed record CacheEntry(PortfolioProfile Profile, DateTimeOffset LoadedAt);
}
