using System.Net.Http.Headers;
using SkillSnap.Client.Services;

namespace SkillSnap.Client.Auth;

public sealed class ApiAuthorizationHandler : DelegatingHandler
{
    private readonly UserSessionService _sessionService;
    private readonly Uri[] _apiOrigins;

    public ApiAuthorizationHandler(UserSessionService sessionService, IConfiguration configuration)
    {
        _sessionService = sessionService;
        _apiOrigins =
        [
            ..new[] { configuration["ApiBaseUrl"], configuration["ApiBaseUrlHttps"] }
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .Select(url => new Uri(url!))
        ];

        if (_apiOrigins.Length == 0)
        {
            throw new InvalidOperationException("The SkillSnap API base URL is missing from application settings.");
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (IsSkillSnapApiRequest(request.RequestUri))
        {
            string? token = await _sessionService.GetValidAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
        else
        {
            request.Headers.Authorization = null;
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private bool IsSkillSnapApiRequest(Uri? requestUri)
    {
        if (requestUri is null)
        {
            return false;
        }

        if (!requestUri.IsAbsoluteUri)
        {
            return true;
        }

        return _apiOrigins.Any(origin =>
            string.Equals(requestUri.Scheme, origin.Scheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(requestUri.Host, origin.Host, StringComparison.OrdinalIgnoreCase)
            && requestUri.Port == origin.Port);
    }
}
