# Changelog

All notable changes to this package are documented in this file.

The format is based on Keep a Changelog, and this project uses semantic versioning.

## [2.0.0] - 2026-12-08

### Breaking

- Targets `net10.0`. Version 1.x targeted `netstandard2.0`, so this release also drops .NET Framework 4.6.2 through 4.8, which Microsoft still supports, as well as .NET 8 and .NET 9.
- Removed `RequestAsync`. The SDK covers exactly the 26 public endpoints.
- Removed or renamed the public types `Network`, `BgpPrefix`, `AsnRankEntry`, and `WorldBankRegion`.
- `BigDataCloudException.StatusCode` is now `int?`.
- Argument validation throws `BigDataCloudException` with kind Configuration instead of `ArgumentException`.
- Rank, Tor, and prefix list calls no longer send the old batch defaults of 15 or 25. The server default of 10 applies when the caller omits the size.
- `BigIntegerJsonConverter` and `CidrSubnetListConverter` are now internal.

### Added

- `GetAddressSpaceStatsIpv4Async` for `/data/address-space-stats-ipv4`.
- Optional parameters that the public API already accepts, including `peersCap`, `bogonsOnly`, `depthLimit`, `subnetsBatchSize`, `subnetsOffset`, `utcReference`, `sort`, and `order`. They are sent only when the caller sets them.
- Nullable response models for every documented field, including `hazardReport.isAnycast`, `mailServerDomain`, FIPS codes, `registrationDate`, and user-agent version parts.
- `Raw` on each root response (the full JSON payload) and `Extra` on every object (unknown fields, including nested ones).
- Typed error kind: `Configuration`, `InvalidKey`, `QuotaExceeded`, `AccessDenied`, `NotFound`, `InvalidRequest`, `Server`, and `Network`.
- GraphQL roots `asnInfo` (IP Geolocation schema) and a generic `GraphQlAsync(schema, query, variables)`.
- GitHub Actions CI, Dependabot, and a release workflow that publishes only from the protected `release` environment.
- This changelog.

### Changed

- The API key is read from `BIGDATACLOUD_API_KEY` and sent in the `x-bdc-key` header. It is no longer placed in the query string.
- GET requests are retried on network errors, timeouts, and any HTTP 5xx. The default is 3 attempts in total (the first attempt plus 2 retries). POST requests, including GraphQL, are not retried. HTTP 429 and other 4xx responses are not retried. The handler this SDK creates may open up to 4 connections inside each attempt when the server closes the connection before a response, so one failed call can open 12 connections.
- `GetAsnInfoFullAsync` is the name for the full ASN call. `batchSize` and `offset` on the two required paging calls default to 10 and 0.
- `ValidatePhoneAsync` requires `countryCode`, matching the API.
- Booleans and numbers stay null when the API omits them.
- Address counts (`totalAddresses`, `totalAnnounced`, and `size`) are arbitrary-precision integers, so an IPv6 value larger than 64 bits is kept exactly.
- HTTP 403 classification follows the API text. A description that contains both "monthly" and "reached" is `QuotaExceeded`. The generic "access denied or your quota limit has been exceeded" sentence is `InvalidKey`. Any other 403 is `AccessDenied`. The same sentences apply to a GraphQL error message whatever the HTTP status is. A response that cannot be decoded is `Server`.
- Example IP addresses in the documentation and samples are `54.91.86.70`.
- The example phone number is `+61491570006` with country code `au`. The same number is used for validation by IP.
- GraphQL calls send variables in the JSON body and the same `x-bdc-key` header. `isAnycast` is not requested in GraphQL selections until the schema is confirmed to expose it.
- GraphQL `countryInfo` selects `currency { code isoName numericCode minorUnits }`. The GraphQL currency type has no `name` field. REST currency responses still use `name`, and `Currency.IsoName` reads the GraphQL field.
- The client does not follow redirects. Any HTTP 3xx is a Server error ("unexpected redirect") and is not retried. The base URL must be https, except http on localhost, 127.0.0.1, or ::1.

### Deprecated

- `GetAsnInfoExtendedAsync` remains as an alias of `GetAsnInfoFullAsync` and is marked obsolete.

### Removed

- `GetAllCountriesAsync`. That list was not part of the public API.
- Response properties that are not in the public documentation. If the API sends them later, they remain available on `Extra` and `Raw`.

### Security

- Exception messages, inner exceptions, and stored response bodies replace the API key with `[redacted]`. No prefix of the key is kept.
- The API key is trimmed and must contain only characters that are safe in an HTTP header. A key that does not is a Configuration error, and the error text does not include the key.

## [1.0.2] - 2026-03-20

The NuGet package is 1.0.2. The only git tag for that release is `v1.0.1`.

### Fixed

- GraphQL errors are surfaced as `BigDataCloudException`, including an `errors` array with no message and HTTP 400 validation errors.
- REST error bodies are read once, and the API `description` is available on the exception.

### Added

- User-Agent header identifying the SDK and runtime.
- Automatic gzip and deflate decompression.

[2.0.0]: https://github.com/bigdatacloudapi/bigdatacloud-dotnet/compare/v1.0.1...HEAD
[1.0.2]: https://github.com/bigdatacloudapi/bigdatacloud-dotnet/releases/tag/v1.0.1
