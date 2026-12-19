namespace HemaFlow.Domain;

public enum AboGroup { O, A, B, AB}

public readonly record struct BloodGroup(AboGroup Abo, bool IsRhDPositive)
{
    public static bool TryParse(string? text, out BloodGroup group)
    {
        group = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var t = text.Trim().ToUpperInvariant();
        if (t.Length < 2) return false;

        var rhD = t[^1];
        if (rhD is not ('+' or '-')) return false;

        AboGroup? abo = t[..^1] switch
        {
            "0" or "O" => AboGroup.O,
            "A" => AboGroup.A,
            "B" => AboGroup.B,
            "AB" => AboGroup.AB,
            _ => null
        };
        if (abo is null) return false;

        group = new BloodGroup(abo.Value, rhD == '+');
        return true;
    }

    public static BloodGroup Parse(string text) =>
        TryParse(text, out var group) ? group : throw new InvalidInputException($"Invalid blood group '{text}'.");

    public override string ToString() => $"{Abo}{(IsRhDPositive ? "+" : "-")}";
}

public static class BloodGroupNotation
{
    public static string Format(AboGroup abo, bool isRhDPositive) => new BloodGroup(abo, isRhDPositive).ToString();
}