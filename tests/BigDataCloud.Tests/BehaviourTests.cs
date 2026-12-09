using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BigDataCloud.Exceptions;

namespace BigDataCloud.Tests;

public class BehaviourTests
{
    [Theory]
    [InlineData(HttpStatusCode.NotImplemented)]
    [InlineData((HttpStatusCode)520)]
    public async Task Any5xx_IsRetriedThreeTimes(HttpStatusCode status)
    {
        var handler = new RecordingHandler("{}", status);
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task DefaultRetryCount_IsThreeAttempts()
    {
        var handler = new RecordingHandler("{}", HttpStatusCode.InternalServerError);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api-bdc.net/") };
        using var client = new BigDataCloudClient("test-key", new BigDataCloudClientOptions { HttpClient = http });
        client.RetryBaseDelay = TimeSpan.Zero;

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task TooManyRequests_IsSentOnce()
    {
        var handler = new RecordingHandler("{}", HttpStatusCode.TooManyRequests);
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.InvalidRequest, ex.Kind);
        Assert.Equal(429, ex.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GraphQlPost_IsNotRetriedOn5xx()
    {
        var handler = new RecordingHandler(
            """{"errors":[{"message":"temporary"}]}""",
            HttpStatusCode.InternalServerError);
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("POST", request.Method);
    }

    [Fact]
    public async Task Redirect_IsServerAndNotRetried()
    {
        var handler = new RecordingHandler("{}", HttpStatusCode.Redirect);
        using var client = ClientFactory.Create(handler, maxRetries: 2);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Equal("unexpected redirect", ex.Message);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task OwnedClient_DoesNotForwardTheApiKeyOnRedirect()
    {
        using var serverA = new TcpListener(IPAddress.Loopback, 0);
        serverA.Start();
        var portA = ((IPEndPoint)serverA.LocalEndpoint).Port;
        using var serverB4 = new TcpListener(IPAddress.Loopback, 0);
        serverB4.Start();
        var portB = ((IPEndPoint)serverB4.LocalEndpoint).Port;
        using var serverB6 = TryListen(IPAddress.IPv6Loopback, portB);

        using var client = new BigDataCloudClient("SECRET-KEY-123", new BigDataCloudClientOptions
        {
            BaseUrl = $"http://127.0.0.1:{portA}",
            Timeout = TimeSpan.FromSeconds(5),
            MaxRetries = 2,
        });

        var pending = client.IpGeolocation.GetAsync();
        using var tcp = await serverA.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await using var stream = tcp.GetStream();
        var headers = await ReadHeaders(stream, CancellationToken.None);
        var location = $"http://localhost:{portB}/data/ip-geolocation";
        var response = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 302 Found\r\nLocation: {location}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(response);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => pending);
        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Equal("unexpected redirect", ex.Message);
        Assert.Contains("x-bdc-key: SECRET-KEY-123", headers, StringComparison.OrdinalIgnoreCase);

        var leaked = await TryReadOne(serverB4);
        if (serverB6 is not null)
            leaked ??= await TryReadOne(serverB6);
        Assert.True(leaked is null || !leaked.Contains("x-bdc-key", StringComparison.OrdinalIgnoreCase));
        Assert.Null(leaked);

        var acceptedLate = false;
        try
        {
            using var late = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            using var extra = await serverA.AcceptTcpClientAsync(late.Token);
            acceptedLate = true;
        }
        catch (OperationCanceledException)
        {
        }

        Assert.False(acceptedLate);
    }

    [Fact]
    public async Task OwnedClient_ClosedConnection_OpensFourSocketsPerAttempt()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource();
        var connections = 0;
        var serve = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                using var tcp = await listener.AcceptTcpClientAsync(stop.Token);
                Interlocked.Increment(ref connections);
                tcp.Close();
            }
        });

        using var client = new BigDataCloudClient("test-key", new BigDataCloudClientOptions
        {
            BaseUrl = $"http://127.0.0.1:{port}",
            Timeout = TimeSpan.FromSeconds(5),
        });
        client.RetryBaseDelay = TimeSpan.Zero;

        try
        {
            var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

            Assert.Equal(BigDataCloudErrorKind.Network, ex.Kind);
            Assert.Equal(12, connections);
        }
        finally
        {
            stop.Cancel();
            try
            {
                await serve.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch (Exception)
            {
            }
        }
    }

    [Fact]
    public async Task OwnedClient_StalledBody_TimesOutAsNetwork()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource();
        var attempts = 0;
        var serve = Task.Run(async () =>
        {
            using var tcp = await listener.AcceptTcpClientAsync(stop.Token);
            Interlocked.Increment(ref attempts);
            await using var stream = tcp.GetStream();
            await ReadHeaders(stream, stop.Token);
            var head = "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 64\r\n\r\n"u8.ToArray();
            await stream.WriteAsync(head, stop.Token);
            await stream.FlushAsync(stop.Token);
            await Task.Delay(Timeout.Infinite, stop.Token);
        });

        using var client = new BigDataCloudClient("test-key", new BigDataCloudClientOptions
        {
            BaseUrl = $"http://127.0.0.1:{port}",
            Timeout = TimeSpan.FromMilliseconds(400),
            MaxRetries = 0,
        });

        var started = Stopwatch.StartNew();
        var pending = client.IpGeolocation.GetAsync();
        var finished = await Task.WhenAny(pending, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(pending, finished);
        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => pending);
        Assert.Equal(BigDataCloudErrorKind.Network, ex.Kind);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(3));
        Assert.Equal(1, attempts);

        stop.Cancel();
        try
        {
            await serve.WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch (OperationCanceledException)
        {
        }
    }

    [Fact]
    public async Task OwnedClient_ReadsALocalSuccessResponse()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var body = """{"ip":"54.91.86.70"}""";
        var payload = Encoding.UTF8.GetBytes(body);
        var serve = Task.Run(async () =>
        {
            using var tcp = await listener.AcceptTcpClientAsync();
            await using var stream = tcp.GetStream();
            var headers = await ReadHeaders(stream, CancellationToken.None);
            var head = Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(head);
            await stream.WriteAsync(payload);
            return headers;
        });

        using var client = new BigDataCloudClient("test-key", new BigDataCloudClientOptions
        {
            BaseUrl = $"http://127.0.0.1:{port}",
            Timeout = TimeSpan.FromSeconds(5),
            MaxRetries = 0,
        });

        var geo = await client.IpGeolocation.GetAsync();
        var headers = await serve.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(ExampleValues.Ip, geo.Ip);
        Assert.Contains("x-bdc-key: test-key", headers, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CallerCancellation_IsNotRetried()
    {
        var handler = new RecordingHandler("""{"ip":"ok"}""");
        handler.BeforeRespond = cancellationToken => Task.Delay(Timeout.Infinite, cancellationToken);
        using var client = ClientFactory.Create(handler, maxRetries: 2);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        var started = Stopwatch.StartNew();
        var ex = await Record.ExceptionAsync(() => client.IpGeolocation.GetAsync(cancellationToken: cts.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(ex);
        Assert.IsNotType<BigDataCloudException>(ex);
        Assert.True(handler.Requests.Count <= 1);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task EmptyOrNullSuccessBody_IsServer(string body)
    {
        var handler = new RecordingHandler(body);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Contains("deserialise", ex.Message);
    }

    [Fact]
    public async Task KeyInAnUndecodableBody_IsRedactedInTheInnerException()
    {
        const string secret = "super-secret-key-value";
        var handler = new RecordingHandler("{" + secret);
        using var client = ClientFactory.Create(handler, apiKey: secret);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Contains("[redacted]", ex.Message);
        Assert.Contains("[redacted]", ex.InnerException!.Message);
        Assert.DoesNotContain(secret, ex.ToString());
        Assert.DoesNotContain(secret[..4], ex.ToString());
        Assert.DoesNotContain(secret, ex.InnerException.ToString());
    }

    [Fact]
    public async Task KeyInATransportException_IsRedacted()
    {
        const string secret = "super-secret-key-value";
        var handler = new RecordingHandler(
            _ => HttpStatusCode.OK,
            _ => "{}",
            _ => new HttpRequestException("connect " + secret));
        using var client = ClientFactory.Create(handler, apiKey: secret);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() => client.IpGeolocation.GetAsync());

        Assert.Equal(BigDataCloudErrorKind.Network, ex.Kind);
        Assert.Contains("[redacted]", ex.InnerException!.Message);
        Assert.DoesNotContain(secret, ex.ToString());
        Assert.DoesNotContain(secret[..4], ex.ToString());
    }

    [Fact]
    public void KeyWithCarriageReturn_IsConfigurationAndDoesNotRepeatTheKey()
    {
        const string secret = "abcd\r\nX-Injected: 1";

        var ex = Assert.Throws<BigDataCloudException>(() => new BigDataCloudClient(secret));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.DoesNotContain("abcd", ex.ToString());
        Assert.DoesNotContain("X-Injected", ex.ToString());
        Assert.DoesNotContain("\r", ex.Message);
        Assert.DoesNotContain("\n", ex.Message);
    }

    [Fact]
    public async Task KeyIsTrimmedBeforeItIsSent()
    {
        var handler = new RecordingHandler("""{"ip":"ok"}""");
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://api-bdc.net/") };
        using var client = new BigDataCloudClient("  test-key  ", new BigDataCloudClientOptions
        {
            HttpClient = http,
            MaxRetries = 0,
        });

        await client.IpGeolocation.GetAsync();

        Assert.Equal("test-key", handler.Requests[0].ApiKeyHeader);
        Assert.DoesNotContain("test-key", client.ToString());
    }

    [Theory]
    [InlineData("ftp://api-bdc.net")]
    [InlineData("http://api-bdc.net")]
    [InlineData("api-bdc.net")]
    [InlineData("https://api-bdc.net/data")]
    public void BaseUrl_MustBeHttpsWithoutAPath(string baseUrl)
    {
        var ex = Assert.Throws<BigDataCloudException>(() =>
            new BigDataCloudClient("test-key", new BigDataCloudClientOptions { BaseUrl = baseUrl }));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
    }

    [Theory]
    [InlineData("http://127.0.0.1:9")]
    [InlineData("http://localhost:9")]
    [InlineData("http://[::1]:9")]
    public void LoopbackHttp_IsAccepted(string baseUrl)
    {
        using var client = new BigDataCloudClient("test-key", new BigDataCloudClientOptions { BaseUrl = baseUrl });
        Assert.DoesNotContain("test-key", client.ToString());
    }

    [Fact]
    public void SuppliedClient_WithoutBaseAddress_IsConfiguration()
    {
        using var http = new HttpClient();

        var ex = Assert.Throws<BigDataCloudException>(() => new BigDataCloudClient("test-key", http));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
    }

    [Fact]
    public void SuppliedClient_CleartextBaseAddress_IsConfiguration()
    {
        using var http = new HttpClient { BaseAddress = new Uri("http://api-bdc.net/") };

        var ex = Assert.Throws<BigDataCloudException>(() => new BigDataCloudClient("test-key", http));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
    }

    [Fact]
    public void TimeoutLongerThanCancelAfterAllows_IsConfiguration()
    {
        var ex = Assert.Throws<BigDataCloudException>(() =>
            new BigDataCloudClient("test-key", new BigDataCloudClientOptions
            {
                Timeout = TimeSpan.FromMilliseconds((double)int.MaxValue + 1),
            }));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
    }

    [Fact]
    public async Task DepthLimitZero_IsConfiguration()
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.NetworkEngineering.GetNetworksByCidrAsync(ExampleValues.Cidr, depthLimit: 0));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.Contains("depthLimit", ex.Message);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task NonFiniteCoordinates_AreConfiguration()
    {
        var handler = new RecordingHandler("{}");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.ReverseGeocoding.ReverseGeocodeAsync(double.NaN, 0));

        Assert.Equal(BigDataCloudErrorKind.Configuration, ex.Kind);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Coordinates_UseTheGeneralInvariantFormat()
    {
        var handler = new RecordingHandler("""{"latitude":0.1,"longitude":1}""");
        using var client = ClientFactory.Create(handler);

        await client.ReverseGeocoding.ReverseGeocodeAsync(0.1, 1);

        var query = handler.Requests[0].Uri!.Query;
        Assert.Contains("latitude=0.1", query);
        Assert.DoesNotContain("0000000000000001", query);
    }

    [Fact]
    public async Task GraphQl_PascalCaseAccessDenied_OnHttp500_IsInvalidKey()
    {
        const string body = """{"Errors":[{"Message":"access denied or your quota limit has been exceeded"}]}""";
        var handler = new RecordingHandler(body, HttpStatusCode.InternalServerError);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.InvalidKey, ex.Kind);
        Assert.Equal(500, ex.StatusCode);
        Assert.Contains("access denied or your quota limit has been exceeded", ex.Message);
    }

    [Fact]
    public async Task GraphQl_DataNull_IsServer()
    {
        var handler = new RecordingHandler("""{"data":null}""");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQL.IpGeolocation.IpDataAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
    }

    [Fact]
    public async Task GraphQl_MissingRoot_IsServer()
    {
        var handler = new RecordingHandler("""{"data":{}}""");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQL.IpGeolocation.IpDataAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Contains("ipData", ex.Message);
    }

    [Fact]
    public async Task GraphQl_NonObjectRoot_IsServer()
    {
        var handler = new RecordingHandler("""{"data":{"ipData":null}}""");
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQL.IpGeolocation.IpDataAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
    }

    [Fact]
    public async Task GraphQl_Non2xxWithData_IsStillAnError()
    {
        var handler = new RecordingHandler(
            """{"data":{"ipData":{"ip":"should-not-return"}}}""",
            HttpStatusCode.InternalServerError);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQL.IpGeolocation.IpDataAsync());

        Assert.Equal(BigDataCloudErrorKind.Server, ex.Kind);
        Assert.Equal(500, ex.StatusCode);
    }

    [Fact]
    public async Task GraphQl_ForbiddenDescriptionWithoutErrors_UsesTheSentenceRules()
    {
        const string body = """{"description":"access denied or your quota limit has been exceeded"}""";
        var handler = new RecordingHandler(body, HttpStatusCode.Forbidden);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.InvalidKey, ex.Kind);
        Assert.Equal("access denied or your quota limit has been exceeded", ex.Description);
    }

    [Fact]
    public async Task GraphQl_NotFoundHtml_IsNotFound()
    {
        var handler = new RecordingHandler("<html>missing</html>", HttpStatusCode.NotFound);
        using var client = ClientFactory.Create(handler);

        var ex = await Assert.ThrowsAsync<BigDataCloudException>(() =>
            client.GraphQlAsync("ip-geolocation", "{ ipData { ip } }"));

        Assert.Equal(BigDataCloudErrorKind.NotFound, ex.Kind);
        Assert.Contains("non-JSON", ex.Message);
        Assert.Null(ex.Description);
    }

    [Fact]
    public void GraphQl_VariableTypes_MatchTheManifest()
    {
        var root = RepoRoot();
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "endpoints.json")));
        var source = string.Concat(Directory.GetFiles(
            Path.Combine(root, "src", "BigDataCloud", "GraphQL"),
            "*GraphQlApi.cs").Select(File.ReadAllText));
        var allowed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var schema in manifest.RootElement.GetProperty("graphql").GetProperty("schemas").EnumerateObject())
        {
            foreach (var rootField in schema.Value.GetProperty("roots").EnumerateArray())
            {
                if (!rootField.TryGetProperty("args", out var args) || args.ValueKind != JsonValueKind.Object)
                    continue;

                var field = rootField.GetProperty("field").GetString();
                foreach (var arg in args.EnumerateObject())
                {
                    var type = arg.Value.GetString()!.Split(' ', 2)[0];
                    if (!allowed.TryGetValue(arg.Name, out var types))
                        allowed[arg.Name] = types = new HashSet<string>(StringComparer.Ordinal);
                    types.Add(type);

                    var pattern = $@"\${Regex.Escape(arg.Name)}\s*:\s*{Regex.Escape(type)}(?![A-Za-z!])";
                    Assert.True(
                        Regex.IsMatch(source, pattern),
                        $"{schema.Name}.{field}.{arg.Name} should be declared as {type}.");
                }
            }
        }

        foreach (Match match in Regex.Matches(source, @"\$(\w+)\s*:\s*([A-Za-z]+!?)"))
        {
            Assert.True(
                allowed.TryGetValue(match.Groups[1].Value, out var types) && types.Contains(match.Groups[2].Value),
                $"${match.Groups[1].Value}: {match.Groups[2].Value} is not a manifest variable type.");
        }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "endpoints.json"))
                && File.Exists(Path.Combine(dir.FullName, "BigDataCloud.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not find the repository root.");
    }

    private static TcpListener? TryListen(IPAddress address, int port)
    {
        var listener = new TcpListener(address, port);
        try
        {
            listener.Start();
            return listener;
        }
        catch (SocketException)
        {
            listener.Dispose();
            return null;
        }
    }

    private static async Task<string?> TryReadOne(TcpListener listener)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        try
        {
            using var tcp = await listener.AcceptTcpClientAsync(cts.Token);
            await using var stream = tcp.GetStream();
            return await ReadHeaders(stream, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private static async Task<string> ReadHeaders(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[1024];
        while (true)
        {
            var read = await stream.ReadAsync(chunk, cancellationToken);
            if (read == 0)
                break;

            buffer.Write(chunk, 0, read);
            var data = buffer.ToArray();
            for (var i = 0; i + 3 < data.Length; i++)
            {
                if (data[i] == '\r' && data[i + 1] == '\n' && data[i + 2] == '\r' && data[i + 3] == '\n')
                    return Encoding.ASCII.GetString(data);
            }

            if (buffer.Length > 65536)
                break;
        }

        return Encoding.ASCII.GetString(buffer.ToArray());
    }
}
