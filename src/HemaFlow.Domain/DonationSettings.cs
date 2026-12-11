namespace HemaFlow.Domain;

public sealed class DonationSettings
{
    public int MinAge { get; init; } = 18;
    public int MaxAge { get; init; } = 65;
    public int MinIntervalDays { get; init; } = 90;
    public double RedCellShare { get; init; } = 0.6;
}