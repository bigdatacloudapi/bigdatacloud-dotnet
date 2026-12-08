namespace BigDataCloud.Tests;

public class ConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRequests_AllSucceed()
    {
        var body = """{"ip":"54.91.86.70","country":{"name":"Example"}}""";
        var handler = new RecordingHandler(body);
        using var client = ClientFactory.Create(handler);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => client.IpGeolocation.GetAsync(ExampleValues.Ip)));

        Assert.Equal(100, results.Length);
        Assert.All(results, r => Assert.Equal(ExampleValues.Ip, r.Ip));
        Assert.Equal(100, handler.Requests.Count);
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal("test-key", r.ApiKeyHeader);
            Assert.DoesNotContain("key=", r.Uri!.Query);
        });
    }
}
