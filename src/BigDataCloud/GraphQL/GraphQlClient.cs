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
            throw new BigDataCloudException(
                status >= 500 ? BigDataCloudErrorKind.Server : BigDataCloudErrorKind.InvalidRequest,
                $"BigDataCloud GraphQL returned a non-JSON response from '{schema}' (HTTP {status}).",
                status,
                safeBody,
                endpoint: path,
                inner: ex);
        }

        if (doc.ValueKind == JsonValueKind.Object
            && doc.TryGetProperty("errors", out var errors)
            && errors.ValueKind == JsonValueKind.Array
            && errors.GetArrayLength() > 0)
        {
            var messages = new List<string>();
            foreach (var err in errors.EnumerateArray())
            {
                if (err.ValueKind == JsonValueKind.Object
                    && err.TryGetProperty("message", out var message)
                    && message.ValueKind == JsonValueKind.String)
                {
                    var text = message.GetString();
                    if (!string.IsNullOrEmpty(text))
                        messages.Add(text);
                }
            }

            var detail = _client.Protect(messages.Count > 0
                ? string.Join("; ", messages)
                : "no error message supplied by the API");

            var description = _client.Protect(TryDescription(doc));
            var kind = status == 403
                ? BigDataCloudException.ClassifyDenied(description ?? detail)
                : status switch
                {
                    404 => BigDataCloudErrorKind.NotFound,
                    >= 500 => BigDataCloudErrorKind.Server,
                    _ => BigDataCloudErrorKind.InvalidRequest,
                };

            throw new BigDataCloudException(
                kind,
                $"GraphQL error on '{schema}': {detail}",
                status,
                safeBody,
                description,
                path);
        }

        if (doc.ValueKind != JsonValueKind.Object || !doc.TryGetProperty("data", out var data))
        {
            throw new BigDataCloudException(
                BigDataCloudException.Classify(status, TryDescription(doc)),
                $"Unexpected GraphQL response from '{schema}' — no 'data' element.",
                status,
                safeBody,
                endpoint: path);
        }

        return data;
    }

    private static string? TryDescription(JsonElement doc)
    {
        if (doc.ValueKind == JsonValueKind.Object
            && doc.TryGetProperty("description", out var description)
            && description.ValueKind == JsonValueKind.String)
        {
            return description.GetString();
        }

        return null;
    }
}
