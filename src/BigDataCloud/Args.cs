using System.Globalization;
using BigDataCloud.Exceptions;

namespace BigDataCloud;

internal static class Args
{
    public static void Required(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw BigDataCloudException.Configuration($"{name} must not be empty.");
    }

    public static void Latitude(double latitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw BigDataCloudException.Configuration("latitude must be between -90 and 90.");
    }

    public static void Longitude(double longitude)
    {
        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw BigDataCloudException.Configuration("longitude must be between -180 and 180.");
    }

    public static void Batch(int batchSize, int max, string name = "batchSize")
    {
        if (batchSize < 1 || batchSize > max)
            throw BigDataCloudException.Configuration($"{name} must be between 1 and {max}.");
    }

    public static void BatchIfSet(int? batchSize, int max, string name = "batchSize")
    {
        if (batchSize is int value)
            Batch(value, max, name);
    }

    public static void Offset(int offset, string name = "offset")
    {
        if (offset < 0)
            throw BigDataCloudException.Configuration($"{name} must be zero or greater.");
    }

    public static void OffsetIfSet(int? offset, string name = "offset")
    {
        if (offset is int value)
            Offset(value, name);
    }

    public static void AtLeast(int? value, int minimum, string name)
    {
        if (value is int number && number < minimum)
            throw BigDataCloudException.Configuration($"{name} must be {minimum} or greater.");
    }

    public static string? Text(string? value) =>
        string.IsNullOrEmpty(value) ? null : value;

    public static string? Int(int? value) =>
        value?.ToString(CultureInfo.InvariantCulture);

    public static string Int(int value) =>
        value.ToString(CultureInfo.InvariantCulture);

    public static string? Bool(bool? value) => value switch
    {
        true => "true",
        false => "false",
        _ => null,
    };

    public static string Number(double value) =>
        value.ToString(CultureInfo.InvariantCulture);
}
