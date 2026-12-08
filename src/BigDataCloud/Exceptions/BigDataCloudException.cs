namespace BigDataCloud.Exceptions;

/// <summary>
/// Why a BigDataCloud call failed. The names are stable.
/// </summary>
public enum BigDataCloudErrorKind
{
    /// <summary>No API key, or an argument rejected before a request was sent.</summary>
    Configuration,

    /// <summary>
    /// HTTP 403 whose description is the generic
    /// "access denied or your quota limit has been exceeded" sentence.
    /// The API uses that sentence for a missing, invalid, blacklisted, or not-entitled key.
    /// A GraphQL <c>errors</c> message with the same sentence is also this kind.
    /// </summary>
    InvalidKey,

    /// <summary>
    /// The description contains both "monthly" and "reached",
    /// which is how the API reports that the monthly request allowance is used up.
    /// </summary>
    QuotaExceeded,

    /// <summary>HTTP 403 that is neither the generic key sentence nor the monthly-quota sentence.</summary>
    AccessDenied,

    /// <summary>HTTP 404.</summary>
    NotFound,

    /// <summary>Any other 4xx, including 400, 401, and 405. The API does not send HTTP 401.</summary>
    InvalidRequest,

    /// <summary>Any HTTP 5xx after retries, an unexpected redirect, or a response body that could not be decoded.</summary>
    Server,

    /// <summary>The connection failed or timed out.</summary>
    Network,
}

/// <summary>
/// Exception thrown when the client rejects a call or the BigDataCloud API returns an error.
/// The API key is never included in <see cref="Exception.Message"/> or <see cref="ResponseBody"/>.
/// </summary>
public class BigDataCloudException : Exception
{
    /// <summary>Stable classification of this failure.</summary>
    public BigDataCloudErrorKind Kind { get; }

    /// <summary>HTTP status code, when the failure came from an HTTP response.</summary>
    public int? StatusCode { get; }

    /// <summary>Raw error body, with the API key removed if it was present.</summary>
    public string? ResponseBody { get; }

    /// <summary>The <c>description</c> field from a JSON error body, when the API sent one.</summary>
    public string? Description { get; }

    /// <summary>Same value as <see cref="Description"/>. Kept so existing callers keep compiling.</summary>
    public string? ApiDescription => Description;

    /// <summary>Request path, for example <c>/data/ip-geolocation</c>.</summary>
    public string? Endpoint { get; }

    /// <summary>Creates an exception with an explicit kind.</summary>
    public BigDataCloudException(
        BigDataCloudErrorKind kind,
        string message,
        int? statusCode = null,
        string? responseBody = null,
        string? description = null,
        string? endpoint = null,
        Exception? inner = null)
        : base(message, inner)
    {
        Kind = kind;
        StatusCode = statusCode;
        ResponseBody = responseBody;
        Description = description;
        Endpoint = endpoint;
    }

    /// <summary>Creates an exception from an HTTP status. The kind is derived from the status and description.</summary>
    public BigDataCloudException(
        int statusCode,
        string message,
        string? responseBody = null,
        string? apiDescription = null)
        : this(Classify(statusCode, apiDescription), message, statusCode, responseBody, apiDescription)
    {
    }

    /// <summary>Creates an exception with an inner exception. The kind follows the status code.</summary>
    public BigDataCloudException(int statusCode, string message, Exception innerException)
        : this(Classify(statusCode, null), message, statusCode, inner: innerException)
    {
    }

    /// <summary>A failure detected before any request is sent.</summary>
    public static BigDataCloudException Configuration(string message) =>
        new(BigDataCloudErrorKind.Configuration, message);

    /// <summary>A connection failure or timeout.</summary>
    public static BigDataCloudException Network(string endpoint, Exception inner) =>
        new(
            BigDataCloudErrorKind.Network,
            $"Network error calling '{endpoint}'.",
            endpoint: endpoint,
            inner: inner);

    /// <summary>
    /// Classifies an HTTP status. HTTP 403 uses <see cref="ClassifyDenied"/>.
    /// HTTP 401 is <see cref="BigDataCloudErrorKind.InvalidRequest"/> because the API does not send it.
    /// </summary>
    public static BigDataCloudErrorKind Classify(int statusCode, string? description) => statusCode switch
    {
        404 => BigDataCloudErrorKind.NotFound,
        400 or 401 or 405 => BigDataCloudErrorKind.InvalidRequest,
        >= 500 => BigDataCloudErrorKind.Server,
        403 => ClassifyDenied(description),
        _ => BigDataCloudErrorKind.InvalidRequest,
    };

    /// <summary>
    /// Classifies a 403 description, or a GraphQL error message that uses the same sentences.
    /// Monthly quota requires both "monthly" and "reached". The generic access-denied sentence is an invalid key.
    /// Any other text is <see cref="BigDataCloudErrorKind.AccessDenied"/>.
    /// </summary>
    public static BigDataCloudErrorKind ClassifyDenied(string? description)
    {
        if (string.IsNullOrEmpty(description))
            return BigDataCloudErrorKind.AccessDenied;

        if (IsMonthlyQuota(description))
            return BigDataCloudErrorKind.QuotaExceeded;

        if (IsGenericKeyDenial(description))
            return BigDataCloudErrorKind.InvalidKey;

        return BigDataCloudErrorKind.AccessDenied;
    }

    /// <summary>
    /// Classifies a GraphQL <c>errors</c> payload. The message is checked with
    /// <see cref="ClassifyDenied"/> first, including when the HTTP status is 500.
    /// Anything else follows <see cref="Classify"/>.
    /// </summary>
    public static BigDataCloudErrorKind ClassifyGraphQl(int statusCode, string? message)
    {
        if (IsMonthlyQuota(message))
            return BigDataCloudErrorKind.QuotaExceeded;

        if (IsGenericKeyDenial(message))
            return BigDataCloudErrorKind.InvalidKey;

        return statusCode == 403
            ? BigDataCloudErrorKind.AccessDenied
            : Classify(statusCode, message);
    }

    private static bool IsMonthlyQuota(string? text) =>
        text is not null
        && text.Contains("monthly", StringComparison.OrdinalIgnoreCase)
        && text.Contains("reached", StringComparison.OrdinalIgnoreCase);

    private static bool IsGenericKeyDenial(string? text) =>
        text is not null
        && text.Contains(
            "access denied or your quota limit has been exceeded",
            StringComparison.OrdinalIgnoreCase);
}
