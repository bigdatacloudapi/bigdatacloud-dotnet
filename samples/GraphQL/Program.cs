using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();

var ipData = await client.GraphQL.IpGeolocation.IpDataAsync(ExampleValues.Ip, q => q
    .Locality()
    .Country(c => c.FlagEmoji()));
Console.WriteLine(ipData.GetProperty("locality").GetProperty("city").GetString());

var country = await client.GraphQL.IpGeolocation.CountryInfoAsync(ExampleValues.CountryCode);
Console.WriteLine(country.GetProperty("name").GetString());

var agent = await client.GraphQL.IpGeolocation.UserAgentAsync("Mozilla/5.0");
Console.WriteLine(agent.GetProperty("device").GetString());

var asn = await client.GraphQL.IpGeolocation.AsnInfoAsync(ExampleValues.Asn);
Console.WriteLine(asn.GetProperty("organisation").GetString());

var zone = await client.GraphQL.IpGeolocation.TimezoneInfoAsync(ExampleValues.TimeZoneId);
Console.WriteLine(zone.GetProperty("ianaTimeId").GetString());

var place = await client.GraphQL.ReverseGeocoding.LocationDataAsync(ExampleValues.Latitude, ExampleValues.Longitude, q => q
    .Locality()
    .Country());
Console.WriteLine(place.GetProperty("locality").GetProperty("city").GetString());

var email = await client.GraphQL.Verification.EmailVerificationAsync(ExampleValues.Email);
Console.WriteLine(email.GetProperty("isValid"));

var phone = await client.GraphQL.Verification.PhoneNumberAsync(ExampleValues.Phone, ExampleValues.PhoneCountryCode, ExampleValues.Ip);
Console.WriteLine(phone.GetProperty("isValid"));

var full = await client.GraphQL.NetworkEngineering.AsnInfoFullAsync(ExampleValues.Asn, q => q.BasicInfo());
Console.WriteLine(full.GetProperty("asn").GetString());

var network = await client.GraphQL.NetworkEngineering.NetworkByIpAsync(ExampleValues.Ip);
Console.WriteLine(network.ValueKind);

var inetnum = await client.GraphQL.NetworkEngineering.InetnumAsync(ExampleValues.Ip);
Console.WriteLine(inetnum.ValueKind);

var space = await client.GraphQL.NetworkEngineering.IPv4AddressSpaceAsync();
Console.WriteLine(space.ValueKind);

var raw = await client.GraphQlAsync(
    "ip-geolocation",
    "query ($ip: String) { ipData(ip: $ip) { ipAddress { ipString } } }",
    new Dictionary<string, object?> { ["ip"] = ExampleValues.Ip });
Console.WriteLine(raw.GetProperty("ipData").GetProperty("ipAddress").GetProperty("ipString").GetString());
