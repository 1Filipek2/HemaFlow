using System.Runtime.CompilerServices;
using HemaFlow.Domain;

namespace HemaFlow.Application.Import;

public sealed record CsvRow<T>(int Line, T? Value, string? Error);

public static class CsvReader
{
    private const char Separator = ';';

    public static async IAsyncEnumerable<CsvRow<T>> ReadAsync<T>(Stream stream, string expectedHeader,
        Func<string[], T> map, [EnumeratorCancellation] CancellationToken ct)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);

        var header = await reader.ReadLineAsync(ct);
        if (!string.Equals(header?.Trim(), expectedHeader, StringComparison.OrdinalIgnoreCase))
            throw new InvalidInputException($"The first line of the file must be '{expectedHeader}'.");

        var lineNumber = 1;
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            ct.ThrowIfCancellationRequested();
            lineNumber++;
            yield return MapLine(lineNumber, line, map);
        }
    }

    private static CsvRow<T> MapLine<T>(int lineNumber, string line, Func<string[], T> map)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(line)) throw new FormatException("The row is empty.");
            if (line.Any(c => c is '\0' or '\uFFFD')) throw new FormatException("The row is not valid UTF-8 text.");
            return new CsvRow<T>(lineNumber, map(line.Split(Separator)), null);
        }
        catch (Exception ex) when (ex is FormatException or InvalidInputException or RuleViolationException)
        {
            return new CsvRow<T>(lineNumber, default, ex.Message);
        }
    }
}