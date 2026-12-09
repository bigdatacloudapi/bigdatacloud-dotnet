using System.Text.Json;

namespace BigDataCloud.GraphQL;

/// <summary>Typed GraphQL queries for the Network Engineering schema.</summary>
public sealed class NetworkEngineeringGraphQlApi
{
    private readonly GraphQlClient _client;
    internal NetworkEngineeringGraphQlApi(GraphQlClient client) => _client = client;

    /// <summary>Queries <c>asnInfoFull</c>.</summary>
    public async Task<JsonElement> AsnInfoFullAsync(
        string asn,
        Action<AsnInfoFullQueryBuilder>? configure = null,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(asn, nameof(asn));
        var builder = new AsnInfoFullQueryBuilder();
        if (configure is null)
            builder.BasicInfo().ReceivingFrom().TransitTo();
        else
            configure(builder);

        var variables = new Dictionary<string, object?> { ["asn"] = asn };
        if (locale is not null)
            variables["locale"] = locale;

        var query = "query ($asn: String, $locale: String) { asnInfoFull(asn: $asn, locale: $locale) { " + builder.Build() + " } }";
        var data = await _client.QueryAsync("network-engineering", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "asnInfoFull");
    }

    /// <summary>Queries <c>network</c>.</summary>
    public async Task<JsonElement> NetworkByIpAsync(
        string? ipAddress = null,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        var variables = new Dictionary<string, object?>();
        if (ipAddress is not null)
            variables["ip"] = ipAddress;
        if (locale is not null)
            variables["locale"] = locale;

        const string query = """
            query ($ip: String, $locale: String) {
              network(ip: $ip, locale: $locale) {
                bgpPrefix { cidrString firstIp { ipString } lastIp { ipString } }
                registryStatus isBogon carriers { asn organisation registeredCountry }
              }
            }
            """;
        var data = await _client.QueryAsync("network-engineering", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "network");
    }

    /// <summary>Queries <c>inetnum</c>.</summary>
    public async Task<JsonElement> InetnumAsync(
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var variables = new Dictionary<string, object?>();
        if (ipAddress is not null)
            variables["ip"] = ipAddress;

        const string query = """
            query ($ip: String) {
              inetnum(ip: $ip) {
                registry countryCode organisation description firstIp { ipString } lastIp { ipString }
              }
            }
            """;
        var data = await _client.QueryAsync("network-engineering", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "inetnum");
    }

    /// <summary>Queries <c>ipV4</c>, the GraphQL twin of address-space-stats-ipv4.</summary>
    public async Task<JsonElement> IPv4AddressSpaceAsync(CancellationToken cancellationToken = default)
    {
        const string query = "{ ipV4 { bgpDataTimestamp total announced bogon distribution { name total bogon announced } } }";
        var data = await _client.QueryAsync("network-engineering", query, null, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "ipV4");
    }

    /// <summary>Sends a raw query to the Network Engineering schema.</summary>
    public Task<JsonElement> QueryRawAsync(string query, CancellationToken cancellationToken = default) =>
        _client.QueryRawAsync("network-engineering", query, cancellationToken);
}
