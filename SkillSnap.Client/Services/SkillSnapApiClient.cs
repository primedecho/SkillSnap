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

    public SkillSnapApiClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(() => CreateClient().GetAsync(path, cancellationToken), cancellationToken);
    }

    public Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<TResponse>(
            () => CreateClient().PostAsJsonAsync(path, body, JsonOptions, cancellationToken),
            cancellationToken);
    }

    private HttpClient CreateClient() => _httpClientFactory.CreateClient("SkillSnapApi");

    private static async Task<ApiResult<T>> SendAsync<T>(
        Func<Task<HttpResponseMessage>> send,
        CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await send();
            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<T>.Fail(await ReadErrorAsync(response, cancellationToken));
            }

            T? payload = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            if (payload is null)
            {
                return ApiResult<T>.Fail("The API returned an empty or invalid response.");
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

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string fallback = $"The API request failed with status {(int)response.StatusCode}.";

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
