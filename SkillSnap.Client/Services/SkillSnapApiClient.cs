using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SkillSnap.Client.Services;

public sealed class SkillSnapApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UserSessionService _sessionService;
    private readonly ApiRequestCounter _requestCounter;

    public SkillSnapApiClient(
        IHttpClientFactory httpClientFactory,
        UserSessionService sessionService,
        ApiRequestCounter requestCounter)
    {
        _httpClientFactory = httpClientFactory;
        _sessionService = sessionService;
        _requestCounter = requestCounter;
    }

    public Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(path, client => client.GetAsync(path, cancellationToken), cancellationToken);
    }

    public Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<TResponse>(
            path,
            client => client.PostAsJsonAsync(path, body, JsonOptions, cancellationToken),
            cancellationToken);
    }

    public Task<ApiResult<TResponse>> PutAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<TResponse>(
            path,
            client => client.PutAsJsonAsync(path, body, JsonOptions, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResult<bool>> DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        try
        {
            _requestCounter.Increment();
            using HttpResponseMessage response = await CreateClient().DeleteAsync(path, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized && !IsCredentialEndpoint(path))
                {
                    await _sessionService.ClearAsync();
                }

                return ApiResult<bool>.Fail(
                    await ReadErrorAsync(response, cancellationToken),
                    (int)response.StatusCode);
            }

            return ApiResult<bool>.Ok(true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<bool>.Fail("The SkillSnap API request timed out. Try again.");
        }
        catch (HttpRequestException)
        {
            return ApiResult<bool>.Fail("The SkillSnap API is unavailable. Start SkillSnap.Api and refresh the page.");
        }
    }

    private HttpClient CreateClient() => _httpClientFactory.CreateClient("SkillSnapApi");

    private async Task<ApiResult<T>> SendAsync<T>(
        string path,
        Func<HttpClient, Task<HttpResponseMessage>> send,
        CancellationToken cancellationToken)
    {
        try
        {
            _requestCounter.Increment();
            using HttpResponseMessage response = await send(CreateClient());
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized && !IsCredentialEndpoint(path))
                {
                    await _sessionService.ClearAsync();
                }

                return ApiResult<T>.Fail(
                    await ReadErrorAsync(response, cancellationToken),
                    (int)response.StatusCode);
            }

            T? payload = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            if (payload is null)
            {
                return ApiResult<T>.Fail("The API returned an empty or invalid response.", (int)response.StatusCode);
            }

            return ApiResult<T>.Ok(payload);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<T>.Fail("The SkillSnap API request timed out. Try again.");
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Fail("The SkillSnap API is unavailable. Start SkillSnap.Api and refresh the page.");
        }
        catch (JsonException)
        {
            return ApiResult<T>.Fail("The API returned a response that could not be read.");
        }
        catch (NotSupportedException)
        {
            return ApiResult<T>.Fail("The API returned a response that could not be read.");
        }
    }

    private static bool IsCredentialEndpoint(string path)
    {
        return path.Contains("api/auth/login", StringComparison.OrdinalIgnoreCase)
            || path.Contains("api/auth/register", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string fallback = response.StatusCode == HttpStatusCode.Unauthorized
            ? "Your session expired or was rejected. Sign in again."
            : $"The API request failed with status {(int)response.StatusCode}.";

        try
        {
            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            JsonElement root = document.RootElement;

            if (root.TryGetProperty("detail", out JsonElement detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString() ?? fallback;
            }

            if (root.TryGetProperty("title", out JsonElement title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString() ?? fallback;
            }

            if (root.TryGetProperty("errors", out JsonElement errors) && errors.ValueKind == JsonValueKind.Object)
            {
                string[] messages = errors.EnumerateObject()
                    .SelectMany(property => property.Value.ValueKind == JsonValueKind.Array
                        ? property.Value.EnumerateArray().Select(item => item.GetString())
                        : [])
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .Cast<string>()
                    .ToArray();

                if (messages.Length > 0)
                {
                    return string.Join(" ", messages);
                }
            }
        }
        catch (JsonException)
        {
            return fallback;
        }

        return fallback;
    }
}
