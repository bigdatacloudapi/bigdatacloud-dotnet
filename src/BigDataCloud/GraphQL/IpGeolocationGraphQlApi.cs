using System.Text.Json;

namespace BigDataCloud.GraphQL;

/// <summary>Typed GraphQL queries for the IP Geolocation schema.</summary>
public sealed class IpGeolocationGraphQlApi
{
    private readonly GraphQlClient _client;
    internal IpGeolocationGraphQlApi(GraphQlClient client) => _client = client;

    /// <summary>
    /// Queries <c>ipData</c>. Omit <paramref name="ipAddress"/> to use the caller's address.
    /// Omit <paramref name="locale"/> to let the server default it.
    /// </summary>
    public async Task<JsonElement> IpDataAsync(
        string? ipAddress = null,
        Action<IpDataQueryBuilder>? configure = null,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        var builder = new IpDataQueryBuilder();
        if (configure is null)
            builder.LatLng().Confidence().Country().Locality().Timezone();
        else
            configure(builder);

        var variables = new Dictionary<string, object?>();
        if (ipAddress is not null)
            variables["ip"] = ipAddress;
        if (locale is not null)
            variables["locale"] = locale;

        var query = "query ($ip: String, $locale: String) { ipData(ip: $ip, locale: $locale) { " + builder.Build() + " } }";
        var data = await _client.QueryAsync("ip-geolocation", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "ipData");
    }

    /// <summary>Queries <c>countryInfo</c>.</summary>
    public async Task<JsonElement> CountryInfoAsync(
        string countryCode,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(countryCode, nameof(countryCode));
        var variables = new Dictionary<string, object?> { ["code"] = countryCode };
        if (locale is not null)
            variables["locale"] = locale;

        const string query = """
            query ($code: String!, $locale: String) {
              countryInfo(code: $code, locale: $locale) {
                isoAlpha2 name isoName callingCode currency { code isoName numericCode minorUnits } wbRegion { value } wbIncomeLevel { value }
              }
            }
            """;
        var data = await _client.QueryAsync("ip-geolocation", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "countryInfo");
    }

    /// <summary>Queries <c>userAgent</c>.</summary>
    public async Task<JsonElement> UserAgentAsync(
        string userAgentString,
        CancellationToken cancellationToken = default)
    {
        Args.Required(userAgentString, nameof(userAgentString));
        var variables = new Dictionary<string, object?> { ["ua"] = userAgentString };
        const string query = """
            query ($ua: String) {
              userAgent(ua: $ua) { device os family isMobile isSpider userAgentDisplay }
            }
            """;
        var data = await _client.QueryAsync("ip-geolocation", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "userAgent");
    }

    /// <summary>Queries <c>asnInfo</c> on the IP Geolocation schema.</summary>
    public async Task<JsonElement> AsnInfoAsync(
        string? asn = null,
        CancellationToken cancellationToken = default)
    {
        var variables = new Dictionary<string, object?>();
        if (asn is not null)
            variables["asn"] = asn;

        const string query = """
            query ($asn: String) {
              asnInfo(asn: $asn) { asn asnNumeric organisation name registry rank rankText totalIpv4Addresses }
            }
            """;
        var data = await _client.QueryAsync("ip-geolocation", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "asnInfo");
    }

    /// <summary>Queries <c>timezoneInfo</c>.</summary>
    public async Task<JsonElement> TimezoneInfoAsync(
        string ianaTimeZoneId,
        CancellationToken cancellationToken = default)
    {
        Args.Required(ianaTimeZoneId, nameof(ianaTimeZoneId));
        var variables = new Dictionary<string, object?> { ["timeZoneId"] = ianaTimeZoneId };
        const string query = """
            query ($timeZoneId: String) {
              timezoneInfo(timeZoneId: $timeZoneId) {
                ianaTimeId displayName utcOffset utcOffsetSeconds isDaylightSavingTime localTime
              }
            }
            """;
        var data = await _client.QueryAsync("ip-geolocation", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "timezoneInfo");
    }

    /// <summary>Sends a raw query to the IP Geolocation schema.</summary>
    public Task<JsonElement> QueryRawAsync(string query, CancellationToken cancellationToken = default) =>
        _client.QueryRawAsync("ip-geolocation", query, cancellationToken);
}
