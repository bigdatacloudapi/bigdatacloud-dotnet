# Changelog

All notable changes to this package are documented in this file.

The format is based on Keep a Changelog, and this project uses semantic versioning.

## [2.0.0] - 2026-12-08

### Added

- `GetAddressSpaceStatsIpv4Async` for `/data/address-space-stats-ipv4`.
- Optional parameters that the public API already accepts, including `peersCap`, `bogonsOnly`, `depthLimit`, `subnetsBatchSize`, `subnetsOffset`, `utcReference`, `sort`, and `order`. They are sent only when the caller sets them.
- Nullable response models for every documented field, including `hazardReport.isAnycast`, `mailServerDomain`, FIPS codes, `registrationDate`, and user-agent version parts.
- `Raw` on each root response (the full JSON payload) and `Extra` on every object (unknown fields, including nested ones).
- `RequestAsync` for a GET under `/data/` that this package does not model yet.
- Typed error kind: `Configuration`, `InvalidKey`, `QuotaExceeded`, `AccessDenied`, `NotFound`, `InvalidRequest`, `Server`, and `Network`.
- Retries for idempotent GETs on network errors and HTTP 500, 502, 503, and 504. The default is 2 retries, with exponential back-off.
- GraphQL roots `asnInfo` (IP Geolocation schema) and a generic `GraphQlAsync(schema, query, variables)`.
- GitHub Actions CI, Dependabot, and a release workflow that publishes only from the protected `release` environment.
- This changelog.

### Changed

- The API key is read from `BIGDATACLOUD_API_KEY` and sent in the `x-bdc-key` header. It is no longer placed in the query string.
- Package version is 2.0.0. The supported runtimes are .NET 10 and .NET 11. .NET 8 left support on 10 November 2026, so the library now targets `net10.0`.
- `GetAsnInfoFullAsync` is the name for the full ASN call. `batchSize` and `offset` on the two required paging calls default to 10 and 0.
- `ValidatePhoneAsync` requires `countryCode`, matching the API.
- Booleans and numbers stay null when the API omits them.
- Address counts (`totalAddresses`, `totalAnnounced`, and `size`) are arbitrary-precision integers, so an IPv6 value larger than 64 bits is kept exactly.
- HTTP 403 classification follows the API text. A description that contains both "monthly" and "reached" is `QuotaExceeded`. The generic "access denied or your quota limit has been exceeded" sentence is `InvalidKey`. Any other 403 is `AccessDenied`. A response that cannot be decoded is `Server`.
- Example IP addresses in the documentation and samples are `54.91.86.70` (pending owner approval; see `ExampleValues.Ip`).
- GraphQL calls send variables in the JSON body and the same `x-bdc-key` header. `isAnycast` is not requested in GraphQL selections.

### Deprecated

- `GetAsnInfoExtendedAsync` remains as an alias of `GetAsnInfoFullAsync` and is marked obsolete.

### Removed

- `GetAllCountriesAsync`. That list was not part of the public API.
- Response properties that are not in the public documentation. If the API sends them later, they remain available on `Extra` and `Raw`.

### Security

- Exception messages and stored response bodies redact the API key. At most the first four characters are kept.

## [1.0.2] - 2026-03-20

### Fixed

- GraphQL errors are surfaced as `BigDataCloudException`, including an `errors` array with no message and HTTP 400 validation errors.
- REST error bodies are read once, and the API `description` is available on the exception.

### Added

- User-Agent header identifying the SDK and runtime.
- Automatic gzip and deflate decompression.

[2.0.0]: https://github.com/bigdatacloudapi/bigdatacloud-dotnet/releases/tag/v2.0.0
[1.0.2]: https://github.com/bigdatacloudapi/bigdatacloud-dotnet/releases/tag/v1.0.2
