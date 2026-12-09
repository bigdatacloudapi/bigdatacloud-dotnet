using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();
var ip = ExampleValues.Ip;

var geo = await client.IpGeolocation.GetAsync(ip);
Console.WriteLine($"{geo.Country?.Name} {geo.Location?.City}");

var area = await client.IpGeolocation.GetWithConfidenceAreaAsync(ip);
Console.WriteLine($"Confidence: {area.Confidence}; polygons: {ConfidenceAreaHelper.SplitIntoPolygons(area.ConfidenceArea).Count}");

var full = await client.IpGeolocation.GetFullAsync(ip);
Console.WriteLine($"Threat: {full.SecurityThreat}; anycast: {full.HazardReport?.IsAnycast}");

var country = await client.IpGeolocation.GetCountryByIpAsync(ip);
Console.WriteLine($"Country by IP: {country.Country?.IsoAlpha2}");

var info = await client.IpGeolocation.GetCountryInfoAsync(ExampleValues.CountryCode);
Console.WriteLine($"Country info: {info.Name}");

var hazard = await client.IpGeolocation.GetHazardReportAsync(ip);
Console.WriteLine($"Tor: {hazard.IsKnownAsTorServer}; anycast: {hazard.IsAnycast}");

var risk = await client.IpGeolocation.GetUserRiskAsync(ip);
Console.WriteLine($"Risk: {risk.Risk}");

var network = await client.IpGeolocation.GetNetworkByIpAsync(ip);
Console.WriteLine($"Prefix: {network.BgpPrefix}");

var zone = await client.IpGeolocation.GetTimezoneByIpAsync(ip);
Console.WriteLine($"Zone: {zone.IanaTimeId}");

var sydney = await client.IpGeolocation.GetTimezoneByIanaIdAsync(ExampleValues.TimeZoneId);
Console.WriteLine($"Sydney offset: {sydney.UtcOffset}");

var agent = await client.IpGeolocation.ParseUserAgentAsync("Mozilla/5.0");
Console.WriteLine($"Agent: {agent.UserAgentDisplay}");

var asn = await client.IpGeolocation.GetAsnInfoAsync(ExampleValues.Asn);
Console.WriteLine($"ASN: {asn.Organisation}");
