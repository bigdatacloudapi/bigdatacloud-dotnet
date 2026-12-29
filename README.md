# BigDataCloud .NET SDK

Official .NET client for the [BigDataCloud API](https://www.bigdatacloud.com/): IP geolocation, network engineering, phone and email verification, and reverse geocoding. There is also a typed GraphQL client for the four public schemas.

[![NuGet](https://img.shields.io/nuget/v/BigDataCloud)](https://www.nuget.org/packages/BigDataCloud/)
[![CI](https://github.com/bigdatacloudapi/bigdatacloud-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/bigdatacloudapi/bigdatacloud-dotnet/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/bigdatacloudapi/bigdatacloud-dotnet/blob/main/LICENSE)

## Get an API key

Create a key in the [BigDataCloud dashboard](https://www.bigdatacloud.com/login). Set it in the environment. Do not put it in source code.

```bash
export BIGDATACLOUD_API_KEY=your-api-key
```

## Install

```bash
dotnet add package BigDataCloud
```

The package targets .NET 10 and runs on .NET 11. Version 1.x targeted `netstandard2.0`, so 2.0 also drops .NET Framework 4.6.2 through 4.8, which Microsoft still supports, as well as .NET 8 and .NET 9. Applications that must stay on those runtimes can keep using 1.0.2.

## Quick start

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var geo = await client.IpGeolocation.GetAsync("54.91.86.70");
Console.WriteLine($"{geo.Country?.Name} — {geo.Location?.City}");
```

`FromEnvironment()` reads `BIGDATACLOUD_API_KEY`. Omit `ip` and the API uses the caller's address. That is the right call from a server. It is not the visitor's address when your server calls the API on their behalf.

## Authentication

The client sends the key in the `x-bdc-key` header on every request. It is never added to the URL. The keyed API is for servers. Do not put the key in a browser or a mobile app. Those apps should use a keyless client-side library. See [Client-side libraries](https://www.bigdatacloud.com/docs/sdks) (JavaScript, React, Vue, React Native, Flutter, Swift, and Kotlin).

```csharp
using BigDataCloud;

var client = new BigDataCloudClient(Environment.GetEnvironmentVariable("BIGDATACLOUD_API_KEY")!);
```

In ASP.NET Core, pass an `HttpClient` from `IHttpClientFactory` through `BigDataCloudClientOptions`. `BaseUrl` is not applied to a client you supply: set `BaseAddress` on that client. That address is required. It must be `https`, or `http` only for `localhost`, `127.0.0.1`, or `::1`, and it must not include a path. The supplied client's primary handler must set `AllowAutoRedirect` to `false`. The SDK cannot read that setting. `Timeout` covers each attempt, including reading the body. `MaxRetries` still comes from the options. The default base URL is `https://api-bdc.net`. Requests use absolute paths such as `/data/ip-geolocation`. A client this SDK creates turns off automatic redirects and recycles connections after five minutes so a long-lived instance picks up DNS changes.

## Endpoints

Optional parameters are left off the request unless you set them. The server then applies its own defaults. Two paging calls always send `batchSize` (default 10, maximum 50) and `offset` (default 0): `GetReceivingFromAsync` and `GetTransitToAsync`.

`GetAsnInfoExtendedAsync` still works and calls the same endpoint as `GetAsnInfoFullAsync`. It is obsolete.

| Group | Method | Endpoint | Docs |
|---|---|---|---|
| ipGeolocation | `GetAsnInfoAsync` | `/data/asn-info` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/asn-short-info-api) |
| ipGeolocation | `GetCountryByIpAsync` | `/data/country-by-ip` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/country-by-ip-address-api) |
| ipGeolocation | `GetCountryInfoAsync` | `/data/country-info` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/country-info-api) |
| ipGeolocation | `GetHazardReportAsync` | `/data/hazard-report` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/hazard-report-api) |
| ipGeolocation | `GetAsync` | `/data/ip-geolocation` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/ip-address-geolocation-api) |
| ipGeolocation | `GetFullAsync` | `/data/ip-geolocation-full` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/ip-address-geolocation-with-confidence-area-and-hazard-report-api) |
| ipGeolocation | `GetWithConfidenceAreaAsync` | `/data/ip-geolocation-with-confidence` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/ip-address-geolocation-with-confidence-area-api) |
| ipGeolocation | `GetNetworkByIpAsync` | `/data/network-by-ip` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/network-by-ip-address-api) |
| ipGeolocation | `GetTimezoneByIpAsync` | `/data/timezone-by-ip` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/timezone-by-ip-address-api) |
| ipGeolocation | `GetTimezoneByIanaIdAsync` | `/data/timezone-info` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/timezone-info-api) |
| ipGeolocation | `ParseUserAgentAsync` | `/data/user-agent-info` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/user-agent-parser-api) |
| ipGeolocation | `GetUserRiskAsync` | `/data/user-risk` | [docs](https://www.bigdatacloud.com/docs/ip-geolocation/user-risk-api) |
| networkEngineering | `GetAsnInfoFullAsync` | `/data/asn-info-full` | [docs](https://www.bigdatacloud.com/docs/network-engineering/asn-info-extended-api) |
| networkEngineering | `GetReceivingFromAsync` | `/data/asn-info-receiving-from` | [docs](https://www.bigdatacloud.com/docs/network-engineering/asn-info-receiving-from) |
| networkEngineering | `GetTransitToAsync` | `/data/asn-info-transit-to` | [docs](https://www.bigdatacloud.com/docs/network-engineering/asn-info-transit-to) |
| networkEngineering | `GetAsnRankListAsync` | `/data/asn-rank-list` | [docs](https://www.bigdatacloud.com/docs/network-engineering/asn-rank-list) |
| networkEngineering | `GetBgpPrefixesAsync` | `/data/prefixes-list` | [docs](https://www.bigdatacloud.com/docs/network-engineering/bgp-active-prefixes-api) |
| networkEngineering | `GetAddressSpaceStatsIpv4Async` | `/data/address-space-stats-ipv4` | [docs](https://www.bigdatacloud.com/docs/network-engineering/ipv4-address-space-monitoring-api) |
| networkEngineering | `GetNetworksByCidrAsync` | `/data/network-by-cidr` | [docs](https://www.bigdatacloud.com/docs/network-engineering/networks-by-cidr-api) |
| networkEngineering | `GetTorExitNodesAsync` | `/data/tor-exit-nodes-list` | [docs](https://www.bigdatacloud.com/docs/network-engineering/tor-exit-nodes-geolocated-api) |
| verification | `VerifyEmailAsync` | `/data/email-verify` | [docs](https://www.bigdatacloud.com/docs/phone-email-verification/email-verify-api) |
| verification | `ValidatePhoneAsync` | `/data/phone-number-validate` | [docs](https://www.bigdatacloud.com/docs/phone-email-verification/phone-number-validation-api) |
| verification | `ValidatePhoneByIpAsync` | `/data/phone-number-validate-by-ip` | [docs](https://www.bigdatacloud.com/docs/phone-email-verification/phone-number-validation-by-ip-address-api) |
| reverseGeocoding | `ReverseGeocodeAsync` | `/data/reverse-geocode` | [docs](https://www.bigdatacloud.com/docs/reverse-geocoding/reverse-geocode-to-city-api) |
| reverseGeocoding | `ReverseGeocodeWithTimezoneAsync` | `/data/reverse-geocode-with-timezone` | [docs](https://www.bigdatacloud.com/docs/reverse-geocoding/reverse-geocode-with-timezone) |
| reverseGeocoding | `GetTimezoneByLocationAsync` | `/data/timezone-by-location` | [docs](https://www.bigdatacloud.com/docs/reverse-geocoding/timezone-by-location-api) |

Call them on the matching group, for example `client.NetworkEngineering.GetAddressSpaceStatsIpv4Async()`.

## Common recipes

### Confidence area

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var geo = await client.IpGeolocation.GetWithConfidenceAreaAsync("54.91.86.70");
foreach (var polygon in ConfidenceAreaHelper.SplitIntoPolygons(geo.ConfidenceArea))
{
    var ring = polygon.Select(p => $"{p.Latitude},{p.Longitude}");
    Console.WriteLine(string.Join(" ", ring));
}
```

### Paging through upstream networks

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var page = await client.NetworkEngineering.GetReceivingFromAsync("AS14618", batchSize: 10, offset: 0);
Console.WriteLine($"{page.ReceivingFrom?.Count} of {page.TotalReceivingFrom}");
```

### Hazard report

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var report = await client.IpGeolocation.GetHazardReportAsync("54.91.86.70");
Console.WriteLine($"Tor: {report.IsKnownAsTorServer}; anycast: {report.IsAnycast}");
```

`isAnycast` is part of the REST hazard report. A null value means the API did not send the field.

### Reverse geocode

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var place = await client.ReverseGeocoding.ReverseGeocodeAsync(-34.93129, 138.59669);
Console.WriteLine($"{place.City}, {place.CountryName}");
```

## Errors

Failures throw `BigDataCloudException`. It carries `Kind`, `StatusCode`, `Description`, `Endpoint`, and `ResponseBody`. The API key is redacted in the message and in the stored body.

| Kind | When |
|---|---|
| `Configuration` | Missing key, a key that cannot go in a header, a base URL that is not allowed, or a parameter rejected before the request |
| `InvalidKey` | HTTP 403 with the sentence "access denied or your quota limit has been exceeded" (a missing, invalid, blacklisted, or not-entitled key). The same sentence in a GraphQL error is this kind even when the HTTP status is 500. |
| `QuotaExceeded` | The description contains both "monthly" and "reached" |
| `AccessDenied` | Any other HTTP 403 |
| `NotFound` | HTTP 404 |
| `InvalidRequest` | Any other 4xx, including 400, 401, 405, and 429 |
| `Server` | Any HTTP 5xx after retries, an unexpected redirect, or a response that could not be decoded |
| `Network` | The connection failed or the attempt timed out, after retries |

```csharp
using BigDataCloud;
using BigDataCloud.Exceptions;

var client = BigDataCloudClient.FromEnvironment();
try { await client.IpGeolocation.GetAsync("54.91.86.70"); }
catch (BigDataCloudException ex)
{
    Console.WriteLine($"{ex.Kind} {ex.StatusCode}: {ex.Description}");
}
```

GET requests are retried on network errors, timeouts, and any HTTP 5xx. The default is 3 attempts in total. POST requests, including GraphQL, are not retried. 400, 401, 403, 404, and 429 are not retried. A redirect is not followed and is not retried.

Each of those attempts is one call through `HttpClient`. The `SocketsHttpHandler` this SDK creates can open more connections inside that call. When the server closes the connection before sending a response, the handler retries the same request up to 3 further times. That limit is the private `MaxConnectionFailureRetries` constant in `HttpConnectionPool`; `SocketsHttpHandler` has no public property that changes it. A default call that keeps hitting a closed connection therefore opens 12 connections: 3 SDK attempts, and 4 connections on each (the first try plus 3 handler retries). A caller-supplied `HttpClient` uses the caller's handler, so this extra count applies only to the client this SDK creates.

## Fields the SDK does not model yet

Each root response has `Raw`, the full JSON payload. Every object also has `Extra`, which holds properties this version does not declare. A new field from the API is kept. It is not discarded.

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var geo = await client.IpGeolocation.GetAsync("54.91.86.70");
if (geo.Extra?.TryGetValue("zzUnknownFutureField", out var extra) == true)
    Console.WriteLine(extra);
```

## GraphQL

The same client exposes the four public schemas. Variables go in the JSON body. The key still goes in `x-bdc-key`.

```csharp
using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var data = await client.GraphQL.IpGeolocation.IpDataAsync("54.91.86.70", q => q
    .Locality()
    .Country(c => c.FlagEmoji()));
Console.WriteLine(data.GetProperty("locality").GetProperty("city").GetString());

var raw = await client.GraphQlAsync(
    "ip-geolocation",
    "query ($ip: String) { ipData(ip: $ip) { ipAddress { ipString } } }",
    new Dictionary<string, object?> { ["ip"] = "54.91.86.70" });
```

`isAnycast` is modelled on the REST hazard report. The GraphQL selections do not request it until the published GraphQL schema is confirmed to expose it.

## Versioning and changelog

This package follows semantic versioning. See the [changelog](https://github.com/bigdatacloudapi/bigdatacloud-dotnet/blob/main/CHANGELOG.md).

## Support and licence

Questions: [support@bigdatacloud.com](mailto:support@bigdatacloud.com).

Documentation: <https://www.bigdatacloud.com/docs>.

Released under the [MIT licence](https://github.com/bigdatacloudapi/bigdatacloud-dotnet/blob/main/LICENSE).

## Contributing

`dotnet` must be on `PATH`.

```bash
dotnet test tests/BigDataCloud.Tests/BigDataCloud.Tests.csproj -c Release --filter "Category!=Live"
python3 scripts/sdk_coverage_check.py --manifest endpoints.json --src src --src samples --src tests --docs README.md --docs CHANGELOG.md
dotnet pack src/BigDataCloud/BigDataCloud.csproj -c Release
```

Live tests call the real API and are skipped unless `BIGDATACLOUD_API_KEY` is set. CI runs them only on a schedule, a manual dispatch, or a push to `main`, and those runs fail if `BIGDATACLOUD_API_KEY` is not configured. It never runs them on a pull request.

Publishing is a separate workflow. It runs when a `v*` tag is pushed, and the publish job is gated on the GitHub `release` environment and the `NUGET_API_KEY` secret. Do not run that publish from a pull request.
