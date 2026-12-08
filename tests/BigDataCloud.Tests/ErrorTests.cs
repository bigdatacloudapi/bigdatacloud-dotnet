using System.Net;
using System.Text.Json;
using BigDataCloud.Exceptions;
using BigDataCloud.GraphQL;

namespace BigDataCloud.Tests;

public class ErrorTests
{
    [Fact]
    public void MissingEnvironmentKey_IsConfigurationError()
    {
        var previous = Environment.GetEnvironmentVariable("BIGDATACLOUD_API_KEY");
        Environment.SetEnvironmentVariable("BIGDATACLOUD_API_KEY", null);
        try
        {
            var ex = Assert.Throws<BigDataCloudException>(() => BigDataCloudClient.FromEnvironment());
            Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
            Assert.Null(ex.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("BIGDATACLOUD_API_KEY", previous);
        }
    }

    [Fact]
    public void EmptyKey_IsConfigurationError()
    {
        var ex = Assert.Throws<BigDataCloudException>(() => new BigDataCloudClient("  "));
        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, 181)]
    [InlineData(-91, 0)]
    public async Task Coordinates_OutOfRange_AreRejectedBeforeTheRequest(double latitude, double longitude)
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.ReverseGeocoding.ReverseGeocodeAsync(latitude, longitude));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task BatchSize_AboveTheLimit_IsRejectedBeforeTheRequest()
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.NetworkEngineering.GetReceivingFromAsync(ExampleValues.Asn, batchSize: 51));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task EmptyRequiredString_IsRejectedBeforeTheRequest()
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.IpGeolocation.GetAsnInfoAsync(" "));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(403, """{"description":"access denied or your quota limit has been exceeded"}""", BigDataCloudErrorKind.InvalidKey)]
    [InlineData(403, """{"description":"the maximum allowed amount of monthly api requests has been reached"}""", BigDataCloudErrorKind.QuotaExceeded)]
    [InlineData(403, """{"description":"The API key is invalid"}""", BigDataCloudErrorKind.AccessDenied)]
    [InlineData(403, """{"description":"monthly quota exceeded"}""", BigDataCloudErrorKind.AccessDenied)]
    [InlineData(403, """{"description":"nope"}""", BigDataCloudErrorKind.AccessDenied)]
    [InlineData(404, """{"description":"no valid entry"}""", BigDataCloudErrorKind.NotFound)]
    [InlineData(405, """{"description":"IP address is not valid"}""", BigDataCloudErrorKind.InvalidRequest)]
    [InlineData(401, """{"description":"unauthorised"}""", BigDataCloudErrorKind.InvalidRequest)]
    [InlineData(400, """{"description":"bad request"}""", BigDataCloudErrorKind.InvalidRequest)]
    public async Task HttpStatus_MapsToKind(int status, string body, BigDataCloudErrorKind kind)
    {
        var handler = new RecordingHandler(body, (HttpStatusCode)status);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync(ExampleValues.Ip));

        Assert.Equal(kind, ex.Kind);
        Assert.Equal(status, ex.StatusCode);
        Assert.Equal("/data/ip-geolocation", ex.Endpoint);
        Assert.DoesNotContain("test-key", ex.Message);
    }

    [Fact]
    public async Task ServerError_IsRetriedThenReported()
    {
        var calls = 0;
        var handler = new RecordingHandler(
            _ =>
            {
                calls++;
                return calls < 3 ? HttpStatusCode.InternalServerError : HttpStatusCode.OK;
            },
            _ => calls < 3 ? """{"description":"server error, retry"}""" : """{"ip":"ok"}""");
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var geo = await client.IpGeolocation.GetAsync();

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal("ok", geo.Ip);
    }

    [Fact]
    public async Task ClientError_IsNotRetried()
    {
        var handler = new RecordingHandler("""{"description":"bad"}""", HttpStatusCode.BadRequest);
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task NetworkFailure_IsRetriedThenReported()
    {
        var handler = new RecordingHandler(
            _ => HttpStatusCode.OK,
            _ => "{}",
            _ => new HttpRequestException("boom"));
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.Verification.VerifyEmailAsync(ExampleValues.Email));

        Assert.Equal(BigDataCloudErrorKind.Network, ex.Kind);
        Assert.Equal(3, handler.Requests.Count);
        Assert.DoesNotContain("test-key", ex.Message);
    }

    [Fact]
    public async Task ApiKeyInTheErrorBody_IsRedacted()
    {
        const string secret = "super-secret-key-value";
        var handler = new RecordingHandler($$"""{"description":"rejected {{secret}}"}""", HttpStatusCode.Forbidden);
        using var client = ClientFactory.Create(handler, apiKey: secret);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.DoesNotContain(secret, ex.Message);
        Assert.DoesNotContain(secret, ex.ResponseBody);
        Assert.DoesNotContain(secret, ex.Description);
        Assert.Contains("supe…", ex.Message);
    }

    [Fact]
    public async Task RequestEscapeHatch_StaysUnderDataAndKeepsUnknownFields()
    {
        var handler = new RecordingHandler("""{"zzUnknownFutureField":"kept-by-passthrough","ip":"ok"}""");
        using var client = ClientFactory.Create(handler);

        var json = await client.RequestAsync("/data/ip-geolocation", new Dictionary<string, string?>
        {
            ["ip"] = ExampleValues.Ip,
            ["localityLanguage"] = null,
        });

        Assert.Equal("kept-by-passthrough", json.GetProperty("zzUnknownFutureField").GetString());
        var uri = handler.Requests[0].Uri;
        Assert.NotNull(uri);
        Assert.Equal("/data/ip-geolocation", uri.AbsolutePath);
        Assert.Contains("ip=" + ExampleValues.Ip, uri.Query);
        Assert.DoesNotContain("localityLanguage=", uri.Query);
        Assert.DoesNotContain("key=", uri.Query);
        Assert.Equal("test-key", handler.Requests[0].ApiKeyHeader);

        var rejected = await Assert.ThrowsAsync<BigDataCloudException>(() => client.RequestAsync("/elsewhere"));
        Assert.Equal(BigDataCloudErrorKind.Configuration, rejected.Kind);
    }

    [Fact]
    public async Task GraphQl_UsesHeaderAndVariables()
    {
        var handler = new RecordingHandler("""{"data":{"ipData":{"ip":"ok"}}}""");
        using var client = ClientFactory.Create(handler);

        var data = await client.GraphQlAsync(
            "ip-geolocation",
            "query ($ip: String) { ipData(ip: $ip) { ip } }",
            new Dictionary<string, object?> { ["ip"] = ExampleValues.Ip },
            operationName: "Ip");

        var request = Assert.Single(handler.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("/graphql/ip-geolocation", request.Uri!.AbsolutePath);
        Assert.Equal(string.Empty, request.Uri.Query);
        Assert.Equal("test-key", request.ApiKeyHeader);
        Assert.DoesNotContain("key=", request.Body);
        Assert.Contains(ExampleValues.Ip, request.Body);
        Assert.Contains("\"operationName\":\"Ip\"", request.Body);
        Assert.Equal("ok", data.GetProperty("ipData").GetProperty("ip").GetString());
    }

    [Fact]
    public async Task GraphQl_DoesNotRequestIsAnycast()
    {
        var handler = new RecordingHandler("""{"data":{"ipData":{}}}""");
        using var client = ClientFactory.Create(handler);

        await client.GraphQL.IpGeolocation.IpDataAsync(ExampleValues.Ip, q => q.HazardReport());

        var body = handler.Requests[0].Body;
        Assert.DoesNotContain("isAnycast", body);
        Assert.Contains("isKnownAsMailServer", body);
        Assert.Contains("mailServerDomain", body);
        Assert.Contains("isKnownAsPublicRouter", body);
        Assert.Contains("isUnreachable", body);
        Assert.Contains("isSpamhausEdrop", body);
        Assert.Contains("isSpamhausAsnDrop", body);
        Assert.Contains("isBlacklistedUceprotect", body);
        Assert.Contains("isBlacklistedBlocklistDe", body);
        Assert.Contains("isHostingAsn", body);
        Assert.Contains("iCloudPrivateRelay", body);
    }

    [Fact]
    public async Task GraphQl_GenericDenialOnHttp500_IsInvalidKey()
    {
        var handler = new RecordingHandler(
            """{"errors":[{"message":"access denied or your quota limit has been exceeded"}]}""",
            HttpStatusCode.InternalServerError);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.InvalidKey, ex.Kind);
        Assert.Equal(500, ex.StatusCode);
    }

    [Fact]
    public async Task GraphQl_MonthlyQuotaMessage_IsQuotaExceeded()
    {
        var handler = new RecordingHandler(
            """{"errors":[{"message":"the maximum allowed amount of monthly api requests has been reached"}]}""",
            HttpStatusCode.InternalServerError);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.QuotaExceeded, ex.Kind);
    }

    [Fact]
    public async Task GraphQl_TypedRoots_HitTheRightSchemas()
    {
        var handler = new RecordingHandler("""{"data":{"asnInfo":{},"locationData":{},"emailVerification":{},"ipV4":{}}}""");
        using var client = ClientFactory.Create(handler);

        await client.GraphQL.IpGeolocation.AsnInfoAsync(ExampleValues.Asn);
        await client.GraphQL.ReverseGeocoding.LocationDataAsync(ExampleValues.Latitude, ExampleValues.Longitude);
        await client.GraphQL.Verification.EmailVerificationAsync(ExampleValues.Email);
        await client.GraphQL.NetworkEngineering.IPv4AddressSpaceAsync();

        Assert.Equal("/graphql/ip-geolocation", handler.Requests[0].Uri!.AbsolutePath);
        Assert.Contains("asnInfo", handler.Requests[0].Body);
        Assert.Equal("/graphql/reverse-geocoding", handler.Requests[1].Uri!.AbsolutePath);
        Assert.Equal("/graphql/phone-email", handler.Requests[2].Uri!.AbsolutePath);
        Assert.Equal("/graphql/network-engineering", handler.Requests[3].Uri!.AbsolutePath);
        Assert.Contains("ipV4", handler.Requests[3].Body);
        Assert.DoesNotContain("ipV6", string.Join('\n', handler.Requests.Select(r => r.Body)));
        Assert.All(handler.Requests, r => Assert.Equal("test-key", r.ApiKeyHeader));
        Assert.All(handler.Requests, r => Assert.DoesNotContain("key=", r.Uri!.Query));
    }
}
