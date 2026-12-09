using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();

var place = await client.ReverseGeocoding.ReverseGeocodeAsync(ExampleValues.Latitude, ExampleValues.Longitude);
Console.WriteLine($"{place.City}, {place.PrincipalSubdivision}, {place.CountryName}");

var withZone = await client.ReverseGeocoding.ReverseGeocodeWithTimezoneAsync(ExampleValues.Latitude, ExampleValues.Longitude);
Console.WriteLine($"Zone: {withZone.TimeZone?.IanaTimeId}");

var zone = await client.ReverseGeocoding.GetTimezoneByLocationAsync(ExampleValues.Latitude, ExampleValues.Longitude);
Console.WriteLine($"Offset: {zone.UtcOffset}");
