using System.Text.Json;

namespace BigDataCloud.GraphQL;

/// <summary>Typed GraphQL queries for the Reverse Geocoding schema.</summary>
public sealed class ReverseGeocodingGraphQlApi
{
    private readonly GraphQlClient _client;
    internal ReverseGeocodingGraphQlApi(GraphQlClient client) => _client = client;

    /// <summary>Queries <c>locationData</c>. Coordinates outside the valid range are rejected before the request.</summary>
    public async Task<JsonElement> LocationDataAsync(
        double latitude,
        double longitude,
        Action<LocationDataQueryBuilder>? configure = null,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        Args.Latitude(latitude);
        Args.Longitude(longitude);

        var builder = new LocationDataQueryBuilder();
        if (configure is null)
            builder.Country().Locality().Timezone();
        else
            configure(builder);

        var variables = new Dictionary<string, object?>
        {
            ["latitude"] = latitude,
            ["longitude"] = longitude,
        };
        if (locale is not null)
            variables["locale"] = locale;

        var query = "query ($latitude: Float, $longitude: Float, $locale: String) { locationData(latitude: $latitude, longitude: $longitude, locale: $locale) { "
            + builder.Build() + " } }";
        var data = await _client.QueryAsync("reverse-geocoding", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "locationData");
    }

    /// <summary>Sends a raw query to the Reverse Geocoding schema.</summary>
    public Task<JsonElement> QueryRawAsync(string query, CancellationToken cancellationToken = default) =>
        _client.QueryRawAsync("reverse-geocoding", query, cancellationToken);
}
