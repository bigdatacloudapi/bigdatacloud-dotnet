using System.Numerics;

namespace BigDataCloud.Tests;

public class Ipv6CountTests
{
    private static readonly BigInteger ConfidenceTotal = BigInteger.Parse("4835703278458516698824704");
    private static readonly BigInteger CidrTotal = BigInteger.Parse("39614081257132168796771975168");

    [Fact]
    public async Task WithConfidence_KeepsIpv6TotalAddressesExactly()
    {
        var handler = new RecordingHandler(ClientFactory.Fixture("ipv6-with-confidence"));
        using var client = ClientFactory.Create(handler);

        var geo = await client.IpGeolocation.GetWithConfidenceAreaAsync("2001:db8:4860::8888");

        Assert.Equal(ConfidenceTotal, geo.Network?.TotalAddresses);
        Assert.Equal("4835703278458516698824704", geo.Network?.TotalAddresses?.ToString());
    }

    [Fact]
    public async Task NetworkByCidr_KeepsIpv6CountsExactly()
    {
        var handler = new RecordingHandler(ClientFactory.Fixture("ipv6-network-by-cidr"));
        using var client = ClientFactory.Create(handler);

        var result = await client.NetworkEngineering.GetNetworksByCidrAsync("2001:db8::/32");

        Assert.Equal(CidrTotal, result.Networks?[0].TotalAnnounced);
        Assert.Equal(CidrTotal, result.Networks?[0].Size);
        Assert.Equal(CidrTotal, result.Networks?[1].TotalAddresses);
        Assert.NotEqual(BigInteger.Zero, result.Networks?[0].TotalAnnounced);
    }
}
