using System.Net;
using System.Text;

namespace BigDataCloud.Tests;

internal sealed class RecordingHandler : HttpMessageHandler
{
    private readonly object _gate = new();
    private readonly Func<int, HttpStatusCode> _status;
    private readonly Func<int, string> _body;
    private readonly Func<int, Exception?>? _error;

    public List<CapturedRequest> Requests { get; } = new();

    public Func<CancellationToken, Task>? BeforeRespond { get; set; }

    public RecordingHandler(string body, HttpStatusCode status = HttpStatusCode.OK)
        : this(_ => status, _ => body)
    {
    }

    public RecordingHandler(Func<int, HttpStatusCode> status, Func<int, string> body, Func<int, Exception?>? error = null)
    {
        _status = status;
        _body = body;
        _error = error;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (BeforeRespond is not null)
            await BeforeRespond(cancellationToken).ConfigureAwait(false);

        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        request.Headers.TryGetValues("x-bdc-key", out var keyValues);
        int call;
        lock (_gate)
        {
            call = Requests.Count + 1;
            Requests.Add(new CapturedRequest(
                request.Method.Method,
                request.RequestUri,
                keyValues?.SingleOrDefault(),
                request.Headers.UserAgent.ToString(),
                body));
        }

        var error = _error?.Invoke(call);
        if (error is not null)
            throw error;

        return new HttpResponseMessage(_status(call))
        {
            Content = new StringContent(_body(call), Encoding.UTF8, "application/json"),
        };
    }
}

internal sealed record CapturedRequest(string Method, Uri? Uri, string? ApiKeyHeader, string UserAgent, string? Body);

internal static class ClientFactory
{
    public static BigDataCloudClient Create(RecordingHandler handler, int maxRetries = 0, string apiKey = "test-key")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api-bdc.net/") };
        var client = new BigDataCloudClient(apiKey, new BigDataCloudClientOptions
        {
            HttpClient = http,
            MaxRetries = maxRetries,
        });
        client.RetryBaseDelay = TimeSpan.Zero;
        return client;
    }

    public static string Fixture(string id)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "fixtures", id + ".json");
        return File.ReadAllText(path);
    }
}
