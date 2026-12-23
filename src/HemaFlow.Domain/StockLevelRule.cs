namespace HemaFlow.Domain;

public static class StockLevelRule
{
    public const int EnoughFrom = 4;

    public static StockLevel Of(int availableUnits) =>
        availableUnits >= EnoughFrom ? StockLevel.Enough
        : availableUnits > 0 ? StockLevel.Low
        : StockLevel.None;
}