using System.Text.Json;
using BigDataCloud.Models;

namespace BigDataCloud.Tests;

public class GraphQlSelectionTests
{
    private const string EmptyData = """
        {"data":{"ipData":{},"countryInfo":{},"userAgent":{},"asnInfo":{},"timezoneInfo":{},"locationData":{},"emailVerification":{},"phoneNumber":{},"asnInfoFull":{},"network":{},"inetnum":{},"ipV4":{}}}
        """;

    [Fact]
    public async Task Selections_UseLiveFields()
    {
        var handler = new RecordingHandler(EmptyData);
        using var client = ClientFactory.Create(handler);

        await client.GraphQL.IpGeolocation.IpDataAsync();
        await client.GraphQL.IpGeolocation.IpDataAsync(ExampleValues.Ip, q => q
            .IpAddress()
            .LatLng()
            .Confidence()
            .Country(c => c.IsoNames().WorldBank().Currency().FlagEmoji())
            .Locality(l => l.IsoSubdivision().Administrative())
            .Timezone()
            .HazardReport()
            .Network());
        await client.GraphQL.IpGeolocation.CountryInfoAsync(ExampleValues.CountryCode);
        await client.GraphQL.IpGeolocation.UserAgentAsync("Mozilla/5.0");
        await client.GraphQL.IpGeolocation.AsnInfoAsync(ExampleValues.Asn);
        await client.GraphQL.IpGeolocation.TimezoneInfoAsync(ExampleValues.TimeZoneId);
        await client.GraphQL.ReverseGeocoding.LocationDataAsync(ExampleValues.Latitude, ExampleValues.Longitude);
        await client.GraphQL.ReverseGeocoding.LocationDataAsync(
            ExampleValues.Latitude,
            ExampleValues.Longitude,
            q => q.LatLng().Country(c => c.Currency()).Locality(l => l.Administrative()).Timezone());
        await client.GraphQL.Verification.EmailVerificationAsync(ExampleValues.Email);
        await client.GraphQL.Verification.PhoneNumberAsync(ExampleValues.Phone, ExampleValues.PhoneCountryCode, ExampleValues.Ip);
        await client.GraphQL.NetworkEngineering.AsnInfoFullAsync(ExampleValues.Asn);
        await client.GraphQL.NetworkEngineering.AsnInfoFullAsync(
            ExampleValues.Asn,
            q => q.BasicInfo().ReceivingFrom().TransitTo().ConfidenceArea());
        await client.GraphQL.NetworkEngineering.NetworkByIpAsync(ExampleValues.Ip);
        await client.GraphQL.NetworkEngineering.InetnumAsync(ExampleValues.Ip);
        await client.GraphQL.NetworkEngineering.IPv4AddressSpaceAsync();

        Assert.NotEmpty(handler.Requests);
        foreach (var request in handler.Requests)
        {
            using var body = JsonDocument.Parse(request.Body!);
            var query = body.RootElement.GetProperty("query").GetString()!;
            var roots = ParseQuery(query);
            Assert.NotEmpty(roots);
            foreach (var root in roots)
            {
                Assert.True(Types.TryGetValue(root.Name, out var type), $"Unknown root {root.Name}.");
                Walk(type!, root.Children, root.Name);
            }
        }

        var countryInfo = Query(handler, "countryInfo");
        Assert.Contains("currency { code isoName numericCode minorUnits }", countryInfo);
        Assert.DoesNotContain("currency { code name }", countryInfo);
    }

    [Fact]
    public void Currency_MapsRestNameAndGraphQlIsoName()
    {
        var rest = JsonSerializer.Deserialize<Currency>(
            """{"numericCode":36,"code":"AUD","name":"Australian Dollar","minorUnits":2}""",
            JsonDefaults.Options);
        Assert.Equal("Australian Dollar", rest!.Name);
        Assert.Null(rest.IsoName);

        var graphQl = JsonSerializer.Deserialize<Currency>(
            """{"numericCode":36,"code":"AUD","isoName":"Australian Dollar","minorUnits":2}""",
            JsonDefaults.Options);
        Assert.Null(graphQl!.Name);
        Assert.Equal("Australian Dollar", graphQl.IsoName);
        Assert.Equal(36, graphQl.NumericCode);
        Assert.Equal(2, graphQl.MinorUnits);
    }

    private static string Query(RecordingHandler handler, string root) =>
        handler.Requests.Select(r => r.Body!).Single(body => body.Contains(root + "(", StringComparison.Ordinal));

    private static List<Selection> ParseQuery(string text)
    {
        var index = 0;
        Skip(text, ref index);
        if (text.AsSpan(index).StartsWith("query") || text.AsSpan(index).StartsWith("mutation"))
        {
            while (index < text.Length && text[index] != '{' && text[index] != '(')
                index++;
            if (index < text.Length && text[index] == '(')
                SkipGroup(text, ref index, '(', ')');
        }

        Skip(text, ref index);
        if (index < text.Length && text[index] == '{')
            index++;
        return ParseFields(text, ref index);
    }

    private static void Walk(GqlType type, List<Selection> fields, string path)
    {
        foreach (var field in fields)
        {
            Assert.True(type.Fields.TryGetValue(field.Name, out var child), $"{path}.{field.Name} is not a live field.");
            if (field.Children.Count == 0)
                Assert.True(child is null, $"{path}.{field.Name} is an object and needs a subselection.");
            else
            {
                Assert.True(child is not null, $"{path}.{field.Name} is a scalar.");
                Walk(child!, field.Children, path + "." + field.Name);
            }
        }
    }

    private static List<Selection> ParseFields(string text, ref int index)
    {
        var fields = new List<Selection>();
        while (index < text.Length)
        {
            Skip(text, ref index);
            if (index >= text.Length || text[index] is '}' or ')')
                break;

            if (!char.IsLetter(text[index]) && text[index] != '_')
            {
                index++;
                continue;
            }

            var start = index;
            while (index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] == '_'))
                index++;
            var name = text[start..index];
            if (name is "query" or "mutation")
                continue;

            Skip(text, ref index);
            if (index < text.Length && text[index] == '(')
                SkipGroup(text, ref index, '(', ')');

            Skip(text, ref index);
            var children = new List<Selection>();
            if (index < text.Length && text[index] == '{')
            {
                index++;
                children = ParseFields(text, ref index);
                if (index < text.Length && text[index] == '}')
                    index++;
            }

            fields.Add(new Selection(name, children));
        }

        return fields;
    }

    private static void Skip(string text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
            index++;
    }

    private static void SkipGroup(string text, ref int index, char open, char close)
    {
        var depth = 0;
        do
        {
            if (text[index] == open)
                depth++;
            else if (text[index] == close)
                depth--;
            index++;
        }
        while (index < text.Length && depth > 0);
    }

    private sealed record Selection(string Name, List<Selection> Children);

    private sealed class GqlType
    {
        public GqlType(params (string Name, GqlType? Child)[] fields)
        {
            foreach (var (name, child) in fields)
                Fields[name] = child;
        }

        public Dictionary<string, GqlType?> Fields { get; } = new(StringComparer.Ordinal);

        public static GqlType Scalar(params string[] names) =>
            new(names.Select(name => (name, (GqlType?)null)).ToArray());
    }

    private static readonly GqlType Currency = GqlType.Scalar("numericCode", "code", "isoName", "minorUnits");
    private static readonly GqlType Timezone = GqlType.Scalar(
        "ianaTimeId", "displayName", "effectiveTimeZoneFull", "effectiveTimeZoneShort",
        "utcOffsetSeconds", "utcOffset", "isDaylightSavingTime", "localTime");
    private static readonly GqlType WbValue = GqlType.Scalar("id", "iso2Code", "value");
    private static readonly GqlType LatLng = GqlType.Scalar("latitude", "longitude", "plusCode");
    private static readonly GqlType Confidence = GqlType.Scalar("value", "description");
    private static readonly GqlType IpAddress = GqlType.Scalar("ipString", "ipNumeric", "addressFamily");
    private static readonly GqlType UserRisk = GqlType.Scalar("risk", "description");
    private static readonly GqlType LocProperty = GqlType.Scalar(
        "order", "adminLevel", "name", "description", "isoName", "isoCode", "wikidataId", "geonameId", "chinaAdminCode");
    private static readonly GqlType Locality = new(
        ("continent", null), ("continentCode", null), ("principalSubdivision", null),
        ("isoPrincipalSubdivision", null), ("isoPrincipalSubdivisionCode", null),
        ("city", null), ("localityName", null), ("postcode", null), ("csdCode", null),
        ("administrative", LocProperty), ("informative", LocProperty), ("allProperties", LocProperty));
    private static readonly GqlType Country = new(
        ("isoAlpha2", null), ("isoAlpha3", null), ("m49Code", null), ("name", null),
        ("isoName", null), ("isoNameFull", null), ("unRegion", null), ("callingCode", null),
        ("countryFlagEmoji", null), ("wikidataId", null), ("geonameId", null), ("isIndependent", null),
        ("currency", Currency), ("wbRegion", WbValue), ("wbIncomeLevel", WbValue));
    private static readonly GqlType HazardReport = new(
        ("securityThreat", null), ("isKnownAsTorServer", null), ("isKnownAsVpn", null), ("isKnownAsProxy", null),
        ("isKnownAsMailServer", null), ("mailServerDomain", null), ("isKnownAsPublicRouter", null),
        ("isBogon", null), ("isUnreachable", null), ("isSpamhausDrop", null), ("isSpamhausEdrop", null),
        ("isSpamhausAsnDrop", null), ("isBlacklistedUceprotect", null), ("isBlacklistedBlocklistDe", null),
        ("hostingLikelihood", null), ("isHostingAsn", null), ("isCellular", null), ("iCloudPrivateRelay", null),
        ("userRisk", UserRisk));
    private static readonly GqlType Cidr = new(
        ("cidrString", null), ("networkLength", null), ("totalIps", null),
        ("firstIp", IpAddress), ("lastIp", IpAddress));
    private static readonly GqlType AsnInfo = GqlType.Scalar(
        "asn", "asnNumeric", "organisation", "name", "registry", "registeredCountry",
        "rank", "rankText", "totalIpv4Addresses", "totalIpv4Prefixes", "totalIpv6Prefixes");
    private static readonly GqlType AsnInfoFull = new(
        ("asn", null), ("asnNumeric", null), ("organisation", null), ("name", null), ("registry", null),
        ("rank", null), ("rankText", null), ("totalIpv4Addresses", null), ("totalIpv4Prefixes", null),
        ("totalIpv6Prefixes", null), ("totalReceivingFrom", null), ("totalTransitTo", null),
        ("registeredCountry", Country), ("receivingFrom", AsnInfo), ("transitTo", AsnInfo),
        ("confidenceArea", LatLng));
    private static readonly GqlType Network = new(
        ("registryStatus", null), ("isBogon", null),
        ("bgpPrefix", Cidr), ("carriers", AsnInfo), ("viaCarriers", AsnInfo));
    private static readonly GqlType Inetnum = new(
        ("registry", null), ("countryCode", null), ("organisation", null), ("description", null),
        ("firstIp", IpAddress), ("lastIp", IpAddress));
    private static readonly GqlType RirMetric = GqlType.Scalar("name", "total", "bogon", "announced");
    private static readonly GqlType AddressSpaceIpv4 = new(
        ("bgpDataTimestamp", null), ("total", null), ("announced", null), ("bogon", null),
        ("distribution", RirMetric));
    private static readonly GqlType IpData = new(
        ("ipAddress", IpAddress), ("latLng", LatLng), ("confidence", Confidence), ("country", Country),
        ("locality", Locality), ("timezone", Timezone), ("hazardReport", HazardReport), ("network", Network));
    private static readonly GqlType LocationData = new(
        ("latLng", LatLng), ("country", Country), ("locality", Locality), ("timezone", Timezone));
    private static readonly GqlType UserAgent = GqlType.Scalar(
        "device", "os", "family", "isMobile", "isSpider", "userAgentDisplay");
    private static readonly GqlType EmailVerification = GqlType.Scalar(
        "inputData", "isValid", "isSyntaxValid", "isMailServerDefined", "isKnownSpammerDomain", "isDisposable");
    private static readonly GqlType PhoneNumber = new(
        ("isValid", null), ("e164Format", null), ("internationalFormat", null), ("nationalFormat", null),
        ("lineType", null), ("country", Country));

    private static readonly Dictionary<string, GqlType> Types = new(StringComparer.Ordinal)
    {
        ["ipData"] = IpData,
        ["countryInfo"] = Country,
        ["userAgent"] = UserAgent,
        ["asnInfo"] = AsnInfo,
        ["timezoneInfo"] = Timezone,
        ["locationData"] = LocationData,
        ["emailVerification"] = EmailVerification,
        ["phoneNumber"] = PhoneNumber,
        ["asnInfoFull"] = AsnInfoFull,
        ["network"] = Network,
        ["inetnum"] = Inetnum,
        ["ipV4"] = AddressSpaceIpv4,
    };
}
