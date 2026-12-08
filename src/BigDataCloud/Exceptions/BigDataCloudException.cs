using System.Text.RegularExpressions;

namespace BigDataCloud.Exceptions;

/// <summary>
/// Why a BigDataCloud call failed. The names are stable.
/// </summary>
public enum BigDataCloudErrorKind
{
    /// <summary>No API key, or an argument rejected before a request was sent.</summary>
    Configuration,

    /// <summary>HTTP 403 and the description indicates a missing, invalid, or unauthorised key.</summary>
    InvalidKey,

    /// <summary>HTTP 403 and the description indicates the quota or limit was exceeded.</summary>
    QuotaExceeded,

    /// <summary>HTTP 403 whose description matches neither an invalid key nor a quota limit.</summary>
    AccessDenied,

    /// <summary>HTTP 404.</summary>
    NotFound,

    /// <summary>HTTP 400 or 405, including an IP address the API rejects, or a response that could not be decoded.</summary>
    InvalidRequest,

    /// <summary>HTTP 5xx after retries.</summary>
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
    private static readonly Regex QuotaPattern = new(
        "quota|limit|exceed",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex KeyPattern = new(
        "key|unauthori|access denied",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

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
    /// Classifies an HTTP status. 403 uses the description: quota wording wins over key wording,
    /// because the documented 403 sentence mentions both.
    /// </summary>
    public static BigDataCloudErrorKind Classify(int statusCode, string? description) => statusCode switch
    {
        404 => BigDataCloudErrorKind.NotFound,
        400 or 405 => BigDataCloudErrorKind.InvalidRequest,
        >= 500 => BigDataCloudErrorKind.Server,
        403 => ClassifyDenied(description),
        _ => BigDataCloudErrorKind.InvalidRequest,
    };

    /// <summary>Classifies a 403 description. Quota is tested first, then key wording, then access denied.</summary>
    public static BigDataCloudErrorKind ClassifyDenied(string? description)
    {
        if (string.IsNullOrEmpty(description))
            return BigDataCloudErrorKind.AccessDenied;

        if (QuotaPattern.IsMatch(description))
            return BigDataCloudErrorKind.QuotaExceeded;

        if (KeyPattern.IsMatch(description))
            return BigDataCloudErrorKind.InvalidKey;

        return BigDataCloudErrorKind.AccessDenied;
    }
}
