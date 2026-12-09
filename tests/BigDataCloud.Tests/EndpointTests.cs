using System.Collections;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using BigDataCloud.Models;

namespace BigDataCloud.Tests;

public class EndpointTests
{
    public static IEnumerable<object[]> Cases()
    {
        yield return Case("asn-info", static c => c.IpGeolocation.GetAsnInfoAsync(ExampleValues.Asn), "asn", "localityLanguage");
        yield return Case("country-by-ip", static c => c.IpGeolocation.GetCountryByIpAsync(), null, "ip");
        yield return Case("country-info", static c => c.IpGeolocation.GetCountryInfoAsync(ExampleValues.CountryCode), "code", "localityLanguage");
        yield return Case("hazard-report", static c => c.IpGeolocation.GetHazardReportAsync(), null, "ip");
        yield return Case("ip-geolocation", static c => c.IpGeolocation.GetAsync(), null, "localityLanguage");
        yield return Case("ip-geolocation-full", static c => c.IpGeolocation.GetFullAsync(), null, "ip");
        yield return Case("ip-geolocation-with-confidence", static c => c.IpGeolocation.GetWithConfidenceAreaAsync(), null, "ip");
        yield return Case("network-by-ip", static c => c.IpGeolocation.GetNetworkByIpAsync(), null, "localityLanguage");
        yield return Case("timezone-by-ip", static c => c.IpGeolocation.GetTimezoneByIpAsync(), null, "utcReference");
        yield return Case("timezone-info", static c => c.IpGeolocation.GetTimezoneByIanaIdAsync(ExampleValues.TimeZoneId), "timeZoneId", "utcReference");
        yield return Case("user-agent-info", static c => c.IpGeolocation.ParseUserAgentAsync("Mozilla/5.0"), "userAgentRaw", null);
        yield return Case("user-risk", static c => c.IpGeolocation.GetUserRiskAsync(), null, "ip");
        yield return Case("asn-info-full", static c => c.NetworkEngineering.GetAsnInfoFullAsync(ExampleValues.Asn), "asn", "peersCap");
        yield return Case("asn-info-receiving-from", static c => c.NetworkEngineering.GetReceivingFromAsync(ExampleValues.Asn), "batchSize", "localityLanguage");
        yield return Case("asn-info-transit-to", static c => c.NetworkEngineering.GetTransitToAsync(ExampleValues.Asn), "offset", "localityLanguage");
        yield return Case("asn-rank-list", static c => c.NetworkEngineering.GetAsnRankListAsync(), null, "sort");
        yield return Case("prefixes-list", static c => c.NetworkEngineering.GetBgpPrefixesAsync(), null, "bogonsOnly");
        yield return Case("address-space-stats-ipv4", static c => c.NetworkEngineering.GetAddressSpaceStatsIpv4Async(), null, null);
        yield return Case("network-by-cidr", static c => c.NetworkEngineering.GetNetworksByCidrAsync(ExampleValues.Cidr), "cidr", "depthLimit");
        yield return Case("tor-exit-nodes-list", static c => c.NetworkEngineering.GetTorExitNodesAsync(), null, "order");
        yield return Case("email-verify", static c => c.Verification.VerifyEmailAsync(ExampleValues.Email), "emailAddress", null);
        yield return Case("phone-number-validate", static c => c.Verification.ValidatePhoneAsync(ExampleValues.Phone, ExampleValues.PhoneCountryCode), "countryCode", "localityLanguage");
        yield return Case("phone-number-validate-by-ip", static c => c.Verification.ValidatePhoneByIpAsync(ExampleValues.Phone), "number", "ip");
        yield return Case("reverse-geocode", static c => c.ReverseGeocoding.ReverseGeocodeAsync(ExampleValues.Latitude, ExampleValues.Longitude), "latitude", "localityLanguage");
        yield return Case("reverse-geocode-with-timezone", static c => c.ReverseGeocoding.ReverseGeocodeWithTimezoneAsync(ExampleValues.Latitude, ExampleValues.Longitude), "longitude", "localityLanguage");
        yield return Case("timezone-by-location", static c => c.ReverseGeocoding.GetTimezoneByLocationAsync(ExampleValues.Latitude, ExampleValues.Longitude), "latitude", "utcReference");
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Endpoint_SendsHeaderAndDecodesFixture(string id, Func<BigDataCloudClient, Task<ApiModel>> call, string? present, string? absent)
    {
        var handler = new RecordingHandler(ClientFactory.Fixture(id));
        using var client = ClientFactory.Create(handler);

        var model = await call(client);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("GET", request.Method);
        Assert.Equal("/data/" + id, request.Uri!.AbsolutePath);
        Assert.Equal("test-key", request.ApiKeyHeader);
        Assert.Contains(BigDataCloudClient.UserAgent, request.UserAgent);
        Assert.DoesNotContain("key=", request.Uri.Query);
        if (present is not null)
            Assert.Contains(present + "=", request.Uri.Query);
        if (absent is not null)
            Assert.DoesNotContain(absent + "=", request.Uri.Query);

        Assert.Equal("kept-by-passthrough", model.Raw.GetProperty("zzUnknownFutureField").GetString());
        Assert.Equal("kept-by-passthrough", model.Extra!["zzUnknownFutureField"].GetString());
        AssertMapped(id, model.Raw, model);
    }

    [Fact]
    public async Task OptionalParameters_UseWireNamesOnlyWhenSet()
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        await client.NetworkEngineering.GetBgpPrefixesAsync();
        Assert.Equal(string.Empty, handler.Requests[0].Uri!.Query);

        await client.NetworkEngineering.GetBgpPrefixesAsync(
            asn: ExampleValues.Asn,
            ipv4: false,
            batchSize: 10,
            offset: 2,
            bogonsOnly: true,
            sort: "rank",
            order: "desc",
            localityLanguage: "en");
        var prefixes = handler.Requests[1].Uri!.Query;
        Assert.Contains("asn=" + ExampleValues.Asn, prefixes);
        Assert.Contains("isv4=false", prefixes);
        Assert.Contains("batchSize=10", prefixes);
        Assert.Contains("offset=2", prefixes);
        Assert.Contains("bogonsOnly=true", prefixes);
        Assert.Contains("sort=rank", prefixes);
        Assert.Contains("order=desc", prefixes);
        Assert.Contains("localityLanguage=en", prefixes);

        await client.NetworkEngineering.GetAsnInfoFullAsync(ExampleValues.Asn, peersCap: 5, localityLanguage: "en");
        Assert.Contains("peersCap=5", handler.Requests[2].Uri!.Query);

        await client.NetworkEngineering.GetNetworksByCidrAsync(ExampleValues.Cidr, depthLimit: 2, subnetsBatchSize: 5, subnetsOffset: 1);
        var cidr = handler.Requests[3].Uri!.Query;
        Assert.Contains("depthLimit=2", cidr);
        Assert.Contains("subnetsBatchSize=5", cidr);
        Assert.Contains("subnetsOffset=1", cidr);

        await client.IpGeolocation.GetTimezoneByIpAsync(ExampleValues.Ip, utcReferenceSeconds: 10);
        Assert.Contains("utcReference=10", handler.Requests[4].Uri!.Query);

        await client.ReverseGeocoding.GetTimezoneByLocationAsync(ExampleValues.Latitude, ExampleValues.Longitude, utcReferenceSeconds: 3);
        Assert.Contains("utcReference=3", handler.Requests[5].Uri!.Query);

        await client.NetworkEngineering.GetReceivingFromAsync(ExampleValues.Asn);
        var page = handler.Requests[6].Uri!.Query;
        Assert.Contains("batchSize=10", page);
        Assert.Contains("offset=0", page);
        Assert.DoesNotContain("localityLanguage=", page);

        await client.NetworkEngineering.GetAsnRankListAsync(batchSize: 5, offset: 1, sort: "rank", order: "asc", localityLanguage: "fr");
        Assert.Contains("sort=rank", handler.Requests[7].Uri!.Query);

        await client.NetworkEngineering.GetTorExitNodesAsync(sort: "ip", order: "desc");
        Assert.Contains("order=desc", handler.Requests[8].Uri!.Query);
    }

    [Fact]
    public async Task DeprecatedAsnAlias_CallsFullEndpoint()
    {
        var handler = new RecordingHandler(ClientFactory.Fixture("asn-info-full"));
        using var client = ClientFactory.Create(handler);

#pragma warning disable CS0618
        var model = await client.NetworkEngineering.GetAsnInfoExtendedAsync(ExampleValues.Asn);
#pragma warning restore CS0618

        Assert.Equal("/data/asn-info-full", handler.Requests[0].Uri!.AbsolutePath);
        Assert.Equal("kept-by-passthrough", model.Extra!["zzUnknownFutureField"].GetString());
    }

    [Fact]
    public async Task NullBoolean_StaysNull()
    {
        var handler = new RecordingHandler("""{"isKnownAsTorServer":null}""");
        using var client = ClientFactory.Create(handler);

        var report = await client.IpGeolocation.GetHazardReportAsync(ExampleValues.Ip);

        Assert.Null(report.IsKnownAsTorServer);
        Assert.Null(report.IsAnycast);
        Assert.Null(report.HostingLikelihood);
    }

    [Fact]
    public async Task NestedUnknownField_IsKeptOnThatObject()
    {
        var handler = new RecordingHandler("""{"isoAlpha2":"AU","zzNested":true}""");
        using var client = ClientFactory.Create(handler);

        var country = await client.IpGeolocation.GetCountryInfoAsync("AU");

        Assert.Equal("AU", country.IsoAlpha2);
        Assert.True(country.Extra!["zzNested"].GetBoolean());
    }

    private static object[] Case<T>(
        string id,
        Func<BigDataCloudClient, Task<T>> call,
        string? present,
        string? absent)
        where T : ApiModel
    {
        Func<BigDataCloudClient, Task<ApiModel>> wrapped = async client => await call(client);
        return [id, wrapped, present!, absent!];
    }

    private static void AssertMapped(string context, JsonElement json, object model)
    {
        var props = model.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>() is null
                && p.GetCustomAttribute<JsonExtensionDataAttribute>() is null)
            .ToDictionary(
                p => p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                    ?? JsonNamingPolicy.CamelCase.ConvertName(p.Name),
                p => p);

        foreach (var property in json.EnumerateObject())
        {
            if (property.Name == "zzUnknownFutureField")
                continue;

            Assert.True(props.ContainsKey(property.Name), $"{context}: {model.GetType().Name} is missing {property.Name}");
            var actual = props[property.Name].GetValue(model);
            switch (property.Value.ValueKind)
            {
                case JsonValueKind.Null:
                    Assert.True(actual is null, $"{context}.{property.Name} should be null");
                    break;
                case JsonValueKind.Object:
                    Assert.NotNull(actual);
                    AssertMapped(context + "." + property.Name, property.Value, actual!);
                    break;
                case JsonValueKind.Array:
                    Assert.NotNull(actual);
                    var items = ((IEnumerable)actual!).Cast<object?>().ToList();
                    var index = 0;
                    foreach (var element in property.Value.EnumerateArray())
                    {
                        if (element.ValueKind != JsonValueKind.Object)
                            continue;
                        Assert.True(index < items.Count, $"{context}.{property.Name}[{index}] was not decoded");
                        Assert.NotNull(items[index]);
                        AssertMapped($"{context}.{property.Name}[{index}]", element, items[index]!);
                        index++;
                    }
                    break;
                case JsonValueKind.String:
                    Assert.Equal(property.Value.GetString(), actual as string);
                    break;
                case JsonValueKind.Number when actual is double number:
                    Assert.Equal(property.Value.GetDouble(), number);
                    break;
                case JsonValueKind.Number when actual is long number:
                    Assert.Equal(property.Value.GetInt64(), number);
                    break;
                case JsonValueKind.Number when actual is BigInteger number:
                    Assert.Equal(
                        BigInteger.Parse(property.Value.GetRawText(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                        number);
                    break;
                case JsonValueKind.Number when actual is int number:
                    Assert.Equal(property.Value.GetInt32(), number);
                    break;
                case JsonValueKind.True:
                case JsonValueKind.False:
                    Assert.Equal(property.Value.GetBoolean(), Assert.IsType<bool>(actual));
                    break;
                default:
                    Assert.Fail($"{context}.{property.Name} was {actual?.GetType().Name ?? "null"}");
                    break;
            }
        }
    }
}
