using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BigDataCloud.Exceptions;
using BigDataCloud.GraphQL;
using BigDataCloud.Models;

namespace BigDataCloud;

/// <summary>
/// Options for <see cref="BigDataCloudClient"/>.
/// </summary>
public sealed class BigDataCloudClientOptions
{
    /// <summary>
    /// API origin used when this SDK creates the HTTP client.
    /// Defaults to <see cref="BigDataCloudClient.DefaultBaseUrl"/>.
    /// Must be <c>https</c>, or <c>http</c> only for <c>localhost</c>, <c>127.0.0.1</c>, or <c>::1</c>.
    /// It must not include a path, query, or fragment. The SDK adds endpoint paths itself.
    /// Ignored when <see cref="HttpClient"/> is set. Set <see cref="System.Net.Http.HttpClient.BaseAddress"/> on that client instead.
    /// </summary>
    public string BaseUrl { get; set; } = BigDataCloudClient.DefaultBaseUrl;

    /// <summary>
    /// Timeout for one attempt, including sending the request and reading the body. Defaults to 30 seconds.
    /// The HTTP client this SDK creates uses <see cref="System.Threading.Timeout.InfiniteTimeSpan"/> so this value,
    /// not <see cref="System.Net.Http.HttpClient.Timeout"/>, covers the body.
    /// When <see cref="HttpClient"/> is supplied, that client's own timeout is left unchanged and this value is applied as well.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How many times to retry an idempotent GET after a network error, a timeout, or any HTTP 5xx.
    /// Defaults to 2, so the default is 3 attempts in total. POST requests, including GraphQL, are not retried.
    /// HTTP 429 and other 4xx responses are not retried. Redirects are not retried.
    /// Each attempt is one <see cref="System.Net.Http.HttpClient"/> call. The handler this SDK creates may open
    /// further connections inside that call when the server closes the connection before a response.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// An existing HTTP client, for example from <c>IHttpClientFactory</c>.
    /// When set, the SDK does not dispose it and does not change its base address or timeout.
    /// <see cref="System.Net.Http.HttpClient.BaseAddress"/> is required and follows the same scheme rules as <see cref="BaseUrl"/>.
    /// The supplied client's primary handler must set <c>AllowAutoRedirect</c> to <c>false</c>.
    /// .NET does not expose that setting, so the SDK cannot check it. <see cref="Timeout"/> is applied per attempt.
    /// </summary>
    public HttpClient? HttpClient { get; set; }
}

/// <summary>
/// Official .NET client for the BigDataCloud API.
/// Thread-safe. Share one instance for the lifetime of the application.
/// The API key is sent in the <c>x-bdc-key</c> header and is never placed in the query string.
/// Redirects are not followed. A 3xx response is a <see cref="BigDataCloudErrorKind.Server"/> error.
/// </summary>
[DebuggerDisplay("BigDataCloudClient")]
public sealed class BigDataCloudClient : IDisposable
{
    /// <summary>Default API origin. Paths are under <c>/data/</c> and <c>/graphql/</c>.</summary>
    public const string DefaultBaseUrl = "https://api-bdc.net";

    private readonly HttpClient _http;

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    [JsonIgnore]
    private readonly string _apiKey;

    private readonly bool _ownsHttpClient;
    private readonly int _maxRetries;
    private readonly TimeSpan _timeout;

    /// <summary>IP Geolocation endpoints.</summary>
    public IpGeolocationApi IpGeolocation { get; }

    /// <summary>Reverse Geocoding endpoints.</summary>
    public ReverseGeocodingApi ReverseGeocoding { get; }

    /// <summary>Phone and email verification endpoints.</summary>
    public VerificationApi Verification { get; }

    /// <summary>Network Engineering endpoints.</summary>
    public NetworkEngineeringApi NetworkEngineering { get; }

    /// <summary>GraphQL clients, one schema per package, plus a generic query method.</summary>
    public GraphQlClient GraphQL { get; }

    /// <summary>
    /// Base delay before the first retry. Doubles on each later attempt, with a small jitter.
    /// Tests set this to zero.
    /// </summary>
    internal TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// User-Agent sent with every request, for example <c>bigdatacloud-dotnet/2.0.0 (.NET 10.0.0)</c>.
    /// The version is the assembly version, which comes from the package version.
    /// </summary>
    public static readonly string UserAgent = BuildUserAgent();

    /// <summary>
    /// Creates a client using <c>BIGDATACLOUD_API_KEY</c>.
    /// </summary>
    /// <exception cref="BigDataCloudException">The environment variable is missing or empty. Kind is <see cref="BigDataCloudErrorKind.Configuration"/>.</exception>
    public static BigDataCloudClient FromEnvironment(BigDataCloudClientOptions? options = null)
    {
        var key = Environment.GetEnvironmentVariable("BIGDATACLOUD_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            throw BigDataCloudException.Configuration(
                "BIGDATACLOUD_API_KEY environment variable is not set.");
        }

        return options is null ? new BigDataCloudClient(key) : new BigDataCloudClient(key, options);
    }

    /// <summary>Creates a client that owns its HTTP handler.</summary>
    /// <param name="apiKey">BigDataCloud API key.</param>
    /// <param name="baseUrl">API origin. Defaults to <see cref="DefaultBaseUrl"/>.</param>
    public BigDataCloudClient(string apiKey, string? baseUrl = null)
        : this(apiKey, new BigDataCloudClientOptions
        {
            BaseUrl = string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl!,
        })
    {
    }

    /// <summary>
    /// Creates a client from options. A client created here is disposed by this instance unless
    /// <see cref="BigDataCloudClientOptions.HttpClient"/> is set.
    /// </summary>
    public BigDataCloudClient(string apiKey, BigDataCloudClientOptions options)
        : this(Prepare(apiKey, options))
    {
    }

    /// <summary>
    /// Creates a client that uses a caller-owned <see cref="HttpClient"/>, for example from <c>IHttpClientFactory</c>.
    /// Set <see cref="HttpClient.BaseAddress"/> to <see cref="DefaultBaseUrl"/>.
    /// This overload applies a 30-second timeout to each attempt, including the response body, and does not change
    /// <paramref name="httpClient"/>'s own <see cref="HttpClient.Timeout"/>. It does not dispose <paramref name="httpClient"/>.
    /// The client's primary handler must set <c>AllowAutoRedirect</c> to <c>false</c>.
    /// </summary>
    public BigDataCloudClient(string apiKey, HttpClient httpClient)
        : this(PrepareSupplied(apiKey, httpClient))
    {
    }

    /// <summary>Returns the type name. The API key is not included.</summary>
    public override string ToString() => nameof(BigDataCloudClient);

    private BigDataCloudClient(Prepared prepared)
    {
        _apiKey = prepared.ApiKey;
        _http = prepared.HttpClient;
        _ownsHttpClient = prepared.OwnsHttpClient;
        _maxRetries = prepared.MaxRetries;
        _timeout = prepared.Timeout;

        IpGeolocation = new IpGeolocationApi(this);
        ReverseGeocoding = new ReverseGeocodingApi(this);
        Verification = new VerificationApi(this);
        NetworkEngineering = new NetworkEngineeringApi(this);
        GraphQL = new GraphQlClient(this);
    }

    private readonly record struct Prepared(
        string ApiKey,
        HttpClient HttpClient,
        bool OwnsHttpClient,
        int MaxRetries,
        TimeSpan Timeout);

    private static Prepared Prepare(string apiKey, BigDataCloudClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var key = NormaliseKey(apiKey);

        if (options.MaxRetries < 0)
            throw BigDataCloudException.Configuration("maxRetries must be zero or greater.");

        RequireTimeout(options.Timeout);

        var supplied = options.HttpClient;
        HttpClient http;
        if (supplied is null)
        {
            var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl) ? DefaultBaseUrl : options.BaseUrl;
            http = CreateDefaultHttpClient(ParseBaseUrl(baseUrl, "BaseUrl"));
        }
        else
        {
            RequireSuppliedClient(supplied);
            http = supplied;
        }

        return new Prepared(key, http, supplied is null, options.MaxRetries, options.Timeout);
    }

    private static Prepared PrepareSupplied(string apiKey, HttpClient httpClient)
    {
        var key = NormaliseKey(apiKey);

        if (httpClient is null)
            throw BigDataCloudException.Configuration("HTTP client must not be null.");

        RequireSuppliedClient(httpClient);
        return new Prepared(key, httpClient, false, 2, TimeSpan.FromSeconds(30));
    }

    private static string NormaliseKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw BigDataCloudException.Configuration("API key must not be empty.");

        var trimmed = apiKey.Trim();
        foreach (var ch in trimmed)
        {
            if (ch is < '\u0021' or > '\u007E')
                throw BigDataCloudException.Configuration(
                    "API key contains a character that is not allowed in an HTTP header.");
        }

        return trimmed;
    }

    private static void RequireTimeout(TimeSpan timeout)
    {
        if (timeout <= TimeSpan.Zero || timeout.TotalMilliseconds > int.MaxValue)
        {
            throw BigDataCloudException.Configuration(
                "Timeout must be greater than zero and no more than 2147483647 milliseconds.");
        }
    }

    private static void RequireSuppliedClient(HttpClient httpClient)
    {
        if (httpClient.BaseAddress is null)
        {
            throw BigDataCloudException.Configuration(
                "The supplied HTTP client must have BaseAddress set.");
        }

        RequireBaseUri(httpClient.BaseAddress, "The supplied HTTP client's BaseAddress");
    }

    private static Uri ParseBaseUrl(string value, string name)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            throw BigDataCloudException.Configuration($"{name} is not a valid absolute URL.");

        RequireBaseUri(uri, name);
        return uri;
    }

    private static void RequireBaseUri(Uri uri, string name)
    {
        if (!uri.IsAbsoluteUri)
            throw BigDataCloudException.Configuration($"{name} must be an absolute URL.");

        if (uri.AbsolutePath is not "/" and not "")
            throw BigDataCloudException.Configuration($"{name} must not include a path.");

        if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw BigDataCloudException.Configuration($"{name} must not include a query or fragment.");

        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw BigDataCloudException.Configuration($"{name} must not include a username or password.");

        if (uri.Scheme == Uri.UriSchemeHttps)
            return;

        var host = uri.Host.Trim('[', ']');
        var loopback = host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host == "127.0.0.1"
            || host == "::1";
        if (uri.Scheme == Uri.UriSchemeHttp && loopback)
            return;

        throw BigDataCloudException.Configuration(
            $"{name} must use https. http is allowed only for localhost, 127.0.0.1, and ::1.");
    }

    /// <summary>
    /// Sends a GraphQL query to <c>/graphql/{schema}</c>.
    /// Variables are sent in the JSON body. The API key is sent in the header.
    /// </summary>
    public Task<JsonElement> GraphQlAsync(
        string schema,
        string query,
        IReadOnlyDictionary<string, object?>? variables = null,
        string? operationName = null,
        CancellationToken cancellationToken = default) =>
        GraphQL.GraphQlAsync(schema, query, variables, operationName, cancellationToken);

    internal Task<T> GetAsync<T>(
        string endpoint,
        CancellationToken cancellationToken,
        params (string Name, string? Value)[] parameters)
        where T : ApiModel
    {
        var query = new List<KeyValuePair<string, string>>(parameters.Length);
        foreach (var (name, value) in parameters)
        {
            if (value is not null)
                query.Add(new KeyValuePair<string, string>(name, value));
        }

        return GetDecodedAsync<T>(endpoint, query, cancellationToken);
    }

    internal async Task<(int StatusCode, string Body)> SendAsync(
        HttpMethod method,
        string path,
        IReadOnlyList<KeyValuePair<string, string>>? query,
        string? jsonBody,
        CancellationToken cancellationToken,
        bool throwOnHttpError = true)
    {
        var attempt = 0;
        while (true)
        {
            try
            {
                using var request = new HttpRequestMessage(method, BuildRelativeUri(path, query));
                request.Headers.TryAddWithoutValidation("x-bdc-key", _apiKey);
                request.Headers.Accept.ParseAdd("application/json");
                if (!request.Headers.UserAgent.TryParseAdd(UserAgent))
                    request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);

                if (jsonBody is not null)
                    request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(_timeout);
                var token = timeout.Token;

                using var response = await _http
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)
                    .ConfigureAwait(false);

                var body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                var status = (int)response.StatusCode;

                if (status is >= 300 and <= 399)
                {
                    throw new BigDataCloudException(
                        BigDataCloudErrorKind.Server,
                        "unexpected redirect",
                        status,
                        Protect(body),
                        "unexpected redirect",
                        path);
                }

                if (response.IsSuccessStatusCode)
                    return (status, body);

                if (method == HttpMethod.Get && IsRetryableStatus(status) && attempt < _maxRetries)
                {
                    attempt++;
                    await DelayAsync(attempt, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!throwOnHttpError)
                    return (status, body);

                throw CreateHttpException(path, status, body);
            }
            catch (BigDataCloudException)
            {
                throw;
            }
            catch (Exception ex) when (IsTransportFailure(ex, cancellationToken) && method == HttpMethod.Get && attempt < _maxRetries)
            {
                attempt++;
                await DelayAsync(attempt, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsTransportFailure(ex, cancellationToken))
            {
                throw BigDataCloudException.Network(path, RedactException(ex));
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsHttpClient)
            _http.Dispose();
    }

    private async Task<T> GetDecodedAsync<T>(
        string endpoint,
        List<KeyValuePair<string, string>> query,
        CancellationToken cancellationToken)
        where T : ApiModel
    {
        var path = "/data/" + endpoint;
        var (status, body) = await SendAsync(HttpMethod.Get, path, query, null, cancellationToken).ConfigureAwait(false);
        return Decode<T>(path, body, status);
    }

    private T Decode<T>(string endpoint, string json, int status)
        where T : ApiModel
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var model = doc.RootElement.Deserialize<T>(JsonDefaults.Options)
                ?? throw new BigDataCloudException(
                    BigDataCloudErrorKind.Server,
                    $"Could not deserialise the response from '{endpoint}'. The body was empty.",
                    status,
                    Protect(json),
                    endpoint: endpoint);

            model.Raw = doc.RootElement.Clone();
            return model;
        }
        catch (BigDataCloudException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            var leaked = json.Contains(_apiKey, StringComparison.Ordinal);
            var message = $"Could not deserialise the response from '{endpoint}'. The API returned a payload that did not match the expected shape.";
            if (leaked)
                message += " [redacted]";

            throw new BigDataCloudException(
                BigDataCloudErrorKind.Server,
                message,
                status,
                Protect(json),
                endpoint: endpoint,
                inner: RedactJson(ex, json));
        }
    }

    private BigDataCloudException CreateHttpException(string path, int status, string body)
    {
        var description = TryReadDescription(body);
        var safeBody = Protect(body);
        var safeDescription = Protect(description);
        var message = safeDescription is { Length: > 0 }
            ? $"BigDataCloud API error {status} on '{path}': {safeDescription}"
            : $"BigDataCloud API error {status} on '{path}'.";

        return new BigDataCloudException(
            BigDataCloudException.Classify(status, safeDescription),
            message,
            status,
            safeBody,
            safeDescription,
            path);
    }

    internal string? Protect(string? text)
    {
        if (text is null || _apiKey.Length == 0 || !text.Contains(_apiKey, StringComparison.Ordinal))
            return text;

        return text.Replace(_apiKey, "[redacted]", StringComparison.Ordinal);
    }

    internal JsonException RedactJson(JsonException ex, string body)
    {
        var leaked = body.Contains(_apiKey, StringComparison.Ordinal) || ContainsKey(ex);
        var message = Protect(ex.Message) ?? "The response was not valid JSON.";
        if (leaked && !message.Contains("[redacted]", StringComparison.Ordinal))
            message += " [redacted]";

        return leaked ? new JsonException(message) : new JsonException(message, ex);
    }

    private Exception RedactException(Exception ex)
    {
        if (!ContainsKey(ex))
            return ex;

        var message = Protect(ex.Message);
        if (string.IsNullOrEmpty(message) || !message.Contains("[redacted]", StringComparison.Ordinal))
            message = "[redacted]";

        return new HttpRequestException(message);
    }

    private bool ContainsKey(Exception? ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains(_apiKey, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static string? TryReadDescription(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("description", out var description)
                && description.ValueKind == JsonValueKind.String)
            {
                return description.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static bool IsRetryableStatus(int status) => status is >= 500 and <= 599;

    private static bool IsTransportFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException
        || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private async Task DelayAsync(int attempt, CancellationToken cancellationToken)
    {
        if (RetryBaseDelay <= TimeSpan.Zero)
            return;

        var exponential = TimeSpan.FromMilliseconds(RetryBaseDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
        var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 50));
        await Task.Delay(exponential + jitter, cancellationToken).ConfigureAwait(false);
    }

    private static string BuildRelativeUri(string path, IReadOnlyList<KeyValuePair<string, string>>? query)
    {
        if (query is null || query.Count == 0)
            return path;

        var sb = new StringBuilder(path.Length + query.Count * 16);
        sb.Append(path).Append('?');
        for (var i = 0; i < query.Count; i++)
        {
            if (i > 0)
                sb.Append('&');

            sb.Append(Uri.EscapeDataString(query[i].Key));
            sb.Append('=');
            sb.Append(Uri.EscapeDataString(query[i].Value));
        }

        return sb.ToString();
    }

    private static string BuildUserAgent()
    {
        var version = typeof(BigDataCloudClient).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        var runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
        return $"bigdatacloud-dotnet/{version} ({runtime})";
    }

    private static HttpClient CreateDefaultHttpClient(Uri origin)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = false,
        };

        return new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = origin,
            Timeout = Timeout.InfiniteTimeSpan,
        };
    }
}
