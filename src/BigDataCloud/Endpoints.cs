using BigDataCloud.Models;

namespace BigDataCloud;

/// <summary>IP Geolocation package.</summary>
public sealed class IpGeolocationApi
{
    private readonly BigDataCloudClient _client;
    internal IpGeolocationApi(BigDataCloudClient client) => _client = client;

    /// <summary>Geolocates an IP address. Omit <paramref name="ipAddress"/> to geolocate the caller.</summary>
    public Task<IpGeolocationResponse> GetAsync(
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<IpGeolocationResponse>("ip-geolocation", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));

    /// <summary>Geolocates an IP address and includes the confidence-area polygon.</summary>
    public Task<IpGeolocationWithConfidenceAreaResponse> GetWithConfidenceAreaAsync(
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<IpGeolocationWithConfidenceAreaResponse>("ip-geolocation-with-confidence", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));

    /// <summary>Geolocates an IP address and includes the confidence area and hazard report.</summary>
    public Task<IpGeolocationFullResponse> GetFullAsync(
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<IpGeolocationFullResponse>("ip-geolocation-full", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));

    /// <summary>Returns the country for an IP address, without a full locality.</summary>
    public Task<CountryByIpResponse> GetCountryByIpAsync(
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<CountryByIpResponse>("country-by-ip", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));

    /// <summary>Returns country information for an ISO 3166 code.</summary>
    public Task<CountryInfoResponse> GetCountryInfoAsync(
        string countryCode,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(countryCode, nameof(countryCode));
        return _client.GetAsync<CountryInfoResponse>("country-info", cancellationToken,
            ("code", countryCode),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns hazard signals for an IP address. Omit <paramref name="ipAddress"/> to use the caller.</summary>
    public Task<HazardReportResponse> GetHazardReportAsync(
        string? ipAddress = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<HazardReportResponse>("hazard-report", cancellationToken,
            ("ip", Args.Text(ipAddress)));

    /// <summary>Returns a risk band for an IP address. Omit <paramref name="ipAddress"/> to use the caller.</summary>
    public Task<UserRiskResponse> GetUserRiskAsync(
        string? ipAddress = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<UserRiskResponse>("user-risk", cancellationToken,
            ("ip", Args.Text(ipAddress)));

    /// <summary>Returns the short ASN record for an autonomous system number.</summary>
    public Task<AsnInfoShortResponse> GetAsnInfoAsync(
        string asn,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(asn, nameof(asn));
        return _client.GetAsync<AsnInfoShortResponse>("asn-info", cancellationToken,
            ("asn", asn),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns the BGP network for an IP address. Omit <paramref name="ipAddress"/> to use the caller.</summary>
    public Task<NetworkByIpResponse> GetNetworkByIpAsync(
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<NetworkByIpResponse>("network-by-ip", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));

    /// <summary>Returns time zone details for an IANA time zone identifier.</summary>
    public Task<TimezoneResponse> GetTimezoneByIanaIdAsync(
        string ianaTimeZoneId,
        long? utcReferenceSeconds = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(ianaTimeZoneId, nameof(ianaTimeZoneId));
        return _client.GetAsync<TimezoneResponse>("timezone-info", cancellationToken,
            ("timeZoneId", ianaTimeZoneId),
            ("utcReference", utcReferenceSeconds?.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>Returns the time zone for an IP address. Omit <paramref name="ipAddress"/> to use the caller.</summary>
    public Task<TimezoneResponse> GetTimezoneByIpAsync(
        string? ipAddress = null,
        long? utcReferenceSeconds = null,
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<TimezoneResponse>("timezone-by-ip", cancellationToken,
            ("ip", Args.Text(ipAddress)),
            ("utcReference", utcReferenceSeconds?.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    /// <summary>Parses a raw User-Agent string.</summary>
    public Task<UserAgentResponse> ParseUserAgentAsync(
        string userAgentString,
        CancellationToken cancellationToken = default)
    {
        Args.Required(userAgentString, nameof(userAgentString));
        return _client.GetAsync<UserAgentResponse>("user-agent-info", cancellationToken,
            ("userAgentRaw", userAgentString));
    }
}

/// <summary>Reverse Geocoding package.</summary>
public sealed class ReverseGeocodingApi
{
    private readonly BigDataCloudClient _client;
    internal ReverseGeocodingApi(BigDataCloudClient client) => _client = client;

    /// <summary>Resolves WGS 84 coordinates to a locality.</summary>
    public Task<ReverseGeocodeResponse> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Latitude(latitude);
        Args.Longitude(longitude);
        return _client.GetAsync<ReverseGeocodeResponse>("reverse-geocode", cancellationToken,
            ("latitude", Args.Number(latitude)),
            ("longitude", Args.Number(longitude)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Resolves WGS 84 coordinates to a locality and a time zone.</summary>
    public Task<ReverseGeocodeWithTimezoneResponse> ReverseGeocodeWithTimezoneAsync(
        double latitude,
        double longitude,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Latitude(latitude);
        Args.Longitude(longitude);
        return _client.GetAsync<ReverseGeocodeWithTimezoneResponse>("reverse-geocode-with-timezone", cancellationToken,
            ("latitude", Args.Number(latitude)),
            ("longitude", Args.Number(longitude)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns the time zone at a coordinate.</summary>
    public Task<TimezoneResponse> GetTimezoneByLocationAsync(
        double latitude,
        double longitude,
        long? utcReferenceSeconds = null,
        CancellationToken cancellationToken = default)
    {
        Args.Latitude(latitude);
        Args.Longitude(longitude);
        return _client.GetAsync<TimezoneResponse>("timezone-by-location", cancellationToken,
            ("latitude", Args.Number(latitude)),
            ("longitude", Args.Number(longitude)),
            ("utcReference", utcReferenceSeconds?.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }
}

/// <summary>Phone and email verification package.</summary>
public sealed class VerificationApi
{
    private readonly BigDataCloudClient _client;
    internal VerificationApi(BigDataCloudClient client) => _client = client;

    /// <summary>Validates a phone number. <paramref name="countryCode"/> is required by the API.</summary>
    public Task<PhoneValidationResponse> ValidatePhoneAsync(
        string phoneNumber,
        string countryCode,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(phoneNumber, nameof(phoneNumber));
        Args.Required(countryCode, nameof(countryCode));
        return _client.GetAsync<PhoneValidationResponse>("phone-number-validate", cancellationToken,
            ("number", phoneNumber),
            ("countryCode", countryCode),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Validates a phone number, using an IP address for the country hint. Omit the IP to use the caller.</summary>
    public Task<PhoneValidationByIpResponse> ValidatePhoneByIpAsync(
        string phoneNumber,
        string? ipAddress = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(phoneNumber, nameof(phoneNumber));
        return _client.GetAsync<PhoneValidationByIpResponse>("phone-number-validate-by-ip", cancellationToken,
            ("number", phoneNumber),
            ("ip", Args.Text(ipAddress)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Verifies an email address.</summary>
    public Task<EmailVerificationResponse> VerifyEmailAsync(
        string emailAddress,
        CancellationToken cancellationToken = default)
    {
        Args.Required(emailAddress, nameof(emailAddress));
        return _client.GetAsync<EmailVerificationResponse>("email-verify", cancellationToken,
            ("emailAddress", emailAddress));
    }
}

/// <summary>Network Engineering package.</summary>
public sealed class NetworkEngineeringApi
{
    private readonly BigDataCloudClient _client;
    internal NetworkEngineeringApi(BigDataCloudClient client) => _client = client;

    /// <summary>Returns the full ASN record, including peers and the service area. <paramref name="peersCap"/>, when set, caps peer lists. The API hard limit is 50.</summary>
    public Task<AsnInfoResponse> GetAsnInfoFullAsync(
        string asn,
        string? localityLanguage = null,
        int? peersCap = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(asn, nameof(asn));
        Args.BatchIfSet(peersCap, 50, nameof(peersCap));
        return _client.GetAsync<AsnInfoResponse>("asn-info-full", cancellationToken,
            ("asn", asn),
            ("localityLanguage", Args.Text(localityLanguage)),
            ("peersCap", Args.Int(peersCap)));
    }

    /// <summary>Compatibility alias for <see cref="GetAsnInfoFullAsync"/>.</summary>
    [Obsolete("Use GetAsnInfoFullAsync. GetAsnInfoExtendedAsync remains as a compatibility alias.")]
    public Task<AsnInfoResponse> GetAsnInfoExtendedAsync(
        string asn,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default) =>
        GetAsnInfoFullAsync(asn, localityLanguage, peersCap: null, cancellationToken);

    /// <summary>
    /// Returns a page of autonomous systems this ASN receives traffic from.
    /// <paramref name="batchSize"/> defaults to 10 and <paramref name="offset"/> defaults to 0. The hard limit is 50.
    /// </summary>
    public Task<AsnPeersResponse> GetReceivingFromAsync(
        string asn,
        int batchSize = 10,
        int offset = 0,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(asn, nameof(asn));
        Args.Batch(batchSize, 50);
        Args.Offset(offset);
        return _client.GetAsync<AsnPeersResponse>("asn-info-receiving-from", cancellationToken,
            ("asn", asn),
            ("batchSize", Args.Int(batchSize)),
            ("offset", Args.Int(offset)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>
    /// Returns a page of autonomous systems this ASN provides transit to.
    /// <paramref name="batchSize"/> defaults to 10 and <paramref name="offset"/> defaults to 0. The hard limit is 50.
    /// </summary>
    public Task<AsnTransitResponse> GetTransitToAsync(
        string asn,
        int batchSize = 10,
        int offset = 0,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(asn, nameof(asn));
        Args.Batch(batchSize, 50);
        Args.Offset(offset);
        return _client.GetAsync<AsnTransitResponse>("asn-info-transit-to", cancellationToken,
            ("asn", asn),
            ("batchSize", Args.Int(batchSize)),
            ("offset", Args.Int(offset)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns a page of the ASN rank list. Optional parameters are omitted unless you set them.</summary>
    public Task<AsnRankListResponse> GetAsnRankListAsync(
        int? batchSize = null,
        int? offset = null,
        string? sort = null,
        string? order = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.BatchIfSet(batchSize, 1000);
        Args.OffsetIfSet(offset);
        return _client.GetAsync<AsnRankListResponse>("asn-rank-list", cancellationToken,
            ("batchSize", Args.Int(batchSize)),
            ("offset", Args.Int(offset)),
            ("sort", Args.Text(sort)),
            ("order", Args.Text(order)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns a page of BGP prefixes. Optional parameters are omitted unless you set them.</summary>
    public Task<PrefixesListResponse> GetBgpPrefixesAsync(
        string? asn = null,
        bool? ipv4 = null,
        int? batchSize = null,
        int? offset = null,
        bool? bogonsOnly = null,
        string? sort = null,
        string? order = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.BatchIfSet(batchSize, 1000);
        Args.OffsetIfSet(offset);
        return _client.GetAsync<PrefixesListResponse>("prefixes-list", cancellationToken,
            ("asn", Args.Text(asn)),
            ("isv4", Args.Bool(ipv4)),
            ("batchSize", Args.Int(batchSize)),
            ("offset", Args.Int(offset)),
            ("bogonsOnly", Args.Bool(bogonsOnly)),
            ("sort", Args.Text(sort)),
            ("order", Args.Text(order)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }

    /// <summary>Returns global IPv4 address-space statistics. This call takes no parameters.</summary>
    public Task<AddressSpaceStatsIpv4Response> GetAddressSpaceStatsIpv4Async(
        CancellationToken cancellationToken = default) =>
        _client.GetAsync<AddressSpaceStatsIpv4Response>("address-space-stats-ipv4", cancellationToken);

    /// <summary>Returns networks announced inside a CIDR. Optional parameters are omitted unless you set them. <paramref name="subnetsBatchSize"/>, when set, pages registered blocks. The maximum is 20.</summary>
    public Task<NetworkByCidrResponse> GetNetworksByCidrAsync(
        string cidr,
        string? localityLanguage = null,
        int? depthLimit = null,
        int? subnetsBatchSize = null,
        int? subnetsOffset = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(cidr, nameof(cidr));
        Args.NonNegative(depthLimit, nameof(depthLimit));
        Args.BatchIfSet(subnetsBatchSize, 20, nameof(subnetsBatchSize));
        Args.OffsetIfSet(subnetsOffset, nameof(subnetsOffset));
        return _client.GetAsync<NetworkByCidrResponse>("network-by-cidr", cancellationToken,
            ("cidr", cidr),
            ("depthLimit", Args.Int(depthLimit)),
            ("localityLanguage", Args.Text(localityLanguage)),
            ("subnetsBatchSize", Args.Int(subnetsBatchSize)),
            ("subnetsOffset", Args.Int(subnetsOffset)));
    }

    /// <summary>Returns a page of geolocated Tor exit nodes. Optional parameters are omitted unless you set them.</summary>
    public Task<TorExitNodesResponse> GetTorExitNodesAsync(
        int? batchSize = null,
        int? offset = null,
        string? sort = null,
        string? order = null,
        string? localityLanguage = null,
        CancellationToken cancellationToken = default)
    {
        Args.BatchIfSet(batchSize, 1000);
        Args.OffsetIfSet(offset);
        return _client.GetAsync<TorExitNodesResponse>("tor-exit-nodes-list", cancellationToken,
            ("batchSize", Args.Int(batchSize)),
            ("offset", Args.Int(offset)),
            ("sort", Args.Text(sort)),
            ("order", Args.Text(order)),
            ("localityLanguage", Args.Text(localityLanguage)));
    }
}
