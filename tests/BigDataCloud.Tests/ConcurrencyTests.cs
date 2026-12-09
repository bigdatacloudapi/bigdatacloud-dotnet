namespace BigDataCloud.Tests;

public class ConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRequests_AllSucceed()
    {
        var body = """{"ip":"54.91.86.70","country":{"name":"Example"}}""";
        var handler = new RecordingHandler(body);
        var inFlight = 0;
        var maxInFlight = 0;
        handler.BeforeRespond = async cancellationToken =>
        {
            var now = Interlocked.Increment(ref inFlight);
            int seen;
            do
            {
                seen = Volatile.Read(ref maxInFlight);
            }
            while (now > seen && Interlocked.CompareExchange(ref maxInFlight, now, seen) != seen);

            await Task.Delay(30, cancellationToken).ConfigureAwait(false);
            Interlocked.Decrement(ref inFlight);
        };
        using var client = ClientFactory.Create(handler);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => client.IpGeolocation.GetAsync(ExampleValues.Ip)));

        Assert.Equal(100, results.Length);
        Assert.All(results, r => Assert.Equal(ExampleValues.Ip, r.Ip));
        Assert.Equal(100, handler.Requests.Count);
        Assert.True(maxInFlight > 1);
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal("test-key", r.ApiKeyHeader);
            Assert.DoesNotContain("key=", r.Uri!.Query);
        });
    }
}
