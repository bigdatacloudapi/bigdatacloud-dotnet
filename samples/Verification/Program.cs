using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();

var phone = await client.Verification.ValidatePhoneAsync(ExampleValues.Phone, ExampleValues.PhoneCountryCode);
Console.WriteLine($"Valid: {phone.IsValid}; type: {phone.LineType}");

var byIp = await client.Verification.ValidatePhoneByIpAsync(ExampleValues.Phone, ExampleValues.Ip);
Console.WriteLine($"By IP: {byIp.E164Format}");

var email = await client.Verification.VerifyEmailAsync(ExampleValues.Email);
Console.WriteLine($"Email valid: {email.IsValid}; disposable: {email.IsDisposable}");
