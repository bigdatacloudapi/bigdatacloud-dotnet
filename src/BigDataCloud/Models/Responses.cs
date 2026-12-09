using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BigDataCloud.Models;

/// <summary>
/// Base for every decoded API object. Known fields are nullable properties.
/// Unknown fields are kept on <see cref="Extra"/>, including on nested objects.
/// Root responses also expose the full payload on <see cref="Raw"/>.
/// </summary>
public abstract class ApiModel
{
    /// <summary>The full JSON object this value was decoded from. Set on root responses.</summary>
    [JsonIgnore]
    public JsonElement Raw { get; set; }

    /// <summary>JSON properties this type does not model, keyed by their wire name.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

/// <summary>An administrative language associated with a country.</summary>
public class Language : ApiModel
{
    /// <summary>ISO 639-3 three-letter language code.</summary>
    [JsonPropertyName("isoAlpha3")]
    public string? IsoAlpha3 { get; set; }

    /// <summary>ISO 639-1 two-letter language code.</summary>
    [JsonPropertyName("isoAlpha2")]
    public string? IsoAlpha2 { get; set; }

    /// <summary>English name of the language.</summary>
    [JsonPropertyName("isoName")]
    public string? IsoName { get; set; }

    /// <summary>The language's own name.</summary>
    [JsonPropertyName("nativeName")]
    public string? NativeName { get; set; }

}

/// <summary>Currency information from ISO 4217.</summary>
public class Currency : ApiModel
{
    /// <summary>ISO 4217 numeric currency code.</summary>
    [JsonPropertyName("numericCode")]
    public long? NumericCode { get; set; }

    /// <summary>ISO 4217 alphabetic currency code.</summary>
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>English name of the currency on REST, where the field is <c>name</c>.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>English name of the currency on GraphQL, where the field is <c>isoName</c>.</summary>
    [JsonPropertyName("isoName")]
    public string? IsoName { get; set; }

    /// <summary>ISO 4217 minor units (decimal exponent).</summary>
    [JsonPropertyName("minorUnits")]
    public long? MinorUnits { get; set; }

}

/// <summary>A World Bank region or income-level classification.</summary>
public class WorldBankClassification : ApiModel
{
    /// <summary>World Bank classification identifier.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>World Bank two-letter code.</summary>
    [JsonPropertyName("iso2Code")]
    public string? Iso2Code { get; set; }

    /// <summary>Human-readable classification name.</summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }

}

/// <summary>Country details, including codes, languages, currency, and classifications.</summary>
public class Country : ApiModel
{
    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    [JsonPropertyName("isoAlpha2")]
    public string? IsoAlpha2 { get; set; }

    /// <summary>ISO 3166-1 alpha-3 country code.</summary>
    [JsonPropertyName("isoAlpha3")]
    public string? IsoAlpha3 { get; set; }

    /// <summary>United Nations M.49 numeric country code.</summary>
    [JsonPropertyName("m49Code")]
    public long? M49Code { get; set; }

    /// <summary>Country name in the requested locality language.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Short English country name from ISO 3166-1.</summary>
    [JsonPropertyName("isoName")]
    public string? IsoName { get; set; }

    /// <summary>Full official English country name from ISO 3166-1.</summary>
    [JsonPropertyName("isoNameFull")]
    public string? IsoNameFull { get; set; }

    /// <summary>Administrative languages defined by ISO 3166-1.</summary>
    [JsonPropertyName("isoAdminLanguages")]
    public List<Language>? IsoAdminLanguages { get; set; }

    /// <summary>United Nations region name.</summary>
    [JsonPropertyName("unRegion")]
    public string? UnRegion { get; set; }

    /// <summary>Currency defined by ISO 4217.</summary>
    [JsonPropertyName("currency")]
    public Currency? Currency { get; set; }

    /// <summary>World Bank region classification.</summary>
    [JsonPropertyName("wbRegion")]
    public WorldBankClassification? WbRegion { get; set; }

    /// <summary>World Bank income-level classification.</summary>
    [JsonPropertyName("wbIncomeLevel")]
    public WorldBankClassification? WbIncomeLevel { get; set; }

    /// <summary>International dialling code, without a leading plus.</summary>
    [JsonPropertyName("callingCode")]
    public string? CallingCode { get; set; }

    /// <summary>Country flag as a Unicode emoji.</summary>
    [JsonPropertyName("countryFlagEmoji")]
    public string? CountryFlagEmoji { get; set; }

    /// <summary>Wikidata item identifier, when available.</summary>
    [JsonPropertyName("wikidataId")]
    public string? WikidataId { get; set; }

    /// <summary>GeoNames identifier, when available.</summary>
    [JsonPropertyName("geonameId")]
    public long? GeonameId { get; set; }

    /// <summary>Whether ISO 3166 records the territory as independent.</summary>
    [JsonPropertyName("isIndependent")]
    public bool? IsIndependent { get; set; }

}

/// <summary>Response from country-info. Same shape as <see cref="Country"/>.</summary>
public class CountryInfoResponse : Country
{ }


/// <summary>FIPS place codes. Omitted by the API when unavailable.</summary>
public class FipsCodes : ApiModel
{
    /// <summary>Two-digit state FIPS code.</summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }

    /// <summary>Three-digit county FIPS code.</summary>
    [JsonPropertyName("county")]
    public string? County { get; set; }

    /// <summary>Five-digit county subdivision FIPS code.</summary>
    [JsonPropertyName("countySubdivision")]
    public string? CountySubdivision { get; set; }

    /// <summary>Five-digit place FIPS code.</summary>
    [JsonPropertyName("place")]
    public string? Place { get; set; }

}

/// <summary>Time zone details for an IP address, an IANA identifier, or a coordinate.</summary>
public class TimezoneResponse : ApiModel
{
    /// <summary>IANA time zone database identifier.</summary>
    [JsonPropertyName("ianaTimeId")]
    public string? IanaTimeId { get; set; }

    /// <summary>Display name of the time zone.</summary>
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    /// <summary>Full effective time zone name, including daylight saving.</summary>
    [JsonPropertyName("effectiveTimeZoneFull")]
    public string? EffectiveTimeZoneFull { get; set; }

    /// <summary>Short effective time zone name, including daylight saving.</summary>
    [JsonPropertyName("effectiveTimeZoneShort")]
    public string? EffectiveTimeZoneShort { get; set; }

    /// <summary>Effective offset from UTC in seconds, including daylight saving.</summary>
    [JsonPropertyName("utcOffsetSeconds")]
    public long? UtcOffsetSeconds { get; set; }

    /// <summary>Effective UTC offset as a string, including daylight saving.</summary>
    [JsonPropertyName("utcOffset")]
    public string? UtcOffset { get; set; }

    /// <summary>Whether daylight saving time is in effect.</summary>
    [JsonPropertyName("isDaylightSavingTime")]
    public bool? IsDaylightSavingTime { get; set; }

    /// <summary>Local time in ISO 8601 form.</summary>
    [JsonPropertyName("localTime")]
    public string? LocalTime { get; set; }

    /// <summary>Corresponding UTC time in ISO 8601 form.</summary>
    [JsonPropertyName("utcTime")]
    public string? UtcTime { get; set; }

}

/// <summary>One place in a locality hierarchy.</summary>
public class LocalityItem : ApiModel
{
    /// <summary>Localised place name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Localised description of the place.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>ISO 3166-2 name, when available.</summary>
    [JsonPropertyName("isoName")]
    public string? IsoName { get; set; }

    /// <summary>Order of this place within the locality info object.</summary>
    [JsonPropertyName("order")]
    public long? Order { get; set; }

    /// <summary>Administrative level.</summary>
    [JsonPropertyName("adminLevel")]
    public long? AdminLevel { get; set; }

    /// <summary>ISO 3166-2 code, when available.</summary>
    [JsonPropertyName("isoCode")]
    public string? IsoCode { get; set; }

    /// <summary>Wikidata item identifier, when available.</summary>
    [JsonPropertyName("wikidataId")]
    public string? WikidataId { get; set; }

    /// <summary>GeoNames identifier, when available.</summary>
    [JsonPropertyName("geonameId")]
    public long? GeonameId { get; set; }

    /// <summary>China administrative division code, when the place is in China.</summary>
    [JsonPropertyName("chinaAdminCode")]
    public string? ChinaAdminCode { get; set; }

}

/// <summary>Administrative and informative places for a locality.</summary>
public class LocalityInfo : ApiModel
{
    /// <summary>Administrative areas, most significant first.</summary>
    [JsonPropertyName("administrative")]
    public List<LocalityItem>? Administrative { get; set; }

    /// <summary>Non-administrative areas, most significant first.</summary>
    [JsonPropertyName("informative")]
    public List<LocalityItem>? Informative { get; set; }

}

/// <summary>Geolocation of an IP address: place, coordinates, and time zone.</summary>
public class Location : ApiModel
{
    /// <summary>Localised principal subdivision (state or territory) name.</summary>
    [JsonPropertyName("principalSubdivision")]
    public string? PrincipalSubdivision { get; set; }

    /// <summary>Principal subdivision name from ISO 3166-2.</summary>
    [JsonPropertyName("isoPrincipalSubdivision")]
    public string? IsoPrincipalSubdivision { get; set; }

    /// <summary>ISO 3166-2 principal subdivision code.</summary>
    [JsonPropertyName("isoPrincipalSubdivisionCode")]
    public string? IsoPrincipalSubdivisionCode { get; set; }

    /// <summary>Localised continent name.</summary>
    [JsonPropertyName("continent")]
    public string? Continent { get; set; }

    /// <summary>Continent code.</summary>
    [JsonPropertyName("continentCode")]
    public string? ContinentCode { get; set; }

    /// <summary>Most significant populated place.</summary>
    [JsonPropertyName("city")]
    public string? City { get; set; }

    /// <summary>Most granular named locality.</summary>
    [JsonPropertyName("localityName")]
    public string? LocalityName { get; set; }

    /// <summary>Postcode, when available.</summary>
    [JsonPropertyName("postcode")]
    public string? Postcode { get; set; }

    /// <summary>Latitude in decimal degrees (WGS 84).</summary>
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    /// <summary>Longitude in decimal degrees (WGS 84).</summary>
    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    /// <summary>Open Location Code (Plus Code).</summary>
    [JsonPropertyName("plusCode")]
    public string? PlusCode { get; set; }

    /// <summary>FIPS codes, omitted when unavailable.</summary>
    [JsonPropertyName("fips")]
    public FipsCodes? Fips { get; set; }

    /// <summary>Canadian census subdivision code, omitted when unavailable.</summary>
    [JsonPropertyName("csdCode")]
    public string? CsdCode { get; set; }

    /// <summary>Time zone for this location.</summary>
    [JsonPropertyName("timeZone")]
    public TimezoneResponse? TimeZone { get; set; }

    /// <summary>Administrative and informative locality hierarchy.</summary>
    [JsonPropertyName("localityInfo")]
    public LocalityInfo? LocalityInfo { get; set; }

}

/// <summary>A latitude and longitude, used by confidence-area polygons.</summary>
public class GeoPoint : ApiModel
{
    /// <summary>Latitude in decimal degrees (WGS 84).</summary>
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    /// <summary>Longitude in decimal degrees (WGS 84).</summary>
    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

}

/// <summary>An autonomous system record. Used for ASN lookups and for network carriers. Fields the API omits stay null.</summary>
public class Carrier : ApiModel
{
    /// <summary>Autonomous System Number in prefixed form, for example AS14618.</summary>
    [JsonPropertyName("asn")]
    public string? Asn { get; set; }

    /// <summary>Autonomous System Number as an integer.</summary>
    [JsonPropertyName("asnNumeric")]
    public long? AsnNumeric { get; set; }

    /// <summary>Organisation the autonomous system is registered to.</summary>
    [JsonPropertyName("organisation")]
    public string? Organisation { get; set; }

    /// <summary>Short handle assigned by the regional registry.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Regional Internet Registry the autonomous system is registered with.</summary>
    [JsonPropertyName("registry")]
    public string? Registry { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code of the registered country.</summary>
    [JsonPropertyName("registeredCountry")]
    public string? RegisteredCountry { get; set; }

    /// <summary>Localised name of the registered country.</summary>
    [JsonPropertyName("registeredCountryName")]
    public string? RegisteredCountryName { get; set; }

    /// <summary>Initial registration date (yyyy-MM-dd).</summary>
    [JsonPropertyName("registrationDate")]
    public string? RegistrationDate { get; set; }

    /// <summary>Date of the most recent registration change (yyyy-MM-dd).</summary>
    [JsonPropertyName("registrationLastChange")]
    public string? RegistrationLastChange { get; set; }

    /// <summary>Total IPv4 addresses announced by the autonomous system.</summary>
    [JsonPropertyName("totalIpv4Addresses")]
    public long? TotalIpv4Addresses { get; set; }

    /// <summary>Total IPv4 BGP prefixes announced.</summary>
    [JsonPropertyName("totalIpv4Prefixes")]
    public long? TotalIpv4Prefixes { get; set; }

    /// <summary>Total IPv4 bogon prefixes announced.</summary>
    [JsonPropertyName("totalIpv4BogonPrefixes")]
    public long? TotalIpv4BogonPrefixes { get; set; }

    /// <summary>Total IPv6 BGP prefixes announced.</summary>
    [JsonPropertyName("totalIpv6Prefixes")]
    public long? TotalIpv6Prefixes { get; set; }

    /// <summary>Total IPv6 bogon prefixes announced.</summary>
    [JsonPropertyName("totalIpv6BogonPrefixes")]
    public long? TotalIpv6BogonPrefixes { get; set; }

    /// <summary>Global rank by announced IPv4 addresses. Omitted when the system is not ranked.</summary>
    [JsonPropertyName("rank")]
    public long? Rank { get; set; }

    /// <summary>Human-readable global rank.</summary>
    [JsonPropertyName("rankText")]
    public string? RankText { get; set; }

}

/// <summary>Response from asn-info.</summary>
public class AsnInfoShortResponse : Carrier
{ }


/// <summary>BGP network for an IP address, including announcing and upstream autonomous systems.</summary>
public class IpNetwork : ApiModel
{
    /// <summary>Regional Internet Registry that administers the network block.</summary>
    [JsonPropertyName("registry")]
    public string? Registry { get; set; }

    /// <summary>Registration status recorded by the regional registry.</summary>
    [JsonPropertyName("registryStatus")]
    public string? RegistryStatus { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code of the registered country.</summary>
    [JsonPropertyName("registeredCountry")]
    public string? RegisteredCountry { get; set; }

    /// <summary>Localised name of the registered country.</summary>
    [JsonPropertyName("registeredCountryName")]
    public string? RegisteredCountryName { get; set; }

    /// <summary>Organisation the network block is registered to.</summary>
    [JsonPropertyName("organisation")]
    public string? Organisation { get; set; }

    /// <summary>Whether the network is announced on BGP and reachable globally.</summary>
    [JsonPropertyName("isReachableGlobally")]
    public bool? IsReachableGlobally { get; set; }

    /// <summary>Whether the network is bogon address space announced on BGP.</summary>
    [JsonPropertyName("isBogon")]
    public bool? IsBogon { get; set; }

    /// <summary>BGP prefix in CIDR form, when announced.</summary>
    [JsonPropertyName("bgpPrefix")]
    public string? BgpPrefix { get; set; }

    /// <summary>First address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixNetworkAddress")]
    public string? BgpPrefixNetworkAddress { get; set; }

    /// <summary>Last address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixLastAddress")]
    public string? BgpPrefixLastAddress { get; set; }

    /// <summary>Number of addresses in the prefix. IPv6 values can exceed 64 bits.</summary>
    [JsonPropertyName("totalAddresses")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAddresses { get; set; }

    /// <summary>Autonomous systems announcing this network.</summary>
    [JsonPropertyName("carriers")]
    public List<Carrier>? Carriers { get; set; }

    /// <summary>Autonomous systems seen on the hop before the announcing networks.</summary>
    [JsonPropertyName("viaCarriers")]
    public List<Carrier>? ViaCarriers { get; set; }

}

/// <summary>Hazard signals for an IP address. Every flag is nullable so a missing field is never read as false.</summary>
public class HazardReport : ApiModel
{
    /// <summary>Whether the address is known to be used by a Tor server.</summary>
    [JsonPropertyName("isKnownAsTorServer")]
    public bool? IsKnownAsTorServer { get; set; }

    /// <summary>Whether the address is known to be used by a VPN server.</summary>
    [JsonPropertyName("isKnownAsVpn")]
    public bool? IsKnownAsVpn { get; set; }

    /// <summary>Whether the address is known to be used by a proxy.</summary>
    [JsonPropertyName("isKnownAsProxy")]
    public bool? IsKnownAsProxy { get; set; }

    /// <summary>Whether the address is listed on the Spamhaus DROP list.</summary>
    [JsonPropertyName("isSpamhausDrop")]
    public bool? IsSpamhausDrop { get; set; }

    /// <summary>Whether the address is listed on the Spamhaus EDROP list.</summary>
    [JsonPropertyName("isSpamhausEdrop")]
    public bool? IsSpamhausEdrop { get; set; }

    /// <summary>Whether the announcing autonomous system is on the Spamhaus ASN-DROP list.</summary>
    [JsonPropertyName("isSpamhausAsnDrop")]
    public bool? IsSpamhausAsnDrop { get; set; }

    /// <summary>Whether the address is listed on UCEPROTECT Level 1.</summary>
    [JsonPropertyName("isBlacklistedUceprotect")]
    public bool? IsBlacklistedUceprotect { get; set; }

    /// <summary>Whether the address is listed on blocklist.de.</summary>
    [JsonPropertyName("isBlacklistedBlocklistDe")]
    public bool? IsBlacklistedBlocklistDe { get; set; }

    /// <summary>Whether the address is known to be used by an SMTP server.</summary>
    [JsonPropertyName("isKnownAsMailServer")]
    public bool? IsKnownAsMailServer { get; set; }

    /// <summary>Last detected SMTP domain using this address.</summary>
    [JsonPropertyName("mailServerDomain")]
    public string? MailServerDomain { get; set; }

    /// <summary>Whether the address is known to be used by a public router.</summary>
    [JsonPropertyName("isKnownAsPublicRouter")]
    public bool? IsKnownAsPublicRouter { get; set; }

    /// <summary>Whether the address is bogon space.</summary>
    [JsonPropertyName("isBogon")]
    public bool? IsBogon { get; set; }

    /// <summary>Whether the address is not reachable on the public Internet.</summary>
    [JsonPropertyName("isUnreachable")]
    public bool? IsUnreachable { get; set; }

    /// <summary>Likelihood from 0 to 10 that the address is in a hosting network.</summary>
    [JsonPropertyName("hostingLikelihood")]
    public long? HostingLikelihood { get; set; }

    /// <summary>Whether the announcing autonomous system operates hosting networks.</summary>
    [JsonPropertyName("isHostingAsn")]
    public bool? IsHostingAsn { get; set; }

    /// <summary>Whether the address was detected on a cellular network.</summary>
    [JsonPropertyName("isCellular")]
    public bool? IsCellular { get; set; }

    /// <summary>Whether the address is an Apple iCloud Private Relay egress.</summary>
    [JsonPropertyName("iCloudPrivateRelay")]
    public bool? ICloudPrivateRelay { get; set; }

    /// <summary>Whether the address is in a public anycast range. Nullable: a missing value is not false. Returned by the live REST API.</summary>
    [JsonPropertyName("isAnycast")]
    public bool? IsAnycast { get; set; }

}

/// <summary>Response from hazard-report.</summary>
public class HazardReportResponse : HazardReport
{ }


/// <summary>Response from ip-geolocation.</summary>
public class IpGeolocationResponse : ApiModel
{
    /// <summary>IP address the response describes.</summary>
    [JsonPropertyName("ip")]
    public string? Ip { get; set; }

    /// <summary>Locality language used for this response.</summary>
    [JsonPropertyName("localityLanguageRequested")]
    public string? LocalityLanguageRequested { get; set; }

    /// <summary>Whether the address is on the global BGP table.</summary>
    [JsonPropertyName("isReachableGlobally")]
    public bool? IsReachableGlobally { get; set; }

    /// <summary>Country for the address.</summary>
    [JsonPropertyName("country")]
    public Country? Country { get; set; }

    /// <summary>Locality and coordinates for the address.</summary>
    [JsonPropertyName("location")]
    public Location? Location { get; set; }

    /// <summary>Network and carrier details for the address.</summary>
    [JsonPropertyName("network")]
    public IpNetwork? Network { get; set; }

    /// <summary>When the geolocation data was last updated (ISO 8601, UTC).</summary>
    [JsonPropertyName("lastUpdated")]
    public string? LastUpdated { get; set; }

}

/// <summary>Response from ip-geolocation-with-confidence.</summary>
public class IpGeolocationWithConfidenceAreaResponse : IpGeolocationResponse
{
    /// <summary>Confidence of the geolocation estimate.</summary>
    [JsonPropertyName("confidence")]
    public string? Confidence { get; set; }

    /// <summary>One or more polygons, concatenated. Split them with ConfidenceAreaHelper.</summary>
    [JsonPropertyName("confidenceArea")]
    public List<GeoPoint>? ConfidenceArea { get; set; }

    /// <summary>Deployment extent of the network, in kilometres.</summary>
    [JsonPropertyName("deploymentExtentKm")]
    public long? DeploymentExtentKm { get; set; }

}

/// <summary>Response from ip-geolocation-full.</summary>
public class IpGeolocationFullResponse : IpGeolocationWithConfidenceAreaResponse
{
    /// <summary>Short description of the most significant hazard, or unknown.</summary>
    [JsonPropertyName("securityThreat")]
    public string? SecurityThreat { get; set; }

    /// <summary>Hazard signals for the address.</summary>
    [JsonPropertyName("hazardReport")]
    public HazardReport? HazardReport { get; set; }

}

/// <summary>Response from country-by-ip.</summary>
public class CountryByIpResponse : ApiModel
{
    /// <summary>IP address the response describes.</summary>
    [JsonPropertyName("ip")]
    public string? Ip { get; set; }

    /// <summary>Locality language used for this response.</summary>
    [JsonPropertyName("localityLanguageRequested")]
    public string? LocalityLanguageRequested { get; set; }

    /// <summary>Whether the address is on the global BGP table.</summary>
    [JsonPropertyName("isReachableGlobally")]
    public bool? IsReachableGlobally { get; set; }

    /// <summary>Country for the address.</summary>
    [JsonPropertyName("country")]
    public Country? Country { get; set; }

    /// <summary>When the data was last updated (ISO 8601, UTC).</summary>
    [JsonPropertyName("lastUpdated")]
    public string? LastUpdated { get; set; }

}

/// <summary>Response from network-by-ip.</summary>
public class NetworkByIpResponse : ApiModel
{
    /// <summary>IP address the response describes.</summary>
    [JsonPropertyName("ip")]
    public string? Ip { get; set; }

    /// <summary>Regional Internet Registry that administers the network block.</summary>
    [JsonPropertyName("registry")]
    public string? Registry { get; set; }

    /// <summary>Registration status recorded by the regional registry.</summary>
    [JsonPropertyName("registryStatus")]
    public string? RegistryStatus { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code of the registered country.</summary>
    [JsonPropertyName("registeredCountry")]
    public string? RegisteredCountry { get; set; }

    /// <summary>Localised name of the registered country.</summary>
    [JsonPropertyName("registeredCountryName")]
    public string? RegisteredCountryName { get; set; }

    /// <summary>Organisation the network block is registered to.</summary>
    [JsonPropertyName("organisation")]
    public string? Organisation { get; set; }

    /// <summary>Whether the network is announced on BGP and reachable globally.</summary>
    [JsonPropertyName("isReachableGlobally")]
    public bool? IsReachableGlobally { get; set; }

    /// <summary>Whether the network is bogon address space announced on BGP.</summary>
    [JsonPropertyName("isBogon")]
    public bool? IsBogon { get; set; }

    /// <summary>BGP prefix in CIDR form, when announced.</summary>
    [JsonPropertyName("bgpPrefix")]
    public string? BgpPrefix { get; set; }

    /// <summary>First address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixNetworkAddress")]
    public string? BgpPrefixNetworkAddress { get; set; }

    /// <summary>Last address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixLastAddress")]
    public string? BgpPrefixLastAddress { get; set; }

    /// <summary>Number of addresses in the prefix. IPv6 values can exceed 64 bits.</summary>
    [JsonPropertyName("totalAddresses")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAddresses { get; set; }

    /// <summary>Autonomous systems announcing this network.</summary>
    [JsonPropertyName("carriers")]
    public List<Carrier>? Carriers { get; set; }

    /// <summary>Autonomous systems seen on the hop before the announcing networks.</summary>
    [JsonPropertyName("viaCarriers")]
    public List<Carrier>? ViaCarriers { get; set; }

}

/// <summary>Response from user-agent-info.</summary>
public class UserAgentResponse : ApiModel
{
    /// <summary>Device type parsed from the user agent.</summary>
    [JsonPropertyName("device")]
    public string? Device { get; set; }

    /// <summary>Operating system parsed from the user agent.</summary>
    [JsonPropertyName("os")]
    public string? Os { get; set; }

    /// <summary>Parsed user agent.</summary>
    [JsonPropertyName("userAgent")]
    public string? UserAgent { get; set; }

    /// <summary>Device family, when available.</summary>
    [JsonPropertyName("family")]
    public string? Family { get; set; }

    /// <summary>Major version, when available.</summary>
    [JsonPropertyName("versionMajor")]
    public string? VersionMajor { get; set; }

    /// <summary>Minor version, when available.</summary>
    [JsonPropertyName("versionMinor")]
    public string? VersionMinor { get; set; }

    /// <summary>Patch version, when available.</summary>
    [JsonPropertyName("versionPatch")]
    public string? VersionPatch { get; set; }

    /// <summary>Whether the client looks like a spider or bot.</summary>
    [JsonPropertyName("isSpider")]
    public bool? IsSpider { get; set; }

    /// <summary>Whether the client looks like a mobile device.</summary>
    [JsonPropertyName("isMobile")]
    public bool? IsMobile { get; set; }

    /// <summary>Readable user-agent string.</summary>
    [JsonPropertyName("userAgentDisplay")]
    public string? UserAgentDisplay { get; set; }

}

/// <summary>Response from user-risk.</summary>
public class UserRiskResponse : ApiModel
{
    /// <summary>Risk band. Known values are Low, Moderate, and High; any other value is left as returned.</summary>
    [JsonPropertyName("risk")]
    public string? Risk { get; set; }

    /// <summary>Human-readable description of the risk assessment.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

}

/// <summary>Response from asn-info-full.</summary>
public class AsnInfoResponse : Carrier
{
    /// <summary>How many autonomous systems this system receives traffic from.</summary>
    [JsonPropertyName("totalReceivingFrom")]
    public long? TotalReceivingFrom { get; set; }

    /// <summary>Upstream autonomous systems. May be capped.</summary>
    [JsonPropertyName("receivingFrom")]
    public List<Carrier>? ReceivingFrom { get; set; }

    /// <summary>How many autonomous systems this system provides transit to.</summary>
    [JsonPropertyName("totalTransitTo")]
    public long? TotalTransitTo { get; set; }

    /// <summary>Downstream autonomous systems. May be capped.</summary>
    [JsonPropertyName("transitTo")]
    public List<Carrier>? TransitTo { get; set; }

    /// <summary>Most active service area, as one or more concatenated polygons.</summary>
    [JsonPropertyName("confidenceArea")]
    public List<GeoPoint>? ConfidenceArea { get; set; }

}

/// <summary>Response from asn-info-receiving-from.</summary>
public class AsnPeersResponse : Carrier
{
    /// <summary>How many upstream autonomous systems exist in total.</summary>
    [JsonPropertyName("totalReceivingFrom")]
    public long? TotalReceivingFrom { get; set; }

    /// <summary>This page of upstream autonomous systems.</summary>
    [JsonPropertyName("receivingFrom")]
    public List<Carrier>? ReceivingFrom { get; set; }

}

/// <summary>Response from asn-info-transit-to.</summary>
public class AsnTransitResponse : Carrier
{
    /// <summary>How many downstream autonomous systems exist in total.</summary>
    [JsonPropertyName("totalTransitTo")]
    public long? TotalTransitTo { get; set; }

    /// <summary>This page of downstream autonomous systems.</summary>
    [JsonPropertyName("transitTo")]
    public List<Carrier>? TransitTo { get; set; }

}

/// <summary>Response from asn-rank-list.</summary>
public class AsnRankListResponse : ApiModel
{
    /// <summary>Total autonomous systems available.</summary>
    [JsonPropertyName("total")]
    public long? Total { get; set; }

    /// <summary>Number of entries skipped.</summary>
    [JsonPropertyName("offset")]
    public long? Offset { get; set; }

    /// <summary>Number of entries in this page.</summary>
    [JsonPropertyName("batch")]
    public long? Batch { get; set; }

    /// <summary>Autonomous systems in this page.</summary>
    [JsonPropertyName("asns")]
    public List<Carrier>? Asns { get; set; }

}

/// <summary>One BGP prefix from prefixes-list.</summary>
public class AnnouncedPrefix : ApiModel
{
    /// <summary>Prefix in CIDR form.</summary>
    [JsonPropertyName("bgpPrefix")]
    public string? BgpPrefix { get; set; }

    /// <summary>First address of the prefix.</summary>
    [JsonPropertyName("bgpPrefixNetworkAddress")]
    public string? BgpPrefixNetworkAddress { get; set; }

    /// <summary>Last address of the prefix.</summary>
    [JsonPropertyName("bgpPrefixLastAddress")]
    public string? BgpPrefixLastAddress { get; set; }

    /// <summary>Registration status.</summary>
    [JsonPropertyName("registryStatus")]
    public string? RegistryStatus { get; set; }

    /// <summary>Whether the prefix is bogon space.</summary>
    [JsonPropertyName("isBogon")]
    public bool? IsBogon { get; set; }

    /// <summary>Whether the prefix is announced on BGP.</summary>
    [JsonPropertyName("isAnnounced")]
    public bool? IsAnnounced { get; set; }

    /// <summary>Autonomous systems announcing the prefix.</summary>
    [JsonPropertyName("carriers")]
    public List<Carrier>? Carriers { get; set; }

}

/// <summary>Response from prefixes-list.</summary>
public class PrefixesListResponse : ApiModel
{
    /// <summary>Total prefixes matching the query.</summary>
    [JsonPropertyName("total")]
    public long? Total { get; set; }

    /// <summary>Number of entries skipped.</summary>
    [JsonPropertyName("offset")]
    public long? Offset { get; set; }

    /// <summary>Number of entries in this page.</summary>
    [JsonPropertyName("batch")]
    public long? Batch { get; set; }

    /// <summary>Prefixes in this page.</summary>
    [JsonPropertyName("prefixes")]
    public List<AnnouncedPrefix>? Prefixes { get; set; }

}

/// <summary>One slice of the IPv4 address-space distribution.</summary>
public class AddressSpaceDistribution : ApiModel
{
    /// <summary>Name of the registry or slice.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>IPv4 addresses in this slice. Kept as an arbitrary-precision integer so a large count is never truncated.</summary>
    [JsonPropertyName("totalAddresses")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAddresses { get; set; }

    /// <summary>Announced IPv4 addresses in this slice. Kept as an arbitrary-precision integer so a large count is never truncated.</summary>
    [JsonPropertyName("totalAnnounced")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAnnounced { get; set; }

    /// <summary>Bogon IPv4 addresses announced in this slice.</summary>
    [JsonPropertyName("totalBogon")]
    public long? TotalBogon { get; set; }

    /// <summary>Breakdown by regional registry, when this slice is the global total.</summary>
    [JsonPropertyName("rirs")]
    public List<AddressSpaceDistribution>? Rirs { get; set; }

}

/// <summary>Response from address-space-stats-ipv4.</summary>
public class AddressSpaceStatsIpv4Response : ApiModel
{
    /// <summary>IPv4 addresses included in the distribution. Kept as an arbitrary-precision integer so a large count is never truncated.</summary>
    [JsonPropertyName("totalAddresses")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAddresses { get; set; }

    /// <summary>Announced IPv4 addresses included in the distribution. Kept as an arbitrary-precision integer so a large count is never truncated.</summary>
    [JsonPropertyName("totalAnnounced")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAnnounced { get; set; }

    /// <summary>Bogon IPv4 addresses announced.</summary>
    [JsonPropertyName("totalBogon")]
    public long? TotalBogon { get; set; }

    /// <summary>Distribution by regional registry.</summary>
    [JsonPropertyName("distribution")]
    public List<AddressSpaceDistribution>? Distribution { get; set; }

    /// <summary>When the response was last updated (ISO 8601).</summary>
    [JsonPropertyName("updated")]
    public string? Updated { get; set; }

    /// <summary>BGP data timestamp (ISO 8601).</summary>
    [JsonPropertyName("bgpDataTimeStamp")]
    public string? BgpDataTimeStamp { get; set; }

    /// <summary>Registry data timestamp (ISO 8601).</summary>
    [JsonPropertyName("registryDataTimeStamp")]
    public string? RegistryDataTimeStamp { get; set; }

}

/// <summary>A CIDR tree node, an announced network, or a registered block inside network-by-cidr. Unused fields stay null.</summary>
public class CidrNetwork : ApiModel
{
    /// <summary>CIDR of this node.</summary>
    [JsonPropertyName("cidr")]
    public string? Cidr { get; set; }

    /// <summary>Kind of node, such as range.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>How many blocks this range divides into.</summary>
    [JsonPropertyName("deepCount")]
    public long? DeepCount { get; set; }

    /// <summary>Addresses in this range covered by a BGP announcement. IPv6 values can exceed 64 bits.</summary>
    [JsonPropertyName("totalAnnounced")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAnnounced { get; set; }

    /// <summary>Total addresses in this range. IPv6 values can exceed 64 bits.</summary>
    [JsonPropertyName("size")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? Size { get; set; }

    /// <summary>Announced bogon blocks inside this range.</summary>
    [JsonPropertyName("bogonsCount")]
    public long? BogonsCount { get; set; }

    /// <summary>Child blocks. The recursive tree is not always populated; registered blocks use start and end address.</summary>
    [JsonPropertyName("subnets")]
    [JsonConverter(typeof(CidrSubnetListConverter))]
    public List<CidrNetwork>? Subnets { get; set; }

    /// <summary>Regional Internet Registry for this network.</summary>
    [JsonPropertyName("registry")]
    public string? Registry { get; set; }

    /// <summary>Registration status.</summary>
    [JsonPropertyName("registryStatus")]
    public string? RegistryStatus { get; set; }

    /// <summary>ISO 3166-1 alpha-2 code of the registered country.</summary>
    [JsonPropertyName("registeredCountry")]
    public string? RegisteredCountry { get; set; }

    /// <summary>Localised registered country name.</summary>
    [JsonPropertyName("registeredCountryName")]
    public string? RegisteredCountryName { get; set; }

    /// <summary>Organisation the block is registered to.</summary>
    [JsonPropertyName("organisation")]
    public string? Organisation { get; set; }

    /// <summary>Whether the network is reachable on the global BGP table.</summary>
    [JsonPropertyName("isReachableGlobally")]
    public bool? IsReachableGlobally { get; set; }

    /// <summary>Whether the network is bogon space.</summary>
    [JsonPropertyName("isBogon")]
    public bool? IsBogon { get; set; }

    /// <summary>Announced BGP prefix.</summary>
    [JsonPropertyName("bgpPrefix")]
    public string? BgpPrefix { get; set; }

    /// <summary>First address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixNetworkAddress")]
    public string? BgpPrefixNetworkAddress { get; set; }

    /// <summary>Last address of the BGP prefix.</summary>
    [JsonPropertyName("bgpPrefixLastAddress")]
    public string? BgpPrefixLastAddress { get; set; }

    /// <summary>Addresses in the prefix. IPv6 values can exceed 64 bits.</summary>
    [JsonPropertyName("totalAddresses")]
    [JsonConverter(typeof(BigIntegerJsonConverter))]
    public BigInteger? TotalAddresses { get; set; }

    /// <summary>Announcing autonomous systems.</summary>
    [JsonPropertyName("carriers")]
    public List<Carrier>? Carriers { get; set; }

    /// <summary>Upstream autonomous systems.</summary>
    [JsonPropertyName("viaCarriers")]
    public List<Carrier>? ViaCarriers { get; set; }

    /// <summary>Registered blocks covering this network.</summary>
    [JsonPropertyName("totalSubnets")]
    public long? TotalSubnets { get; set; }

    /// <summary>First address of a registered block.</summary>
    [JsonPropertyName("startAddress")]
    public string? StartAddress { get; set; }

    /// <summary>Last address of a registered block.</summary>
    [JsonPropertyName("endAddress")]
    public string? EndAddress { get; set; }

}

/// <summary>Response from network-by-cidr.</summary>
public class NetworkByCidrResponse : ApiModel
{
    /// <summary>CIDR this response describes.</summary>
    [JsonPropertyName("cidr")]
    public string? Cidr { get; set; }

    /// <summary>The containing CIDR, one bit shorter.</summary>
    [JsonPropertyName("parent")]
    public string? Parent { get; set; }

    /// <summary>Ranges and announced networks that cover the request.</summary>
    [JsonPropertyName("networks")]
    public List<CidrNetwork>? Networks { get; set; }

    /// <summary>Announced network for the requested CIDR, when one matches.</summary>
    [JsonPropertyName("network")]
    public CidrNetwork? Network { get; set; }

}

/// <summary>One geolocated Tor exit node.</summary>
public class TorExitNode : ApiModel
{
    /// <summary>Exit node address.</summary>
    [JsonPropertyName("ip")]
    public string? Ip { get; set; }

    /// <summary>Localised country name.</summary>
    [JsonPropertyName("countryName")]
    public string? CountryName { get; set; }

    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; set; }

    /// <summary>Autonomous systems announcing the address.</summary>
    [JsonPropertyName("carriers")]
    public List<Carrier>? Carriers { get; set; }

}

/// <summary>Response from tor-exit-nodes-list.</summary>
public class TorExitNodesResponse : ApiModel
{
    /// <summary>Total exit nodes available.</summary>
    [JsonPropertyName("total")]
    public long? Total { get; set; }

    /// <summary>Number of entries skipped.</summary>
    [JsonPropertyName("offset")]
    public long? Offset { get; set; }

    /// <summary>Number of entries in this page.</summary>
    [JsonPropertyName("batch")]
    public long? Batch { get; set; }

    /// <summary>Exit nodes in this page.</summary>
    [JsonPropertyName("nodes")]
    public List<TorExitNode>? Nodes { get; set; }

}

/// <summary>Response from email-verify.</summary>
public class EmailVerificationResponse : ApiModel
{
    /// <summary>Email address that was checked.</summary>
    [JsonPropertyName("inputData")]
    public string? InputData { get; set; }

    /// <summary>Whether the address passed every check.</summary>
    [JsonPropertyName("isValid")]
    public bool? IsValid { get; set; }

    /// <summary>Whether the address matches a valid email pattern.</summary>
    [JsonPropertyName("isSyntaxValid")]
    public bool? IsSyntaxValid { get; set; }

    /// <summary>Whether the domain accepts mail.</summary>
    [JsonPropertyName("isMailServerDefined")]
    public bool? IsMailServerDefined { get; set; }

    /// <summary>Whether the domain is known for sending spam.</summary>
    [JsonPropertyName("isKnownSpammerDomain")]
    public bool? IsKnownSpammerDomain { get; set; }

    /// <summary>Whether the domain is a disposable mail service.</summary>
    [JsonPropertyName("isDisposable")]
    public bool? IsDisposable { get; set; }

}

/// <summary>Response from phone-number-validate.</summary>
public class PhoneValidationResponse : ApiModel
{
    /// <summary>Whether the number is valid and dialable.</summary>
    [JsonPropertyName("isValid")]
    public bool? IsValid { get; set; }

    /// <summary>Number in E.164 form.</summary>
    [JsonPropertyName("e164Format")]
    public string? E164Format { get; set; }

    /// <summary>Number in international format.</summary>
    [JsonPropertyName("internationalFormat")]
    public string? InternationalFormat { get; set; }

    /// <summary>Number in national format.</summary>
    [JsonPropertyName("nationalFormat")]
    public string? NationalFormat { get; set; }

    /// <summary>Estimated location, in the requested language.</summary>
    [JsonPropertyName("location")]
    public string? Location { get; set; }

    /// <summary>Line type, such as MOBILE or FIXED_LINE. Unknown values are left as returned.</summary>
    [JsonPropertyName("lineType")]
    public string? LineType { get; set; }

    /// <summary>Country associated with the number.</summary>
    [JsonPropertyName("country")]
    public Country? Country { get; set; }

}

/// <summary>Response from phone-number-validate-by-ip. Same shape as phone-number-validate.</summary>
public class PhoneValidationByIpResponse : PhoneValidationResponse
{ }


/// <summary>Response from reverse-geocode.</summary>
public class ReverseGeocodeResponse : ApiModel
{
    /// <summary>Latitude that was requested.</summary>
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    /// <summary>Longitude that was requested.</summary>
    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    /// <summary>Locality language used for this response.</summary>
    [JsonPropertyName("localityLanguageRequested")]
    public string? LocalityLanguageRequested { get; set; }

    /// <summary>Localised continent name.</summary>
    [JsonPropertyName("continent")]
    public string? Continent { get; set; }

    /// <summary>Continent code.</summary>
    [JsonPropertyName("continentCode")]
    public string? ContinentCode { get; set; }

    /// <summary>Localised country name.</summary>
    [JsonPropertyName("countryName")]
    public string? CountryName { get; set; }

    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; set; }

    /// <summary>Localised principal subdivision name.</summary>
    [JsonPropertyName("principalSubdivision")]
    public string? PrincipalSubdivision { get; set; }

    /// <summary>ISO 3166-2 principal subdivision code.</summary>
    [JsonPropertyName("principalSubdivisionCode")]
    public string? PrincipalSubdivisionCode { get; set; }

    /// <summary>Most significant populated place.</summary>
    [JsonPropertyName("city")]
    public string? City { get; set; }

    /// <summary>Most granular named locality.</summary>
    [JsonPropertyName("locality")]
    public string? Locality { get; set; }

    /// <summary>Postcode, when available.</summary>
    [JsonPropertyName("postcode")]
    public string? Postcode { get; set; }

    /// <summary>Open Location Code (Plus Code).</summary>
    [JsonPropertyName("plusCode")]
    public string? PlusCode { get; set; }

    /// <summary>FIPS codes, omitted when unavailable.</summary>
    [JsonPropertyName("fips")]
    public FipsCodes? Fips { get; set; }

    /// <summary>Canadian census subdivision code, omitted when unavailable.</summary>
    [JsonPropertyName("csdCode")]
    public string? CsdCode { get; set; }

    /// <summary>Administrative and informative locality hierarchy.</summary>
    [JsonPropertyName("localityInfo")]
    public LocalityInfo? LocalityInfo { get; set; }

}

/// <summary>Response from reverse-geocode-with-timezone.</summary>
public class ReverseGeocodeWithTimezoneResponse : ReverseGeocodeResponse
{
    /// <summary>Time zone at the requested coordinate.</summary>
    [JsonPropertyName("timeZone")]
    public TimezoneResponse? TimeZone { get; set; }

}
