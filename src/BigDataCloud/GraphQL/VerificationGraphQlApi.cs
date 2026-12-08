using System.Text.Json;

namespace BigDataCloud.GraphQL;

/// <summary>Typed GraphQL queries for the phone and email schema.</summary>
public sealed class VerificationGraphQlApi
{
    private readonly GraphQlClient _client;
    internal VerificationGraphQlApi(GraphQlClient client) => _client = client;

    /// <summary>Queries <c>emailVerification</c>.</summary>
    public async Task<JsonElement> EmailVerificationAsync(
        string emailAddress,
        CancellationToken cancellationToken = default)
    {
        Args.Required(emailAddress, nameof(emailAddress));
        var variables = new Dictionary<string, object?> { ["email"] = emailAddress };
        const string query = """
            query ($email: String) {
              emailVerification(email: $email) {
                inputData isValid isSyntaxValid isMailServerDefined isKnownSpammerDomain isDisposable
              }
            }
            """;
        var data = await _client.QueryAsync("phone-email", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "emailVerification");
    }

    /// <summary>Queries <c>phoneNumber</c>. <paramref name="ip"/> and <paramref name="locale"/> are omitted unless set.</summary>
    public async Task<JsonElement> PhoneNumberAsync(
        string phoneNumber,
        string? countryCode = null,
        string? ip = null,
        string? locale = null,
        CancellationToken cancellationToken = default)
    {
        Args.Required(phoneNumber, nameof(phoneNumber));
        var variables = new Dictionary<string, object?> { ["number"] = phoneNumber };
        if (countryCode is not null)
            variables["countryCode"] = countryCode;
        if (ip is not null)
            variables["ip"] = ip;
        if (locale is not null)
            variables["locale"] = locale;

        const string query = """
            query ($number: String!, $ip: String, $countryCode: String, $locale: String) {
              phoneNumber(number: $number, ip: $ip, countryCode: $countryCode, locale: $locale) {
                isValid e164Format internationalFormat nationalFormat lineType country { isoAlpha2 name callingCode }
              }
            }
            """;
        var data = await _client.QueryAsync("phone-email", query, variables, null, cancellationToken).ConfigureAwait(false);
        return GraphQlClient.RequireRoot(data, "phoneNumber");
    }

    /// <summary>Sends a raw query to the phone and email schema.</summary>
    public Task<JsonElement> QueryRawAsync(string query, CancellationToken cancellationToken = default) =>
        _client.QueryRawAsync("phone-email", query, cancellationToken);
}
