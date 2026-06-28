using System.Text.Json.Serialization;

namespace SportInsight.API.Contracts;

/// <summary>
/// Standard response envelope wrapping every API response:
/// <c>{ success, data, error, meta }</c>.
/// </summary>
public class ApiResponse
{
    public bool Success { get; init; }

    public object? Data { get; init; }

    public ApiError? Error { get; init; }

    public ApiMeta Meta { get; init; } = new();

    public static ApiResponse Ok(object? data, string requestId) =>
        new()
        {
            Success = true,
            Data = data,
            Error = null,
            Meta = new ApiMeta { RequestId = requestId },
        };

    public static ApiResponse Fail(
        string code,
        string message,
        ApiErrorDetails? details,
        string requestId
    ) =>
        new()
        {
            Success = false,
            Data = null,
            Error = new ApiError
            {
                Code = code,
                Message = message,
                Details = details,
            },
            Meta = new ApiMeta { RequestId = requestId },
        };
}

public class ApiError
{
    public string Code { get; init; } = "";

    public string Message { get; init; } = "";

    public ApiErrorDetails? Details { get; init; }
}

public class ApiErrorDetails
{
    public IReadOnlyList<ApiFieldError> Errors { get; init; } = new List<ApiFieldError>();
}

public class ApiFieldError
{
    public string Field { get; init; } = "";

    public string Message { get; init; } = "";

    public string Type { get; init; } = "";
}

public class ApiMeta
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; init; } = "";
}

/// <summary>Stable error codes used in <see cref="ApiError.Code"/>.</summary>
public static class ApiErrorCodes
{
    public const string Validation = "VALIDATION_ERROR";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string Internal = "INTERNAL_ERROR";
    public const string RateLimited = "RATE_LIMITED";
}
