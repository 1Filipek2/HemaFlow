namespace HemaFlow.Domain;

public interface IComponentCompatibility
{
    ComponentType ComponentType { get; }
    bool IsCompatible(BloodGroup? recipient, BloodGroup donor);
}

public sealed class RedCellCompatibility : IComponentCompatibility
{
    public ComponentType ComponentType => ComponentType.RedCells;

    public bool IsCompatible(BloodGroup? recipient, BloodGroup donor)
    {
        if (recipient is null)
            return donor.Abo == AboGroup.O && !donor.IsRhDPositive;

        var r = recipient.Value;
        var abo = donor.Abo switch
        {
            AboGroup.O => true,
            AboGroup.A => r.Abo is AboGroup.A or AboGroup.AB,
            AboGroup.B => r.Abo is AboGroup.B or AboGroup.AB,
            AboGroup.AB => r.Abo == AboGroup.AB,
            _ => false
        };
        var rhD = r.IsRhDPositive || !donor.IsRhDPositive;
        return abo && rhD;
    }
}

public sealed class PlasmaCompatibility : IComponentCompatibility
{
    public ComponentType ComponentType => ComponentType.Plasma;

    public bool IsCompatible(BloodGroup? recipient, BloodGroup donor)
    {
        if (recipient is null)
            return donor.Abo == AboGroup.AB;

        return recipient.Value.Abo switch
        {
            AboGroup.O => true,
            AboGroup.A => donor.Abo is AboGroup.A or AboGroup.AB,
            AboGroup.B => donor.Abo is AboGroup.B or AboGroup.AB,
            AboGroup.AB => donor.Abo == AboGroup.AB,
            _ => false
        };
    }
}