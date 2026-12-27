namespace SkillSnap.Client.Services;

public sealed class ApiResult<T>
{
    private ApiResult(bool isSuccess, T? value, string? errorMessage, int? statusCode)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorMessage = errorMessage;
        StatusCode = statusCode;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? ErrorMessage { get; }

    public int? StatusCode { get; }

    public bool IsUnauthorized => StatusCode == 401;

    public static ApiResult<T> Ok(T value) => new(true, value, null, 200);

    public static ApiResult<T> Fail(string errorMessage, int? statusCode = null) =>
        new(false, default, errorMessage, statusCode);
}
