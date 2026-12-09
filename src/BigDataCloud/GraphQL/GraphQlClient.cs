using System.Text;
using System.Text.Json;
using BigDataCloud.Exceptions;

namespace BigDataCloud.GraphQL;

/// <summary>
/// GraphQL access for each API package, plus a generic query.
/// Every request is a POST to <c>/graphql/{schema}</c> with the API key in the <c>x-bdc-key</c> header.
/// </summary>
public sealed class GraphQlClient
{
    private readonly BigDataCloudClient _client;

    /// <summary>IP Geolocation schema.</summary>
    public IpGeolocationGraphQlApi IpGeolocation { get; }

    /// <summary>Reverse Geocoding schema.</summary>
    public ReverseGeocodingGraphQlApi ReverseGeocoding { get; }

    /// <summary>Phone and email schema.</summary>
    public VerificationGraphQlApi Verification { get; }

    /// <summary>Network Engineering schema.</summary>
    public NetworkEngineeringGraphQlApi NetworkEngineering { get; }

    internal GraphQlClient(BigDataCloudClient client)
    {
        _client = client;
        IpGeolocation = new IpGeolocationGraphQlApi(this);
        ReverseGeocoding = new ReverseGeocodingGraphQlApi(this);
        Verification = new VerificationGraphQlApi(this);
        NetworkEngineering = new NetworkEngineeringGraphQlApi(this);
    }

    /// <summary>
    /// Sends a GraphQL query. <paramref name="schema"/> is the path segment under <c>/graphql/</c>,
    /// for example <c>ip-geolocation</c>.
    /// </summary>
    public Task<JsonElement> GraphQlAsync(
        string schema,
        string query,
        IReadOnlyDictionary<string, object?>? variables = null,
        string? operationName = null,
        CancellationToken cancellationToken = default) =>
        QueryAsync(schema, query, variables, operationName, cancellationToken);

    /// <summary>Sends a raw query string to a package schema.</summary>
    public Task<JsonElement> QueryRawAsync(
        string endpoint,
        string query,
        CancellationToken cancellationToken = default) =>
        QueryAsync(endpoint, query, null, null, cancellationToken);

    internal async Task<JsonElement> QueryAsync(
        string schema,
        string query,
        IReadOnlyDictionary<string, object?>? variables,
        string? operationName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(schema) || schema.IndexOfAny(['/', '\\', '?', '#', ' ']) >= 0)
            throw BigDataCloudException.Configuration("GraphQL schema must be a single path segment.");

        if (string.IsNullOrWhiteSpace(query))
            throw BigDataCloudException.Configuration("GraphQL query must not be empty.");

        var payload = new Dictionary<string, object?> { ["query"] = query };
        if (variables is { Count: > 0 })
            payload["variables"] = variables;
        if (!string.IsNullOrWhiteSpace(operationName))
            payload["operationName"] = operationName;

        var json = JsonSerializer.Serialize(payload, JsonDefaults.Requests);
        var path = "/graphql/" + schema;
        var (status, body) = await _client.SendAsync(
                HttpMethod.Post, path, null, json, cancellationToken, throwOnHttpError: false)
            .ConfigureAwait(false);

        var safeBody = _client.Protect(body);
        JsonElement doc;
        try
        {
            doc = JsonSerializer.Deserialize<JsonElement>(body, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            var message = $"BigDataCloud GraphQL returned a non-JSON response from '{schema}' (HTTP {status}).";
            if (!string.Equals(safeBody, body, StringComparison.Ordinal))
                message += " [redacted]";

            var kind = status is >= 200 and < 300
                ? BigDataCloudErrorKind.Server
                : BigDataCloudException.Classify(status, null);
            throw new BigDataCloudException(
                kind,
                message,
                status,
                safeBody,
                endpoint: path,
                inner: _client.RedactJson(ex, body));
        }

        var description = TryDescription(doc);
        var hasErrors = TryProperty(doc, "errors", out var errors)
            && errors.ValueKind == JsonValueKind.Array
            && errors.GetArrayLength() > 0;
        if (status is < 200 or >= 300 || hasErrors)
            throw GraphQlError(schema, path, status, safeBody, description, hasErrors, errors);

        if (!TryProperty(doc, "data", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            throw new BigDataCloudException(
                BigDataCloudErrorKind.Server,
                $"The response from '{schema}' had no 'data' object.",
                status,
                safeBody,
                _client.Protect(description),
                path);
        }

        return data;
    }

    /// <summary>
    /// Returns the named object under <c>data</c>. A missing or non-object field is a server error,
    /// not a <see cref="KeyNotFoundException"/> or <see cref="InvalidOperationException"/>.
    /// </summary>
    internal static JsonElement RequireRoot(JsonElement data, string root)
    {
        if (data.ValueKind == JsonValueKind.Object
            && TryProperty(data, root, out var value)
            && value.ValueKind == JsonValueKind.Object)
        {
            return value;
        }

        throw new BigDataCloudException(
            BigDataCloudErrorKind.Server,
            $"The response did not include a '{root}' object.");
    }

    private BigDataCloudException GraphQlError(
        string schema,
        string path,
        int status,
        string? safeBody,
        string? description,
        bool hasErrors,
        JsonElement errors)
    {
        var messages = new List<string>();
        if (hasErrors)
        {
            foreach (var err in errors.EnumerateArray())
            {
                if (err.ValueKind == JsonValueKind.Object
                    && TryProperty(err, "message", out var message)
                    && message.ValueKind == JsonValueKind.String)
                {
                    var text = message.GetString();
                    if (!string.IsNullOrEmpty(text))
                        messages.Add(text);
                }
            }
        }

        var detail = hasErrors
            ? messages.Count > 0 ? string.Join("; ", messages) : "no error message supplied by the API"
            : description;
        var safeDetail = _client.Protect(detail);
        var safeDescription = _client.Protect(description);
        var textForKind = hasErrors && messages.Count == 0 ? description : detail;
        var kind = BigDataCloudException.ClassifyGraphQl(status, textForKind);
        var errorMessage = hasErrors || safeDescription is { Length: > 0 }
            ? $"GraphQL error on '{schema}': {safeDetail}"
            : $"BigDataCloud GraphQL returned HTTP {status} from '{schema}'.";

        return new BigDataCloudException(kind, errorMessage, status, safeBody, safeDescription, path);
    }

    private static bool TryProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static string? TryDescription(JsonElement doc)
    {
        if (TryProperty(doc, "description", out var description) && description.ValueKind == JsonValueKind.String)
            return description.GetString();

        return null;
    }
}
