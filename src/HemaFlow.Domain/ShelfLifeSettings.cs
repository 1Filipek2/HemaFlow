namespace HemaFlow.Domain;

public sealed class ShelfLifeSettings
{
    public int RedCellsDays { get; init; } = 42;
    public int PlasmaDays { get; init; } = 365;

    public int DaysFor(ComponentType componentType) => componentType switch
    {
        ComponentType.RedCells => RedCellsDays,
        ComponentType.Plasma => PlasmaDays,
        _ => throw new ArgumentOutOfRangeException(nameof(componentType))
    };
}