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
    private UserSession? _cachedSession;
    private bool _loaded;

    public UserSessionService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public event Action? SessionChanged;

    public async Task<UserSession?> GetSessionAsync()
    {
        if (_cachedSession is not null && !await IsSessionInvalidAsync(_cachedSession))
        {
            return _cachedSession;
        }

        if (!_loaded || _cachedSession is null)
        {
            await LoadAsync();
        }

        if (_cachedSession is null)
        {
            return null;
        }

        if (await IsSessionInvalidAsync(_cachedSession))
        {
            await ClearAsync(notify: false);
            return null;
        }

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

        _cachedSession = new UserSession
        {
            Token = response.Token,
            ExpiresAt = expiresAt,
            Email = string.IsNullOrWhiteSpace(response.Email) ? tokenInfo.Email ?? string.Empty : response.Email,
            Roles = response.Roles.Count > 0 ? response.Roles : tokenInfo.Roles,
            PortfolioUserId = response.PortfolioUserId ?? tokenInfo.PortfolioUserId
        };
        _loaded = true;

        await SetStorageItemAsync(JsonSerializer.Serialize(_cachedSession, JsonOptions));
        SessionChanged?.Invoke();
    }

    public async Task ClearAsync(bool notify = true)
    {
        _cachedSession = null;
        _loaded = true;
        await RemoveStorageItemAsync();
        if (notify)
        {
            SessionChanged?.Invoke();
        }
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
        }
        catch (JsonException)
        {
            _cachedSession = null;
            await RemoveStorageItemAsync();
        }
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
}
