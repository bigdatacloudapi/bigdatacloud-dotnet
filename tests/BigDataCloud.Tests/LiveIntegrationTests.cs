using Xunit;

namespace BigDataCloud.Tests;

/// <summary>
/// Live calls. Skipped unless BIGDATACLOUD_API_KEY is set.
/// They confirm the API accepts the key in the x-bdc-key header.
/// </summary>
[Trait("Category", "Live")]
public sealed class LiveIntegrationTests
{
    private static bool HasKey =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BIGDATACLOUD_API_KEY"));

    [SkippableFact]
    public async Task Live_IpGeolocation_AndHazardReport()
    {
        Skip.IfNot(HasKey);
        using var client = BigDataCloudClient.FromEnvironment();

        var geo = await client.IpGeolocation.GetAsync(ExampleValues.Ip);
        Assert.False(string.IsNullOrWhiteSpace(geo.Country?.Name));

        var hazard = await client.IpGeolocation.GetHazardReportAsync(ExampleValues.Ip);
        Console.WriteLine($"hazardReport.isAnycast={hazard.IsAnycast}");
        Assert.NotNull(hazard);
    }

    [SkippableFact]
    public async Task Live_ReverseGeocode()
    {
        Skip.IfNot(HasKey);
        using var client = BigDataCloudClient.FromEnvironment();

        var place = await client.ReverseGeocoding.ReverseGeocodeAsync(ExampleValues.Latitude, ExampleValues.Longitude);
        Assert.False(string.IsNullOrWhiteSpace(place.CountryName));
    }

    [SkippableFact]
    public async Task Live_AsnInfo_AndCountryInfo()
    {
        Skip.IfNot(HasKey);
        using var client = BigDataCloudClient.FromEnvironment();

        var asn = await client.IpGeolocation.GetAsnInfoAsync(ExampleValues.Asn);
        Assert.False(string.IsNullOrWhiteSpace(asn.Asn));

        var country = await client.IpGeolocation.GetCountryInfoAsync(ExampleValues.CountryCode);
        Assert.False(string.IsNullOrWhiteSpace(country.Name));
    }
}
