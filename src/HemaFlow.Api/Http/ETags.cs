using HemaFlow.Domain;
using Microsoft.Net.Http.Headers;

namespace HemaFlow.Api.Http;

public static class ETags
{
    public const string IfMatchHeader = "If-Match";

    public static string Format(uint version) => $"\"{version}\"";

    public static uint ParseIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch)) throw new PreconditionRequiredException();
        if (!EntityTagHeaderValue.TryParse(ifMatch, out var tag) || tag.IsWeak
            || !uint.TryParse(tag.Tag.Value?.Trim('"'), out var version))
            throw new InvalidInputException("If-Match must contain the record version from the ETag, e.g. \"42\".");
        return version;
    }
}

public sealed class PreconditionRequiredException()
    : Exception("Send the If-Match header with the ETag of the record you loaded.");