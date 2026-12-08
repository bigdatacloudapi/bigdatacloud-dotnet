using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using BigDataCloud.Exceptions;
using BigDataCloud.GraphQL;
using BigDataCloud.Models;

namespace BigDataCloud;

/// <summary>
/// Options for <see cref="BigDataCloudClient"/>.
/// </summary>
public sealed class BigDataCloudClientOptions
{
    /// <summary>API origin. Defaults to <see cref="BigDataCloudClient.DefaultBaseUrl"/>.</summary>
    public string BaseUrl { get; set; } = BigDataCloudClient.DefaultBaseUrl;

    /// <summary>Per-request timeout. Defaults to 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How many times to retry an idempotent GET after a network error or HTTP 500, 502, 503, or 504.
    /// Defaults to 2. Other methods and other status codes are not retried.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>An existing HTTP client. When set, the SDK does not dispose it.</summary>
    public HttpClient? HttpClient { get; set; }
}

/// <summary>
/// Official .NET client for the BigDataCloud API.
/// Thread-safe. Share one instance for the lifetime of the application.
/// The API key is sent in the <c>x-bdc-key</c> header and is never placed in the query string.
/// </summary>
public sealed class BigDataCloudClient : IDisposable
{
    /// <summary>Default API origin. Paths are under <c>/data/</c> and <c>/graphql/</c>.</summary>
    public const string DefaultBaseUrl = "https://api-bdc.net";

    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly bool _ownsHttpClient;
    private readonly int _maxRetries;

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

    /// <summary>Creates a client from options. A client created here is disposed by this instance unless <see cref="BigDataCloudClientOptions.HttpClient"/> is set.</summary>
    public BigDataCloudClient(string apiKey, BigDataCloudClientOptions options)
        : this(
            apiKey,
            options?.HttpClient ?? CreateDefaultHttpClient(
                string.IsNullOrWhiteSpace(options?.BaseUrl) ? DefaultBaseUrl : options!.BaseUrl,
                options?.Timeout ?? TimeSpan.FromSeconds(30)),
            ownsHttpClient: options?.HttpClient is null,
            maxRetries: options?.MaxRetries ?? 2)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Creates a client that uses a caller-owned <see cref="HttpClient"/>, for example from <c>IHttpClientFactory</c>.
    /// Set <see cref="HttpClient.BaseAddress"/> to <see cref="DefaultBaseUrl"/>. This instance does not dispose <paramref name="httpClient"/>.
    /// </summary>
    public BigDataCloudClient(string apiKey, HttpClient httpClient)
        : this(apiKey, httpClient, ownsHttpClient: false, maxRetries: 2)
    {
    }

    private BigDataCloudClient(string apiKey, HttpClient httpClient, bool ownsHttpClient, int maxRetries)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw BigDataCloudException.Configuration("API key must not be empty.");

        if (httpClient is null)
            throw BigDataCloudException.Configuration("HTTP client must not be null.");

        if (maxRetries < 0)
            throw BigDataCloudException.Configuration("maxRetries must be zero or greater.");

        _apiKey = apiKey;
        _http = httpClient;
        _ownsHttpClient = ownsHttpClient;
        _maxRetries = maxRetries;

        IpGeolocation = new IpGeolocationApi(this);
        ReverseGeocoding = new ReverseGeocodingApi(this);
        Verification = new VerificationApi(this);
        NetworkEngineering = new NetworkEngineeringApi(this);
        GraphQL = new GraphQlClient(this);
    }

    /// <summary>
    /// Low-level GET for a path under <c>/data/</c> that this SDK does not model yet.
    /// Returns the parsed JSON, including fields the SDK does not know.
    /// </summary>
    /// <param name="path">Absolute path beginning with <c>/data/</c>. Must not contain a query string.</param>
    /// <param name="parameters">Optional query parameters. Null values are omitted. The API key is not accepted here.</param>
    /// <param name="cancellationToken">Token to cancel the request.</param>
    public async Task<JsonElement> RequestAsync(
        string path,
        IReadOnlyDictionary<string, string?>? parameters = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path)
            || !path.StartsWith("/data/", StringComparison.Ordinal)
            || path.Contains("..", StringComparison.Ordinal)
            || path.Contains('?')
            || path.Contains('#')
            || path.Contains('\\'))
        {
            throw BigDataCloudException.Configuration(
                "path must be under /data/ and must not include a query string.");
        }

        var query = new List<KeyValuePair<string, string>>();
        if (parameters is not null)
        {
            foreach (var pair in parameters)
            {
                if (pair.Value is not null)
                    query.Add(new KeyValuePair<string, string>(pair.Key, pair.Value));
            }
        }

        var (_, body) = await SendAsync(HttpMethod.Get, path, query, null, cancellationToken).ConfigureAwait(false);
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            throw new BigDataCloudException(
                BigDataCloudErrorKind.InvalidRequest,
                $"Could not deserialise the response from '{path}'.",
                200,
                Protect(body),
                endpoint: path,
                inner: ex);
        }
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

                using var response = await _http
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                    .ConfigureAwait(false);

                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var status = (int)response.StatusCode;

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
                throw BigDataCloudException.Network(path, ex);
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
            var model = JsonSerializer.Deserialize<T>(json, JsonDefaults.Options)
                ?? throw new BigDataCloudException(
                    BigDataCloudErrorKind.InvalidRequest,
                    $"Could not deserialise the response from '{endpoint}'. The body was empty.",
                    status,
                    Protect(json),
                    endpoint: endpoint);

            using var doc = JsonDocument.Parse(json);
            model.Raw = doc.RootElement.Clone();
            return model;
        }
        catch (JsonException ex)
        {
            throw new BigDataCloudException(
                BigDataCloudErrorKind.InvalidRequest,
                $"Could not deserialise the response from '{endpoint}'. The API returned a payload that did not match the expected shape.",
                status,
                Protect(json),
                endpoint: endpoint,
                inner: ex);
        }
    }

    private BigDataCloudException CreateHttpException(string path, int status, string body)
    {
        var description = TryReadDescription(body);
        var safeBody = Protect(body);
        var safeDescription = description is null ? null : Protect(description);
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

    internal string Protect(string? text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains(_apiKey, StringComparison.Ordinal))
            return text ?? "";

        var visible = _apiKey.Length <= 4 ? "****" : _apiKey[..4] + "…";
        return text.Replace(_apiKey, visible, StringComparison.Ordinal);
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

    private static bool IsRetryableStatus(int status) => status is 500 or 502 or 503 or 504;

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

    private static HttpClient CreateDefaultHttpClient(string baseUrl, TimeSpan timeout)
    {
        if (timeout <= TimeSpan.Zero)
            throw BigDataCloudException.Configuration("timeout must be greater than zero.");

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var origin))
            throw BigDataCloudException.Configuration("baseUrl must be an absolute URI.");

        var handler = new HttpClientHandler();
        if (handler.SupportsAutomaticDecompression)
            handler.AutomaticDecompression = DecompressionMethods.All;

        return new HttpClient(handler)
        {
            BaseAddress = origin,
            Timeout = timeout,
        };
    }
}
