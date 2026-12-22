using System.Globalization;

namespace HemaFlow.Domain;

public sealed record FieldChange(string Field, string? OldValue, string? NewValue)
{
    public static FieldChange Of(string field, object? oldValue, object? newValue) =>
        new(field, Format(oldValue), Format(newValue));

    private static string? Format(object? value) => value switch
    {
        null => null,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTimeOffset instant => instant.ToString("O", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };
}